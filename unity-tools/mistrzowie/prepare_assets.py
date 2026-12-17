"""Restore exact owner-library textures and fetch PBR from Poly Haven only.
The ambientCG archives below are the same packs already present in the owner's
Library; their extracted maps are pinned to verified local SHA256 values.
No procedural placeholder material is accepted when a required source is absent.
"""
from pathlib import Path
import hashlib,io,json,urllib.request,zipfile,time
from PIL import Image
from pack_materials import pack, linear_mean
from pipeline import check_launcher
import trawa_bermuda
import morze_plaza
import nero_marquina
import bukszpan
import zloto_polerowane
ROOT=Path(__file__).resolve().parents[2]
DEST=ROOT/'unity-city/Assets/Source/Mistrzowie/Textures'
LOCK=json.loads(Path(__file__).with_name('verified_textures.json').read_text())
POLYHAVEN_SLUGS=('coast_sand_02','damp_sand','clean_asphalt','asphalt_track','concrete_pavement_02','granite_tile_02','granite_tile','rectangular_facade_tiles','concrete_floor_02','concrete_wall_008','concrete_wall_009','fabric_pattern_05','teak_veneer','brown_mud_leaves_01',
                 'stone_tiles','gravel_embedded_concrete_02','wooden_panels','leather_white','velour_velvet',
                 # HOTEL SOBCZAK T03 — verified official Poly Haven material slugs.
                 'beige_wall_001','sandstone_blocks_08','white_stucco_02','roof_slates_03','marble_01','oak_wood_planks',
                 'herringbone_parquet','terrazzo_tiles','rubber_tiles','poly_wool_herringbone','tiled_floor_001','granite_tile_04',
                 'anti_slip_concrete','garage_floor','concrete_wall_003','brown_leather',
                 # HOTEL SOBCZAK T03 rebuild 9.11 (owner board): brick cladding + podium granite.
                 'exterior_wall_cladding_02','granite_tile_03',
                 # HOTEL SOBCZAK premium finish 9.11 (owner: "wszedzie wykonczenie Poly Haven"):
                 # natural-colour fabrics, grasscloth, walnut, rugs, service tiles.
                 'terlenka','cotton_jersey','curly_teddy_natural','crepe_satin','hessian_230','floral_jacquard',
                 'smoked_walnut_veneer','long_white_tiles','anti_skid_tiles','fabric_leather_02',
                 'laminate_floor_02',
                 # D2 DWORZEC 11.11 (owner board "metal_panels_02", navy cladding): Poly Haven blue_metal_plate.
                 'blue_metal_plate',
                 # 16.11 owner "tylko Poly Haven" (rule 11.11): the marina / beach decking (was ambientCG Planks040)
                 'brown_planks_09',
                 # 16.11 every surface Poly Haven: lawns, stone, quilted leather, checkerboard, paving, EPDM, concrete
                 'sparse_grass','rectangular_paving','checkered_pavement_tiles','rubberized_track','brushed_concrete','floor_tiles_02','wood_planks_grey','large_floor_tiles_02','hinoki_planks','rock_boulder_dry',
                 # 17.11 owner's villa photos ("zrób takie"): the Mediterranean villas' clay barrel tiles, the cliff under the
                 # hill villa's pool (a real eroded rock face, 1.83 m)
                 'clay_roof_tiles_02','cliff_side',
                 # 23.11 owner (the GTA beach pictures: "chcę taki piasek i fale na morzu"): the wet beach's fine texture and
                 # the bed seen through the shallow water, Damp Beach Sand (2 m); the dry beach is Aerial Sand without its tyre
                 # tracks (morze_plaza.py, its own 4K jpg maps)
                 'damp_beach_sand',
                 # 23.11 owner (his island villa screenshots: "gipsowane ... ściany i sufity", "cegłę ozdobną", "elewacja, kostka"),
                 # from his own Poly Haven list (MATERIALY-WLASCICIELA): plaster, whitewashed brick, stone and dark wood walls,
                 # the floors, the bathrooms' tiles, the terrace, linen curtains (21:02 "te szare ściany ... nie podobają": the
                 # grey Rock Wall 16 facade and Stone Wall 04 retaining walls gone, both now the warm Rustic Stone Wall)
                 'plastered_wall_05','whitewashed_brick','rustic_stone_wall','dark_paneled_wood','wooden_floor_01','wooden_floor_02',
                 'square_tiles_03','rock_tile_floor','rough_linen',
                 # PULS 1.12 (owner 16:19 "tam są tekstury? Marmury itd."): Poly Haven's dark veined marble slabs.
                 'grey_cartago_03',
                 # PULS 1.12 19:12 (owner, of five stones shown on the building: "piątka mi odpowiada, ale ma być kremowe"):
                 # the board's light piers; the board's dark ashlar of the body (regular dark blocks; never the grey Rock Wall
                 # 16 the villa's owner turned down)
                 'large_sandstone_blocks_01','stone_wall_05',
                 # PULS 1.12 19:40 (owner, of five indoor floors in the hall: "chyba trójka"): dark marble chequer
                 'floor_tiles_06',
                 # PULS 1.12 21:03 (owner: "na stolikach czarny marmur ... z białymi dodatkami"): Marble Rock 02, the scan the
                 # tables' black marble with white veins is made from (nero_marquina.py)
                 'marble_rock_02',
                 # PULS 1.12 21:32 (owner, of five carpets shown: "daj dwójkę"): the red carpet's pile
                 'dirty_carpet',
                 # 23.11 21:24-21:59 owner (the hill villa: "kompletnie przebudowę ... okna ... elewacja do zmiany, w środku tak
                 # samo", "nowoczesna jak wyspa"; his Poly Haven library: "ile jest zajebistych tekstur, na mury, na kostki, na
                 # podłogi"): the hill villa's own finish from his list - drystone, flagstones, herringbone, the garden path,
                 # pine cladding, two plank floors, brick, lacquered cherry panels
                 'rock_wall_04','pavement_02','herringbone_concrete_tile_03','stone_pathway_02','coated_pine','old_wooden_floor_03',
                 'wood_table','brick_wall_02','lacquered_cherry_wood',
                 # the island villa's tennis court: a smooth painted concrete (an acrylic hard court is paint on a slab), tinted
                 'painted_concrete_02',
                 # 24.11 00:00 owner (the seafront villa: "Zrób starą cegłę elewację i w ten sposób luksusową", "zrób taki stare,
                 # te mury, ale taki luksus"): the old red brick facade and the old stone walls, from his list
                 'medieval_red_brick','castle_wall_varriation',
                 # 24.11 owner (the quad track: "tor do kładów ... górki, pagórki, wyskoki"): the riding surface with its tyre ruts,
                 # the shoulders' packed soil, the paddock's and the road's gravel - no dirt on his list (ZASADY 5.8)
                 'muddy_tracks','brown_mud_02','gravel_ground_01',
                 # 24.11 12:57 owner's pick "Boczne linie i błoto": the mud pit's dark wet mud with its ruts (Poly Haven, 8 m)
                 'aerial_mud_1',
                 # 24.11 14:20 owner ("lasy, górki", "więcej lasu"): the woods' logs across the trail (Pine Bark, 2 m) and the
                 # pine forest's floor under its trees - needles, cones, twigs (Forest Floor, 2.14 m); neither on his list
                 # (ZASADY 5.8: its terrain has rock, no woodland floor; its one bark is fir_tree_01's own)
                 'pine_bark','forest_floor',
                 # 24.11 17:11 owner's pick "Opony na zakrętach" + "Ściany z opon": the scanned Old Tyre's own 4K maps (its UVs;
                 # the geometry ships in Assets/Source/Mistrzowie/Opony/opona.bytes, unity-tools/mistrzowie/opony)
                 'old_tyre',
                 # 9.12 16:35 owner ("ma być drewnem, powiedziałem"): the beach fire's real wood - the scanned Dead Tree Trunk and Dry
                 # Branches' own 4K maps (their UVs; the geometry in Assets/Source/Mistrzowie/Ognisko/drewno.bytes, unity-tools/mistrzowie/ognisko)
                 'dead_tree_trunk','dry_branches_medium_01','namaqualand_stones_01',
                 # 30.11 06:37 owner (the quad park and the car showroom after his boards: "Gdzie jest wszystko wykończone
                 # teksturą? Wszystko, każda jedna ściana"): charcoal ribbed steel cladding, graphite facade panels with their
                 # joints, the garage's roller shutters, the showroom's large smooth floor tiles
                 'corrugated_iron_02','concrete_tile_facade','painted_metal_shutter','grey_tiles',
                 # 30.11 15:07 owner (the bunker road's review photo: "jak ta droga wygląda … to ma być naprawdę premium",
                 # "wykończenie … asfalty, pasy"): the bunker's road and the cut's floor - a dark wearing course with its aggregate
                 # seen (Asphalt Pit Lane, 2 m); no asphalt on his list (ZASADY 5.8), Clean Asphalt read as a flat grey sheet
                 'asphalt_pit_lane',
                 # 30.11 15:38 owner ("to ma być zajebisty tor"): the pine forest's floor round the quad track - pine needles,
                 # twigs, soil (Forest Ground 03, 2 m; Poly Haven's own slug spelling) - Forest Floor was beech leaves
                 'forrest_ground_03',
                 # BANK 8.12 (owner's picture: clipped boxwood in the black planters): Forest Leaves 03, its dense small leaves
                 # recoloured boxwood green (bukszpan.py, BraxChampionsBank.Bukszpan)
                 'forest_leaves_03',
                 # UNDER THE VIADUCT 9.12 (owner: "Ma to być realistycznie"; 04:24 "Takiej jakości wymagam wszędzie"): no rain
                 # under the deck, nothing grows - Dirt (compact dusty earth with footprints) the width of the deck, Grass Ground
                 # (patchy grass worn into the earth) the ring between it and the lawn (BraxChampionsPodMostem)
                 'dirt', 'grass_ground',
                 # THE OLD GRAVEL PIT IN THE QUAD TRACK'S FOREST 9.12 (ustawki; "Takiej jakości wymagam wszędzie"): Excavated
                 # Soil Wall on the cut faces, Dense Sand on the trodden floor, Forrest Sand 01 (sand and pine needles) on the
                 # track's ruts, Gravel Floor 02 on the gravel heap (BraxChampionsZwirownia)
                 'excavated_soil_wall', 'dense_sand', 'forrest_sand_01', 'gravel_floor_02',
)
POLYHAVEN_MAPS=(('diff','jpg'),('nor_gl','exr'),('rough','exr'),('arm','png'))
# Owner 10.11 19:12 ("Nieba też brak", "I panorama realistyczną HDR 360"): the region's sky is a real 360 HDR panorama
# (Poly Haven CC0), the original 4K Radiance .hdr checked against the provider's size and MD5 (BraxChampionsSky imports it
# as the Skybox/Panoramic texture). Owner 17.11, the sky for the helicopter's flights: "sunflowers" (sunflowers_puresky).
SKY_HDRIS=('sunflowers_puresky',)
SKY_DEST=DEST.parent/'Sky'

def fetch_sky(slug):
 metadata=json.loads(get('https://api.polyhaven.com/files/'+slug))
 item=metadata['hdri']['4k']['hdr']
 SKY_DEST.mkdir(parents=True,exist_ok=True)
 path=SKY_DEST/(slug+'_4k.hdr')
 data=path.read_bytes() if path.exists() else None
 if data is None or not matches_source(data,item):data=get(item['url'])
 if not matches_source(data,item):raise RuntimeError('Poly Haven HDRI '+slug+': invalid download size/checksum for 4k/hdr')
 if not data.startswith(b'#?RADIANCE') and not data.startswith(b'#?RGBE'):raise RuntimeError('Poly Haven HDRI '+slug+': not a Radiance HDR')
 path.write_bytes(data)
 return dict(file='Sky/'+path.name,sha256=hashlib.sha256(data).hexdigest(),bytes=len(data),source=item['url'])
# The provider's own blend/glTF defaults use col_01 for this fabric. Do not
# choose an arbitrary colour variation by dictionary order.
COLOR_KEYS={'fabric_pattern_05':'col_01'}

# A1 premium interior/exterior materials are pinned to exact official Poly Haven
# 4K transfer metadata. A provider-side replacement must stop the build instead
# of silently changing the approved arena appearance.
A1_POLYHAVEN_PINS={
 'leather_white':{
  'diff':(14972596,'26a2ffa8618206fbf99b63ab3bcbfd92'),
  'nor_gl':(22858362,'8d76daff53867c2a9a61e7863d8f0c9b'),
  'rough':(17528098,'f7789ac03a96ac824567b63203dd4c1d'),
  'arm':(30368496,'92af92f9eda6dce284c3c1776445b6d4')},
 'velour_velvet':{
  'diff':(13005232,'4844889b69b15257ef8ea01872204b4c'),
  'nor_gl':(18289019,'3b3a810277d1eb512accbecec14ed230'),
  'rough':(13517063,'203b4996c9370cd22488467714d47ea4'),
  'arm':(98740229,'14fb289945a2d563cc40bca9eb1ca363')},
 'concrete_wall_009':{
  'diff':(10298378,'2a944d5049ecd10dd99e5e1c91a689f1'),
  'nor_gl':(18753294,'47265d9313e33a299f1bab50b0f6dbf0'),
  'rough':(12147728,'1276d582286789cfb18dc22be879ee06'),
  'arm':(64211166,'1207237846c52444bf50637b77602ba6')},
 'rectangular_facade_tiles':{
  'diff':(9493498,'1c830bd24d9b8fdb5a650ca7bed81a06'),
  'nor_gl':(34519560,'0cab17a4f40cd20d65392f3a5f192175'),
  'rough':(2722620,'921dd1847d7ed0fab5eae4f9bbb8ac91'),
  'arm':(55167369,'a41476654dd0a2adac86fcad927eca2b')},
 'granite_tile':{
  'diff':(12787977,'2a0253486ea71ce26a3a3cd5f913edce'),
  'nor_gl':(20323894,'eae5c37634f1e5e3a43b3100f59d7db1'),
  'rough':(10924242,'b05e89ed64b900ce0dd37893fbcaec15'),
  'arm':(61977889,'e49988af78b78971ede10d674ce52f84')},
 'stone_tiles':{
  'diff':(15659623,'6b36cd2a4f8ae14cb3195eb849d71dd3'),
  'nor_gl':(35270413,'a72ea01a3fd58aabd5973d8ab6827a96'),
  'rough':(21521018,'ed084290fac358013139fffaed0bedfe'),
  'arm':(70814871,'0c3f7e50b4ce85c9e6f543857f9464da')}
}

def polyhaven_map(metadata,slug,kind,ext):
 aliases={'diff':('Diffuse','diff'),'nor_gl':('nor_gl',),'rough':('Rough','rough'),'arm':('arm',)}
 keys=(COLOR_KEYS[slug],) if kind=='diff' and slug in COLOR_KEYS else aliases[kind]
 for key in keys:
  item=metadata.get(key,{}).get('4k',{}).get(ext)
  if isinstance(item,dict) and item.get('url'):
   return item
 raise RuntimeError(f'Poly Haven {slug}: missing {kind} 4k/{ext}; expected keys {keys}; available keys {sorted(metadata)}')

def matches_source(blob,item):
 # MD5 here is the provider's transfer checksum, not an authentication scheme.
 return ((not item.get('size') or len(blob)==item['size']) and
         (not item.get('md5') or hashlib.md5(blob).hexdigest()==item['md5']))

def get(url):
 for attempt in range(4):
  try:
   req=urllib.request.Request(url,headers={'User-Agent':'BRAXHORN-UnityAssetBuild/1.0'})
   with urllib.request.urlopen(req,timeout=120) as r:return r.read()
  except Exception:
   if attempt==3:raise
   time.sleep(2*(attempt+1))

def validate_4k_dimensions(name,size,provider_native_aspect=False):
 # Poly Haven's provider-native 4K downloads may preserve the captured aspect
 # ratio (for example velour_velvet diffuse is 4096x3941). Provenance is
 # already pinned by provider byte-size/MD5 above, so never rescale or crop it.
 if provider_native_aspect:
  # Official Poly Haven "4k" maps keep provider-native aspect. Some files are
  # 4096x3941, others 4096x4181 etc. Provenance/bytes are already verified
  # against the provider metadata above; never crop or resample a valid source.
  if max(size)<4096 or min(size)<2048:
   raise RuntimeError(f'{name}: source is {size}, expected provider-native 4K (>=4096px long edge, >=2048px short edge)')
 elif size!=(4096,4096):
  raise RuntimeError(f'{name}: source is {size}, expected original 4096x4096')
 return size

def save(name,blob,source,provider_native_aspect=False):
 path=DEST/name
 if not name.endswith('.exr'):
  with Image.open(io.BytesIO(blob)) as image:
   validate_4k_dimensions(name,image.size,provider_native_aspect)
 digest=hashlib.sha256(blob).hexdigest()
 if name in LOCK and digest!=LOCK[name]:raise RuntimeError('Owner-library source changed: '+name)
 path.write_bytes(blob)
 return dict(file=name,sha256=digest,bytes=len(blob),source=source)

def main():
 check_launcher()  # Reject old main launchers before downloads or private restoration.
 DEST.mkdir(parents=True,exist_ok=True);report=[]
 for slug in POLYHAVEN_SLUGS:
  print('BRAX_MISTRZOWIE_PBR_SOURCE '+slug,flush=True)
  metadata=json.loads(get('https://api.polyhaven.com/files/'+slug))
  selected=[(kind,ext,polyhaven_map(metadata,slug,kind,ext)) for kind,ext in POLYHAVEN_MAPS]
  for kind,ext,item in selected:
   if slug in A1_POLYHAVEN_PINS:
    expected_size,expected_md5=A1_POLYHAVEN_PINS[slug][kind]
    if item.get('size')!=expected_size or str(item.get('md5','')).lower()!=expected_md5:
     raise RuntimeError(f'Poly Haven {slug} {kind}: provider metadata changed from approved A1 pin')
   url=item['url'];name=slug+'_'+kind+'_4k.'+ext
   path=DEST/name
   data=path.read_bytes() if path.exists() else None
   if data is None or not matches_source(data,item) or (name in LOCK and hashlib.sha256(data).hexdigest()!=LOCK[name]):data=get(url)
   if not matches_source(data,item):raise RuntimeError(f'Poly Haven {slug}: invalid download size/checksum for {kind} 4k/{ext}')
   report.append(save(name,data,url,provider_native_aspect=True))
 for slug in SKY_HDRIS:
  print('BRAX_MISTRZOWIE_SKY_SOURCE '+slug,flush=True)
  report.append(fetch_sky(slug))
 # Extract the complete original packs once; retain original maps and pack ARM outside Unity.
 # 16.11 owner "tylko Poly Haven ... każda ściana, każdy sufit, każda podłoga, prawdziwa trawa": the ambientCG maps of
 # 9-10.11 (Grass004, Marble016/021, Travertine009, Leather013, Tiles012, PavingStones126A) are replaced by Poly Haven
 # photo-scans of the same mean colour (BraxChampionsFoundation.Fotoskan). Only the brushed stainless (Metal048A) stays:
 # Poly Haven has no brushed metal.
 for asset, kinds in [('Metal048A',['Color','NormalGL','Roughness','Metalness'])]:
  prefix=asset+'_4K-JPG_'
  names=[prefix+k+'.jpg' for k in kinds]
  # New maps have no historical lock: verify against the archive on every preparation.
  missing=any(n not in LOCK or not (DEST/n).exists() or hashlib.sha256((DEST/n).read_bytes()).hexdigest()!=LOCK[n] for n in names)
  archive_url='https://ambientcg.com/get?file='+asset+'_4K-JPG.zip'
  z=zipfile.ZipFile(io.BytesIO(get(archive_url))) if missing else None
  for name in names:
   report.append(save(name,z.read(name) if z else (DEST/name).read_bytes(),archive_url))
  ao=DEST/(prefix+'AmbientOcclusion.jpg') if 'AmbientOcclusion' in kinds else None
  metal=DEST/(prefix+'Metalness.jpg') if 'Metalness' in kinds else None
  output=DEST/(asset+'_ARM_4k.png')
  pack(DEST/(prefix+'Roughness.jpg'),output,ao,metal)
  report.append(dict(file=output.name,sha256=hashlib.sha256(output.read_bytes()).hexdigest(),
                     source='packed-original-channels',ao='source' if ao else 'neutral: no AO supplied for this smooth material'))
 (DEST.parent/'grass-calibration.json').write_text(json.dumps(dict(
     grass=linear_mean(DEST/'sparse_grass_diff_4k.jpg'),
     soil=linear_mean(DEST/'brown_mud_leaves_01_diff_4k.jpg')),indent=2))
 # owner 23.11 ("trawa ... nie płaska", "długa", "to jest dobra trawa"): the 3D lawn's card from Poly Haven Grass Bermuda 01
 # (CC0, the original 4K Diffuse + Alpha checked against the provider's size and MD5; trawa_bermuda.py)
 card=trawa_bermuda.main(DEST,DEST.parent)
 # the beach (morze_plaza.py): the sea's foam lace / caustics / noise (ChampionsMorze) and the track-free footprint sand
 # (Poly Haven Aerial Sand without its tyre tracks, ChampionsPiasek)
 szum,piasek=morze_plaza.main(DEST,DEST.parent)
 report.append(dict(file='morze_szum.png',sha256=hashlib.sha256((DEST/'morze_szum.png').read_bytes()).hexdigest(),source='generated (morze_plaza.py, fixed seeds)',**szum))
 for f in ('plaza_piasek_diff_4k.jpg','plaza_piasek_nor_4k.jpg'):
  report.append(dict(file=f,sha256=hashlib.sha256((DEST/f).read_bytes()).hexdigest(),source=piasek['source']))
 report.append(dict(file=trawa_bermuda.SLUG+'_karta.png',sha256=hashlib.sha256((DEST/(trawa_bermuda.SLUG+'_karta.png')).read_bytes()).hexdigest(),
                    source='composed from Poly Haven '+trawa_bermuda.SLUG+' 4K Diffuse + Alpha',plants=card['plants']))
 report.append(nero_marquina.main(DEST))   # PULS 1.12 21:03: the tables' black marble with white veins
 report.append(nero_marquina.main_bank(DEST))   # the bank 8.12: its picture's charcoal marble with thin grey veins
 report.append(bukszpan.main(DEST))   # the bank 8.12: the planters' clipped boxwood, green from forest_leaves_03's leaves
 report.extend(zloto_polerowane.main(DEST))   # PULS 2.12 03:22: polished gold from Poly Haven blue_metal_plate
 (DEST.parent/'source-materials.json').write_text(json.dumps(report,indent=2))
 print('BRAX_MISTRZOWIE_PBR_OK maps='+str(len(report))+' original=4K')

def owner_media():
 # the owner's cinema films and TV ads (encrypted packs, 11.11): staged here because this CI step carries KLUCZ; never
 # fails the build (missing = BRAK PLIKU FILMU / the TVs' still pictures)
 try:
  import importlib.util
  spec=importlib.util.spec_from_file_location('install_owner_media',Path(__file__).with_name('install_owner_media.py'))
  mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);mod.main()
 except Exception as e:print('BRAX_OWNER_MEDIA_ERROR '+str(e)[:200])

if __name__=='__main__':
 from montaz_wlasciciela import restore
 restore()
 main()
 owner_media()
 from prestige_tv import stage
 stage(ROOT/'unity-city')

