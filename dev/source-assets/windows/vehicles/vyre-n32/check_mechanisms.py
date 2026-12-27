"""Run from either unedited VYRE N32 R1 scene with Blender 4.3.2. No files written."""
import bpy
import numpy as np

sc = bpy.context.scene
ob = sc.objects
ctrl = ob["VYRE  |  STEROWANIE"]
tracks = sc.sequence_editor.sequences


def go(frame, **values):
    for k, v in values.items():
        ctrl[k] = v
    ctrl.update_tag()
    sc.frame_set(frame)
    bpy.context.view_layer.update()


def workshop():
    assert len(tracks) == 17
    for i, t in enumerate([.120, .620, .202, .504, .875]):
        go(102 + i, Zaplon=1, Pasmo=int(i >= 2), Radio=1, Strojenie=t, Glosnosc=.75)
        levels = [tracks[f"Radio{k}"].volume for k in range(1, 6)]
        assert levels[i] > .5 and sum(v > .02 for v in levels) == 1, f"Radio {i+1}"
    print("N32 OK | 5 local presets", flush=True)
    go(13, Radio=0, Maska=1., Klapa=1., Drzwi_L=1., Drzwi_R=1., Szyba_L=1., Szyba_R=1.,
       Wycieraczki=3, Skret=-1., Zaplon=2, Gaz=.5, Hamulec=.81, Reczny=.8, Klakson=1,
       Swiatla=3, Bieg=-1, Awaryjne=1, Dmuchawa=2, Schowek=1.)
    assert abs(ctrl['RPM'] - 4170) < 1 and ctrl['Cykl'] > .8
    assert np.allclose([ob["Pivot_Hood"].rotation_euler.x, ob["Pivot_Hatch"].rotation_euler.x,
                        ob["Pivot_Door_L"].rotation_euler.z, ob["Pivot_Door_R"].rotation_euler.z],
                       [-1.1, 1.02, -1.04, 1.04], atol=.0001)
    assert tracks["Horn"].volume > .4 and tracks["Wipers3"].volume > .4 and tracks["Fan"].volume > .2
    for nm in ["LowBeam", "RearRed", "Reverse", "High"]:
        bsdf = bpy.data.materials["Circuit_"+nm].node_tree.nodes.get("Principled BSDF")
        assert bsdf.inputs['Emission Strength'].default_value > 2.9, nm
    go(15, Predkosc=30.)
    assert ctrl["Blok"] == 0 and abs(ob["Pivot_Hood"].rotation_euler.x) < 1e-5
    assert abs(ob["Pivot_Door_R"].rotation_euler.z) < .00001
    go(16, Predkosc=0., Paliwo=0., Zaplon=2)
    assert ctrl["RPM"] == 0, ctrl["RPM"]
    print("N32 OK | inputs, sound, lighting, interlock and fuel cut", flush=True)


def demo():
    assert len(tracks) == 2 and sc.frame_end == 456 and sc.render.fps == 24
    motion, cameras = [], set()
    clouds = [item for item in ob if item.name.startswith('Vapour_')]
    assert len(clouds) == 48
    for frame in range(1, 457):
        sc.frame_set(frame)
        cameras.add(sc.camera.name)
        motion.append((ob["Engine_R6"].matrix_world.translation.z, ctrl["RPM"],
                       ob["Needle_RPM"].rotation_euler.y, ob["SpeakerCone_L"].location.x,
                       ob["Pivot_Door_L"].rotation_euler.z, ob["Pivot_Hatch"].rotation_euler.x,
                       ob["Pivot_Hood"].rotation_euler.x, ctrl["Cykl"], max(o.color[3] for o in clouds)))
    m = np.array(motion)
    assert len(cameras) == 13
    assert np.ptp(m[104:127, 0]) > .003 and np.corrcoef(m[:, 1], m[:, 2])[0, 1] < -.99999
    assert np.ptp(m[265:301, 3]) > .001 and m[:, 7].max() > .99
    assert m[:, 4].min() < -1.03 and m[:, 5].max() > 1.0 and m[:, 6].min() < -1.09
    assert np.allclose(m[[0, -1], 4:7], 0)
    assert m[:87,8].max() == 0 and m[88:104,8].max() > .40
    print("N32 OK | 456 frames, 13 cameras, engine, tachometer, speaker, covers, wipers, exhaust", flush=True)


if __name__ == "__main__":
    assert "N32" in sc.name
    assert all(s.sound.packed_file for s in tracks)
    if "Sterowanie" in sc.name:
        workshop()
    elif "Pokaz" in sc.name:
        demo()
    else:
        raise RuntimeError("Unexpected scene")
