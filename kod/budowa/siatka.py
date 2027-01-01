# 478 punktów twarzy (MediaPipe Face Mesh) na neutralnych głowach
import json,glob,os,base64
from playwright.sync_api import sync_playwright
N='/home/claude/brax/twarz/nm/node_modules/@mediapipe/face_mesh/'; D='/home/claude/brax/twarz/'; WSP={}; SRD={}
with sync_playwright() as p:
    b=p.chromium.launch(args=['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']); pg=b.new_page()
    pg.on('pageerror',lambda e:print('ERR',e.message[:200]))
    def rt(r):
        q=r.request.url.split('localhost/')[1]
        if q=='': return r.fulfill(body='<canvas></canvas><script src="/fm/face_mesh.js"></script>',content_type='text/html')
        f=N+q[3:] if q.startswith('fm/') else D+'neu/'+q
        ct='application/wasm' if f.endswith('.wasm') else 'application/javascript' if f.endswith('.js') else 'image/png' if f.endswith('png') else 'application/octet-stream'
        return r.fulfill(path=f,content_type=ct) if os.path.exists(f) else r.fulfill(status=404)
    pg.route('**/*',rt); pg.goto('http://localhost/')
    pg.evaluate("""async()=>{window.fm=new FaceMesh({locateFile:f=>'/fm/'+f});fm.setOptions({staticImageMode:true,maxNumFaces:1,refineLandmarks:true,minDetectionConfidence:.2});fm.onResults(r=>window.wyn=r.multiFaceLandmarks&&r.multiFaceLandmarks[0]);await fm.initialize()}""")
    o={}
    for f in sorted(glob.glob(D+'neu/*.png')):
        i=os.path.basename(f)[:-4]
        r=pg.evaluate("""async n=>{const im=new Image;im.src='/'+n;await im.decode();for(const k of[1,.8,1.3]){const c=document.createElement('canvas');c.width=c.height=768;const x=c.getContext('2d');x.fillStyle='#808080';x.fillRect(0,0,768,768);const w=768*k;x.drawImage(im,(768-w)/2,(768-w)/2,w,w);window.wyn=null;await fm.send({image:c});if(window.wyn)return window.wyn.map(p=>[((p.x-.5)/k+.5),((p.y-.5)/k+.5),p.z/k].map(v=>+v.toFixed(5)))}return null}""",i+'.png')
        # drugi i trzeci przebieg na wyciętej twarzy
        for _ in range(3):
            if not r: break
            xs=[p[0] for p in r]; ys=[p[1] for p in r]; cx=(min(xs)+max(xs))/2; cy=(min(ys)+max(ys))/2; w=max(max(xs)-min(xs),max(ys)-min(ys))*WSP.get(i,1.55)
            if i in SRD: cx,cy,w=SRD[i]
            q=pg.evaluate("""async([n,cx,cy,w])=>{const im=new Image;im.src='/'+n;await im.decode();const c=document.createElement('canvas');c.width=c.height=768;const x=c.getContext('2d');x.fillStyle='#808080';x.fillRect(0,0,768,768);const k=1/w;x.imageSmoothingQuality='high';x.drawImage(im,(0.5-cx*k)*768,(0.5-cy*k)*768,768*k,768*k);window.wyn=null;await fm.send({image:c});return window.wyn?window.wyn.map(p=>[(p.x-.5)/k+cx,(p.y-.5)/k+cy,p.z/k].map(v=>+v.toFixed(5))):null}""",[i+'.png',cx,cy,w])
            if q: r=q
        if r: o[i]=r
        else: print('bez twarzy',i)
    json.dump(o,open(D+'siatka.json','w')); print(len(o)); b.close()
