"""Run the offshore encounter tests with .NET 8, without launching Unity.

    python run.py
    python run.py --dotnet /path/to/dotnet

Compiles both production components in full, plus the player's real water-zone,
bite, death countdown and world-reset branches. The fixture supplies the clock,
pose and physics calls. Tests run in a temporary directory.
"""
import argparse
import re
import shutil
import sys
import subprocess
import tempfile
from pathlib import Path
from xml.sax.saxutils import quoteattr

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ASSETS = ROOT / "unity-city/Assets"


def method(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 1
    i = opening + 1
    while depth:
        depth += (source[i] == "{") - (source[i] == "}")
        i += 1
    return source[start:i]


def player_for_test():
    s = (ASSETS / "BraxGymPlayer.cs").read_text(encoding="utf-8")
    declarations = s[s.index("public bool Martwy"):s.index("public void EnterSwimmingZone")]
    water = [method(s, k) for k in ("public void EnterSwimmingZone", "public void ExitSwimmingZone", "void ClearSwimming")]
    command = method(s, "public void Command(").split("if(Martwy)return;", 1)
    update = method(s, "private void Update()").split("if(waterMotion && waterMotion.Busy)", 1)
    if len(command) != 2 or len(update) != 2:
        raise ValueError("Player branches changed; verify the death/reset fixture")
    return """using UnityEngine;
public class BraxGymPlayer : MonoBehaviour {
 public bool ready=true, paused, hitPending, jumpPending, bezpJest;
 public Vector3 bezpieczna, cameraTarget, worldSpawn;
 public float vertical,speed,actionEnd,hitAt,bezpNast,combatUntil,yaw,pitch,distance,initialCameraYaw,simulationTime;
 public string action; public Vector2 move; public Transform hips,visual;
 public BraxCityWorld cityWorld; public BraxSeat seat; public Camera view;
 public BraxVessel vessel; public BraxChampionsCar championsCar; public BraxChampionsWater waterMotion;
 static class BraxRejsStatku { public static bool Wiezie(BraxGymPlayer p) => false; }
 public sealed class Ride : UnityEngine.Object { public void Abort(){} } public Ride rivaRide;
 public int swimmingZoneId; public float swimmingSurfaceY; public CharacterController body; public Animation clips;
 static readonly Vector3 Spawn=new(1,.08f,2);
 void UpdateCamera(float dt){} void Report(){}
""" + "\n".join([declarations, *water, method(s, "public bool UgryzienieRekina("), method(s,"public void PrzytrzymajWSzczekach("),
                          method(s,"public void WypuscZeSzczek("), method(s,"float DolPozySmierci("),
                          method(s,"void OpadajPoUgryzieniu("), command[0]+"}", update[0]+"}", "}"])


def model_for_test():
    # Apply the same 24 pose samples as the build, using the delivered glTF
    # skin/inverse binds and the front teeth geometry in the contact pose.
    import numpy as np
    sys.path.insert(0, str(HERE.parent))
    from test_rekin_model_20261206 import SharkAsset
    SharkAsset.setUpClass()
    model = SharkAsset()
    bounds = {}
    for name in ("swim", "swim_fast", "bite"):
        clip = model.clips[name]
        duration = max(model.values(ch["input"])[-1, 0] for ch in clip["samplers"])
        sampled = np.stack([model.skinned_points(clip, i*duration/24) for i in range(24)])
        bounds[name] = np.stack((sampled.min((0,1)), sampled.max((0,1))))
    swim = bounds["swim"]
    center = swim.mean(0)
    length = swim[1, 2] - swim[0, 2]
    at_contact = model.skinned_points(model.clips["bite"], model.source["chwyt_s"])
    offset, teeth = 0, []
    for node in model.nodes:
        if node.get("skin") != 0:
            continue
        for p in model.doc["meshes"][node["mesh"]]["primitives"]:
            if "enamel" in model.doc["materials"][p["material"]]["name"].lower():
                teeth.extend(offset + model.values(p["indices"]).ravel().astype(int))
            offset += len(model.values(p["attributes"]["POSITION"]))
    enamel = at_contact[teeth]
    z = enamel[:, 2]
    front = enamel[(z >= z.max() - length * .075) & (z <= z.max() - length * .025)]
    jaw = (front.min(0) + front.max(0)) * .5
    scale = model.source["dlugosc_m"] * (2.33 / 1.8) / length
    jaw = (jaw - center) * scale
    jaw[0] *= -1   # glTFast converts right-handed glTF to Unity by mirroring X
    extent = np.abs(np.concatenate(list(bounds.values())) - center).max(axis=0) * scale
    def vector(p):
        return "new(" + ", ".join(f"{v:.9f}f" for v in p) + ")"
    return ("using UnityEngine; static class Prepared {"
            f"public static Vector3 Jaw => {vector(jaw)}; public static Vector3 Extent => {vector(extent)};"
            f'public const float Contact = {model.source["chwyt_s"]:.6f}f;' + "}")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--dotnet", default="dotnet")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix="brax-shark-tests-") as tmp:
        dest = Path(tmp)
        # Extend the existing preview math/scene shim with the small physics
        # fixture, without changing files shared with other preview programs.
        shim = (HERE.parent / "podglad/UnityShim.cs").read_text(encoding="utf-8")
        types = r"(Vector2|Vector3|Quaternion|Object|Component|Behaviour|Transform|GameObject|Mathf)"
        shim = re.sub(r"public (static )?(class|struct) "+types+r"\b", r"public \1partial \2 \3", shim)
        (dest / "Unity.cs").write_text(shim)
        (dest / "Player.cs").write_text(player_for_test())
        (dest / "Model.cs").write_text(model_for_test())
        for name in ("Contact.cs", "Scenarios.cs", "TestWorld.cs"):
            shutil.copy(HERE / name, dest / name)
        files = [ASSETS / "Mistrzowie" / name for name in ("BraxChampionsRekin.cs", "BraxChampionsKrewWodzie.cs")]
        items = ''.join('<Compile Include='+quoteattr(str(p))+' />' for p in files)
        project = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>' \
                  '<TargetFramework>net8.0</TargetFramework></PropertyGroup><ItemGroup>' + items + '</ItemGroup></Project>'
        (dest / "sim.csproj").write_text(project)
        subprocess.run([args.dotnet, "run", "--project", str(dest / "sim.csproj")], check=True)


if __name__ == "__main__":
    main()
