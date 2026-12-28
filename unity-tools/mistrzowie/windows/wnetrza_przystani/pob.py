import json,sys,os,subprocess,struct,base64
def g(u,o=None):
    r=subprocess.run(['curl','-sSL','-m','90',u]+(['-o',o] if o else []),capture_output=True); return r.stdout
def pobierz(n,roz='1k'):
    wy='glb/%s.glb'%n
    if os.path.exists(wy): return os.path.getsize(wy)
    f=json.loads(g('https://api.polyhaven.com/files/'+n)); q=f['gltf'][roz]['gltf']; os.makedirs('t',exist_ok=True); os.makedirs('glb',exist_ok=True); j=json.loads(g(q['url'])); inc=q['include']; bufs=b''; mapa=[]
    for b in j['buffers']: d=g(inc[b['uri']]['url']); mapa.append(len(bufs)); bufs+=d+b'\0'*((4-len(d)%4)%4)
    for bv in j['bufferViews']: bv['byteOffset']=bv.get('byteOffset',0)+mapa[bv['buffer']]; bv['buffer']=0
    for im in j.get('images',[]):
        d=g(inc[im['uri']]['url']); u=im.pop('uri'); im['bufferView']=len(j['bufferViews']); im['mimeType']='image/png' if u.endswith('.png') else 'image/jpeg'; j['bufferViews'].append({'buffer':0,'byteOffset':len(bufs),'byteLength':len(d)}); bufs+=d+b'\0'*((4-len(d)%4)%4)
    j['buffers']=[{'byteLength':len(bufs)}]; js=json.dumps(j,separators=(',',':')).encode(); js+=b' '*((4-len(js)%4)%4)
    open(wy,'wb').write(struct.pack('<4sII',b'glTF',2,28+len(js)+len(bufs))+struct.pack('<I4s',len(js),b'JSON')+js+struct.pack('<I4s',len(bufs),b'BIN\0')+bufs); return len(bufs)
if __name__=='__main__':
    for n in sys.argv[1:]:
        try: print(n,round(pobierz(n)/1e6,1),flush=True)
        except Exception as e: print(n,'BŁĄD',repr(e)[:120],flush=True)
