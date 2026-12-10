"""MIASTO MISTRZÓW - the city service vehicles' front doors (owner 9.12.2026 22:11: "Tam wszędzie się drzwi otwierają, zobacz.
Drzwi się muszą otwierać"). The salon's own cutter (salon/drzwi_salonu.split: the skin, the glazing and the door linings
split on the side elevation's shut lines, UVs and materials kept, each front door under BX_DoorPivot_FL / FR at its hinge)
with these bodies' profiles - measured 10.12 on orthographic side elevations of pojazdy_miasta.py's GLBs (fractions of the
side elevation, rear to front and bottom to top; door(z0 rear edge, z1 front edge, sill, belt, roof, rear top, front top,
inset) - and the meshes of each body that a door cuts through. Writes the GLBs in place; never starts Unity, a build or a
workflow.

    python3 pojazdy_drzwi.py OUT_DIR/pojazdy_miasta_01
"""
import re
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "salon"))
import drzwi_salonu as D                                                  # noqa: E402

# inset: the outer share of the width a door's parts lie in (the seats and the dashboard stay inside it)
PROFILES = {
    "policja_bx10001": [D.door(.458, .700, .180, .637, .880, .458, .540, .18)],
    "policja_bx10002": [D.door(.458, .700, .180, .637, .880, .458, .540, .18)],
    "taxi_bx10005":    [D.door(.455, .710, .180, .637, .873, .455, .570, .18)],
    "ambulans_bx10004": [D.door(.608, .785, .150, .500, .740, .608, .700, .16)],
    "spkp_bx10003":    [D.door(.596, .796, .153, .528, .790, .596, .700, .16)],
}
# the meshes a front door is cut out of (its skin, its glass and seals, its inner lining) - each body names them its own way
CZESCI = {
    "policja_bx10001": r"^(Nadwozie|Przeszklenie|Kabina)$",
    "policja_bx10002": r"^(Nadwozie|Przeszklenie|Kabina)$",
    "taxi_bx10005": r"^(LH painted door skins|RH painted door skins|Taxi yellow clearcoat|Clear solar-control glazing|Satin black moulding|Rubber seals|Poly Haven Leather White - inset leather)$",
    "ambulans_bx10004": r"^(Near-side livery|Off-side livery|Cab glazing, light solar tint|Black EPDM window gasket|Cab lining and partition|Emergency yellow enamel)$",
    "spkp_bx10003": r"^(Karoseria \| .*|SPKP \| Szyby drzwi kabiny|Górna ramka szyby .*|Dolna ramka szyby .*)$",
}


def main(katalog):
    katalog = Path(katalog)
    wynik = {}
    for key, prof in PROFILES.items():
        D.PROFILES[key] = prof
        D.CANDIDATE = re.compile(CZESCI[key], re.I)
        for suffix in ("", "_lod1"):
            p = katalog / (key + suffix + ".glb")
            if p.exists():
                wynik[key + suffix] = D.split(p, key)
    print("POJAZDY_DRZWI", wynik, flush=True)
    return wynik


if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    main(sys.argv[1])
