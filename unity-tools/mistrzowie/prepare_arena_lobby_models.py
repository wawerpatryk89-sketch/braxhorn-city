#!/usr/bin/env python3
"""Download the CC0 Poly Haven models furnishing the A1 arena entrance lobby.

Owner 9.11: "Na wejściu za szybą mogą być jakieś sofy kwiaty coś żeby tam było".
Owner render f2faacc9: black leather lounge seating and green potted plants
behind the ground-floor glass on both sides of the main entrance.

Exact files, byte sizes and MD5 are pinned from api.polyhaven.com/files on 9.11;
a changed provider file fails the build instead of silently changing the look.
Texel density follows real size (owner: "odpowiednie pod skalę"): leather seating
2K, plants 1K (a 1.35 m plant at 1K is ~1.3 mm per pixel).
Writes only unity-city/Assets/Source/Mistrzowie/ArenaLobby/<slug>/. No Unity, no APK.
"""
from hashlib import md5
import json
from pathlib import Path, PurePosixPath
import time
import urllib.request

ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / "unity-city/Assets/Source/Mistrzowie/ArenaLobby"
API = "https://api.polyhaven.com/files/"
CDN = "https://dl.polyhaven.org/file/ph-assets/Models/"
USER_AGENT = "BRAXHORN-CITY-Unity6-PolyHaven-CC0-Staging/1.0"

MODELS = {
    'sofa_02': ('2k', {
        'sofa_02_2k.gltf': (4183, 'd58bdde4cb00612fc070bc3e7caba265'),
        'textures/sofa_02_arm_2k.jpg': (401876, '4cdaf48033316b61832d220f1dcc48ef'),
        'textures/sofa_02_nor_gl_2k.jpg': (463146, 'd22e982ab8dac6a54ab06839efb0bafa'),
        'textures/sofa_02_diff_2k.jpg': (323319, '37808357cc7d00fd62bda197cf89e6ae'),
        'sofa_02.bin': (74864, '024d6f57a7c2ee7915430cd6e1c2651e'),
    }),
    'modern_arm_chair_01': ('2k', {
        'modern_arm_chair_01_2k.gltf': (5121, '1fec9694d156cbed5dc8757576cd16a5'),
        'textures/modern_arm_chair_01_pillow_diff_2k.jpg': (843013, 'c3def4cb2bcef8ee07c90c55c20a637e'),
        'textures/modern_arm_chair_01_pillow_nor_gl_2k.jpg': (1074878, '2549b1d93eb4ec13e8ad9edd1327d2f0'),
        'modern_arm_chair_01.bin': (240728, '5a8f2ea1c79ea484140e484b2a621670'),
        'textures/modern_arm_chair_01_legs_diff_2k.jpg': (1660925, 'cfed247a17cafd9f59a7f01ed01fdbf4'),
        'textures/modern_arm_chair_01_legs_arm_2k.jpg': (2144468, 'a62c231c4f42be2f85f6b42a7cc1fc8e'),
        'textures/modern_arm_chair_01_legs_nor_gl_2k.jpg': (2076117, '52c08726e839e2c1c87863e6f5a87411'),
        'textures/modern_arm_chair_01_pillow_arm_2k.jpg': (1176399, '1984906adcaef79cefe2d20cb5be4c7e'),
    }),
    'potted_plant_01': ('1k', {
        'potted_plant_01_1k.gltf': (7969, '199e9e3d68f5447142db4066d60ae3f0'),
        'textures/potted_plant_01_pot_rough_1k.jpg': (173192, '8f2e400f94843a9239229bfe99d16688'),
        'textures/potted_plant_01_leaves_nor_gl_1k.jpg': (177105, '0a7ea996bb2a4e9e19a5299a5b654406'),
        'textures/potted_plant_01_pot_diff_1k.jpg': (204900, '67114dcd68232a6da88c627e144e65c4'),
        'potted_plant_01.bin': (5345188, '18377bd8d99b20a8d5fc5cf03cbf94b2'),
        'textures/potted_plant_01_leaves_rough_1k.jpg': (91706, '6251bfd59ced0360c16d9c286adbb131'),
        'textures/potted_plant_01_pot_nor_gl_1k.jpg': (200349, '7388c8cba421175fd70969df077988a1'),
        'textures/potted_plant_01_leaves_diff_1k.jpg': (124730, '8cbaaa24c18c61be4201c473773dbffc'),
    }),
    'potted_plant_02': ('1k', {
        'potted_plant_02_1k.gltf': (6653, '9999d7e6c51018a85551840e1bdae656'),
        'textures/potted_plant_02_leaves_diff_1k.jpg': (167700, 'e8a026bd7bfa6497729d855c59da03ce'),
        'potted_plant_02.bin': (1852244, 'cdbd4619b2596c9c469ad34676085fa8'),
        'textures/potted_plant_02_pot_rough_1k.jpg': (114886, '68ed80fa32791fb0e81df61a75de40b4'),
        'textures/potted_plant_02_leaves_rough_1k.jpg': (102396, 'ba934a78cc6496d934c014eb8a33af37'),
        'textures/potted_plant_02_pot_diff_1k.jpg': (155244, '97e149c93eb0d962e491d4c82d3ce477'),
        'textures/potted_plant_02_leaves_nor_gl_1k.jpg': (127232, '2420d5c0ab87426f5318a5e91d1ea3bb'),
        'textures/potted_plant_02_pot_nor_gl_1k.jpg': (108343, 'fbb44ccc1c6564b2837b79a11ed45d58'),
    }),
    # 10.11 owner: "w lobby trzeba więcej rzeczy": brass vases on the gallery pedestals (pinned 10.11).
    'brass_vase_01': ('1k', {
        'brass_vase_01_1k.gltf': (2693, 'bb1233b0ac5dcb45fdb6f813cca6c3e7'),
        'brass_vase_01.bin': (498240, 'e90e1aea42c064d2f9574873b00b835c'),
        'textures/brass_vase_01_arm_1k.jpg': (112273, 'c84710a58f8f95b9d47b9e2438e34e80'),
        'textures/brass_vase_01_diff_1k.jpg': (150797, 'f3ccfba161602d7f6c67ff00c43f0bd3'),
        'textures/brass_vase_01_nor_gl_1k.jpg': (78223, 'd4bf9fa05adb698c8b04dbd46932a52b'),
    }),
    # 8.12 the bank (owner's picture 23:54: the camera on the corner pier over the ATM), pinned 9.12 from api.polyhaven.com.
    'security_camera_01': ('1k', {
        'security_camera_01_1k.gltf': (4743, 'e155ea9e3cd650c89904abd79b07a54c'),
        'security_camera_01.bin': (386836, 'e48ddbe564323963c0c37e29b4d0ca4b'),
        'textures/security_camera_01_diff_1k.jpg': (521174, 'a88344425885875615f1b276fc6f312e'),
        'textures/security_camera_01_arm_1k.jpg': (530966, '0e0eea7f2bfb87f38d24304797336a6d'),
        'textures/security_camera_01_nor_gl_1k.jpg': (315604, '8476d7209627fe850d9926992f39ed0d'),
    }),
    # 9.12 the place under the railway viaduct (owner 8.12 22:23-22:45: secret, realistic, "nie przesadzać"): a burn barrel,
    # an old tyre, a rubbish bag, a rusted can, a dumped concrete block - pinned 9.12 from api.polyhaven.com.
    'barrel_stove': ('1k', {
        'barrel_stove_1k.gltf': (2747, 'a8d7092ddb16690f467e282e5615645f'),
        'textures/barrel_stove_diff_1k.jpg': (858608, '3f20af89cf63352537c3c875dbc61f1e'),
        'textures/barrel_stove_nor_gl_1k.jpg': (228496, '500cf0890066f4223d324131d5672d1c'),
        'textures/barrel_stove_arm_1k.jpg': (789380, '17ee54647d1f2e9b4e43fe700c17fad0'),
        'barrel_stove.bin': (267680, '6f152ba1f02c40efc326247416d18a51'),
    }),
    'old_tyre': ('1k', {
        'old_tyre_1k.gltf': (2734, 'e29d7aee130a850f2224ac0dd103617b'),
        'textures/old_tyre_diff_1k.jpg': (650708, 'f52b712b8373b1d1a7c46702613f76cb'),
        'textures/old_tyre_arm_1k.jpg': (776823, 'c9256d0d7cac005512cba4744ab29ab4'),
        'old_tyre.bin': (84160, 'e29bd9703ad64da8883d8389b0cfb797'),
        'textures/old_tyre_nor_gl_1k.jpg': (722778, 'e5eb6dd2cf7a8e80813bbc1bc21a6d3d'),
    }),
    'trashbag': ('1k', {
        'trashbag_1k.gltf': (2738, 'c29158e170beeeb6bb518fe8d4407fe5'),
        'textures/trashbag_nor_gl_1k.jpg': (573449, 'e576356779a07ac478126012544ab7b7'),
        'textures/trashbag_diff_1k.jpg': (332301, '255360a490bf3838f55e7f21c7ab57ab'),
        'textures/trashbag_arm_1k.jpg': (684660, '1efc021580dd12ef73a27b5d974056aa'),
        'trashbag.bin': (106316, 'ad6ebbf5b9aa0179feeea87a4bd289a3'),
    }),
    'can_rusted': ('1k', {
        'can_rusted_1k.gltf': (2990, '7c889968e168cac6b98bf4b08af35fd9'),
        'textures/can_rusted_diff_1k.jpg': (739913, '24b33db877edaec5188dce65173c0b21'),
        'textures/can_rusted_nor_gl_1k.jpg': (663638, 'ed5ad746cce6b3c445a38027ff362c15'),
        'can_rusted.bin': (97440, 'a94d22d809af22247da3db093645a1d7'),
        'textures/can_rusted_arm_1k.jpg': (609708, 'c0244295d1e9d94070676a1bcd72c482'),
    }),
    'concrete_road_barrier_02': ('1k', {
        'concrete_road_barrier_02_1k.gltf': (2910, '4e6ba4903224a56a2dc3ce4126529c1e'),
        'concrete_road_barrier_02.bin': (542900, '205f6effdf30936bd1db4ea7d56e179c'),
        'textures/concrete_road_barrier_02_arm_1k.jpg': (717138, '1da1c5b70aacf06c2aef3f7fe72d3bda'),
        'textures/concrete_road_barrier_02_nor_gl_1k.jpg': (923479, '473dc2f984640804503c500ccf677ae4'),
        'textures/concrete_road_barrier_02_diff_1k.jpg': (741673, 'f2f6eea94258691bc344441b9e6a15fc'),
    }),
    # 9.12 the marina's rental of jet skis and boats (owner: "Wypożyczalnie skuterów wodnych i łodzi masz zrobić", both in the
    # marina): the life jackets on its wall - pinned 9.12 from api.polyhaven.com.
    'life_jacket': ('1k', {
        'life_jacket_1k.gltf': (2754, '4ba5140257f72fed2a4acc1a8dd4f059'),
        'textures/life_jacket_nor_gl_1k.jpg': (770170, '4615baf1dd3b7856500dd53a6fc7e3a1'),
        'textures/life_jacket_diff_1k.jpg': (602199, 'd400d0e11b8bd1e7b361517dbe7231b8'),
        'textures/life_jacket_arm_1k.jpg': (695651, '599f23c71c77496d5daabe4629e56866'),
        'life_jacket.bin': (254896, 'f66dcdea0b005218d1b7e9595a95ff26'),
    }),
}


def fetch(url):
    if not (url.startswith(CDN) or url.startswith(API)):
        raise ValueError("Disallowed source: " + url)
    for attempt in range(4):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
            with urllib.request.urlopen(req, timeout=120) as r:
                return r.read()
        except Exception:
            if attempt == 3:
                raise
            time.sleep(2 * (attempt + 1))


def main():
    total = 0
    for slug, (res, files) in MODELS.items():
        out = DEST / slug
        info = json.loads(fetch(API + slug))["gltf"][res]["gltf"]
        urls = {info["url"].rsplit("/", 1)[-1]: info["url"]}
        urls.update({rel: item["url"] for rel, item in info["include"].items()})
        if set(urls) != set(files):
            raise RuntimeError(f"Poly Haven {slug} {res}: file list differs from the 9.11 pin")
        for rel, (size, digest) in files.items():
            if PurePosixPath(rel).is_absolute() or ".." in PurePosixPath(rel).parts:
                raise ValueError("unsafe path " + rel)
            path = out / rel
            blob = path.read_bytes() if path.exists() else None
            if blob is None or len(blob) != size or md5(blob).hexdigest() != digest:
                blob = fetch(urls[rel])
            if len(blob) != size or md5(blob).hexdigest() != digest:
                raise RuntimeError(f"Poly Haven {slug} {rel}: size/MD5 differs from the 9.11 pin")
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(blob)
            total += size
        print(f"BRAX_A1_LOBBY_MODEL {slug} {res} files={len(files)}", flush=True)
    print(f"BRAX_A1_LOBBY_MODELS OK models={len(MODELS)} bytes={total} (Powered by Poly Haven, CC0)")


if __name__ == "__main__":
    main()
