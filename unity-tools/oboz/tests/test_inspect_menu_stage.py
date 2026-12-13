import contextlib,importlib.util,io,json,pathlib,struct,tempfile,unittest
from PIL import Image
path=pathlib.Path(__file__).resolve().parents[1]/'inspect_menu_stage.py'
spec=importlib.util.spec_from_file_location('menu_inspect',path);m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
def picture(fmt='PNG'):
 out=io.BytesIO();Image.new('RGB',(17,11),(72,131,208)).save(out,format=fmt);return out.getvalue()
def container(doc,binary):
 raw=json.dumps(doc,separators=(',',':')).encode();raw+=b' '*(-len(raw)%4)
 binary=bytes(binary);binary+=b'\0'*(-len(binary)%4)
 return struct.pack('<4sII',b'glTF',2,28+len(raw)+len(binary))+struct.pack('<II',len(raw),0x4e4f534a)+raw+struct.pack('<II',len(binary),0x004e4942)+binary
def fixture(uv=0.,bad_index=False):
 buf=bytearray(b'HEAD')
 positions=((-1.,0.,0.),(1.,0.,0.),(0.,1.,0.))
 for i,p in enumerate(positions):buf.extend(struct.pack('<6f',99.,*p,uv+i*.25,i*.5))
 indices_at=len(buf);buf.extend(struct.pack('<3H',0,1,7 if bad_index else 2));buf.extend(b'\0'*(-len(buf)%4))
 image_at=len(buf);png=picture();buf.extend(png)
 doc={'asset':{'version':'2.0'},'buffers':[{'byteLength':len(buf)}],
      'bufferViews':[{'buffer':0,'byteOffset':4,'byteLength':72,'byteStride':24},
                     {'buffer':0,'byteOffset':indices_at,'byteLength':6},
                     {'buffer':0,'byteOffset':image_at,'byteLength':len(png)}],
      'accessors':[{'bufferView':0,'byteOffset':4,'componentType':5126,'count':3,'type':'VEC3'},
                   {'bufferView':0,'byteOffset':16,'componentType':5126,'count':3,'type':'VEC2'},
                   {'bufferView':1,'componentType':5123,'count':3,'type':'SCALAR'}],
      'meshes':[{'primitives':[{'attributes':{'POSITION':0,'TEXCOORD_0':1},'indices':2,'material':0}]}],
      'materials':[{'pbrMetallicRoughness':{'baseColorTexture':{'index':0}}}],
      'textures':[{'source':0}],'images':[{'bufferView':2,'mimeType':'image/png'}]}
 return container(doc,buf)
class Inspection(unittest.TestCase):
 def setUp(self):
  self.tmp=tempfile.TemporaryDirectory();self.root=pathlib.Path(self.tmp.name);self.menu=self.root/'Menu';self.menu.mkdir()
  self.raw=fixture();self.expected={};owners=[]
  for item in m.IDS:
   for ext,data in (('.glb',self.raw),('.png',picture())):
    name=item+ext;(self.menu/name).write_bytes(data);self.expected[name]=m.sha(data)
   owner=m.describe_glb(self.raw);owner.update(name=item+'-original.glb',sha256=m.sha(self.raw),menu_id_by_filename=item);owners.append(owner)
  self.manifest=self.root/'karta.json';self.manifest.write_text(json.dumps({'files':self.expected,'archiveSha256':'a'*64,'cmsSha256':'b'*64}))
  self.owner=self.root/'owner.json';self.owner.write_text(json.dumps({'archive':{'name':'synthetic-fixture'},'files':owners}))
 def tearDown(self):self.tmp.cleanup()
 def run_report(self):return m.inspect(self.menu,self.manifest,self.owner,2048)
 def test_valid_complete_and_quality_separate(self):
  report=self.run_report();self.assertEqual(report['status'],'passed');self.assertEqual(report['hashes_matched'],18)
  self.assertEqual(report['quality']['status'],'below_target');self.assertFalse(report['quality']['visual_acceptance'])
  self.assertTrue(report['source_lineage_confirmed_for_all_menu_items'])
 def test_strided_accessor_and_offsets(self):
  row=m.describe_glb(self.raw);pos=next(a for a in row['geometry_accessors'] if a['semantic']=='POSITION')
  self.assertEqual(pos['packed_sha256'],m.sha(struct.pack('<9f',-1,0,0,1,0,0,0,1,0)))
  self.assertEqual(pos['byte_stride'],24);self.assertEqual(row['images'][0]['size'],[17,11])
 def test_bad_total_length(self):
  damaged=bytearray(self.raw);struct.pack_into('<I',damaged,8,len(damaged)-4)
  with self.assertRaisesRegex(ValueError,'header/length'):m.describe_glb(damaged)
 def test_accessor_outside_view(self):
  doc,binary=m.glb(self.raw);doc['accessors'][0]['byteOffset']=60
  with self.assertRaisesRegex(ValueError,'outside bufferView'):m.describe_glb(container(doc,binary))
 def test_buffer_view_outside_buffer(self):
  doc,binary=m.glb(self.raw);doc['bufferViews'][0]['byteLength']=len(binary)+100
  with self.assertRaisesRegex(ValueError,'outside declared buffer'):m.describe_glb(container(doc,binary))
 def test_bad_stride(self):
  doc,binary=m.glb(self.raw);doc['bufferViews'][0]['byteStride']=8
  with self.assertRaisesRegex(ValueError,'stride'):m.describe_glb(container(doc,binary))
 def test_bad_index(self):
  with self.assertRaisesRegex(ValueError,'exceeds vertex count'):m.describe_glb(fixture(bad_index=True))
 def test_png_crc_and_truncation(self):
  bad=bytearray(picture());bad[20]^=1
  with self.assertRaisesRegex(ValueError,'CRC'):m.image_header(bytes(bad))
  with self.assertRaises(ValueError):m.image_header(picture()[:-3])
 def test_jpeg_dimensions_and_truncation(self):
  data=picture('JPEG');self.assertEqual(m.inspect_image(data)['size'],[17,11])
  with self.assertRaises(ValueError):m.image_header(data[:-2])
 def test_geometry_and_uv_are_separate(self):
  first=m.describe_glb(self.raw);second=m.describe_glb(fixture(uv=.125));first.update(name='original',sha256=m.sha(self.raw))
  result=m.compare_source(second,first)
  self.assertTrue(result['geometry_accessors_byte_exact']);self.assertFalse(result['uv_accessors_byte_exact'])
  self.assertFalse(result['image_slot_lineage_candidate'])
 def test_valid_but_hash_mismatch_is_failure(self):
  (self.menu/'kawa.glb').write_bytes(fixture(uv=.125));report=self.run_report()
  self.assertEqual(report['status'],'partial_failed');self.assertEqual(report['hashes_matched'],17)
  self.assertIn('SHA-256',next(r for r in report['files'] if r['name']=='kawa.glb')['error'])
 def test_missing_file_writes_partial_json_without_asset_mutation(self):
  (self.menu/'woda.png').unlink();before={p.name:m.sha(p.read_bytes()) for p in self.menu.iterdir()};out=self.root/'report.json'
  with contextlib.redirect_stdout(io.StringIO()):
   code=m.main(['--menu-dir',str(self.menu),'--manifest',str(self.manifest),'--owner-inventory',str(self.owner),'--out',str(out)])
  report=json.loads(out.read_text());self.assertEqual(code,1);self.assertEqual(report['status'],'partial_failed');self.assertEqual(report['hashes_matched'],17)
  self.assertEqual(before,{p.name:m.sha(p.read_bytes()) for p in self.menu.iterdir()})
 def test_refuse_input_overwrite(self):
  before=self.manifest.read_bytes()
  with self.assertRaisesRegex(ValueError,'overwrite inputs'):m.main(['--menu-dir',str(self.menu),'--manifest',str(self.manifest),'--owner-inventory',str(self.owner),'--out',str(self.manifest)])
  self.assertEqual(before,self.manifest.read_bytes())
if __name__=='__main__':unittest.main(verbosity=2)
