import json,struct,numpy as np,pathlib
for f in ['ZAGLOWY_17_5','KATAMARAN_18_5']:
 path=pathlib.Path('unity-city/Assets/Braxhorn/FlotaV6')/(f+'.glb')
 with path.open('rb') as g:
  head=g.read(20);j=json.loads(g.read(struct.unpack('<I',head[12:16])[0]));g.read(8); buf=g.read()
 for nd in j['nodes']:
  n=nd['name']
  if n.startswith(('mainsail','jib')):
   pr=j['meshes'][nd['mesh']]['primitives'][0];acc=j['accessors'][pr['attributes']['POSITION']];b=j['bufferViews'][acc['bufferView']]
   a=np.ndarray((acc['count'],3),'<f4',buf,b.get('byteOffset',0)+acc.get('byteOffset',0),strides=(b.get('byteStride',12),4))
   a=a+np.array(nd.get('translation',[0,0,0]))
   print(n,len(a),a.min(0).round(2),a.max(0).round(2)) if 'edge' in n or 'sail__' in n or 'jib__' in n else None
   if n in ('mainsail__sail','jib__sail'):
    for y in [a[:,1].min(),a[:,1].max(),a[:,1].mean()]:
     z=a[abs(a[:,1]-y)<.19]; print(y.round(2), (z.min(0).round(3),z.max(0).round(3)) if len(z) else 'x')
    np.savetxt(str(pathlib.Path(__file__).parent)+'/'+f+n+'.txt',a,fmt='%g')
