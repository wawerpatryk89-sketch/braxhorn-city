import sys,json,subprocess,numpy as np; from PIL import Image,ImageDraw
out=sys.argv[1]; D=json.loads(subprocess.check_output(['node','/home/claude/nagr/py/kl.js']+sys.argv[2:])); W,H=190,230; K=max(len(r['F']) for r in D); im=Image.new('RGB',(W*K,H*len(D)),'#111'); d=ImageDraw.Draw(im)
E=[(0,1),(1,2),(2,3),(3,4),(4,5),(3,6),(6,7),(7,8),(8,9),(3,14),(14,15),(15,16),(16,17),(0,10),(10,11),(11,12),(12,13),(0,18),(18,19),(19,20),(20,21)]
for r,x in enumerate(D):
    az=np.radians(x['az'] if x['az']==x['az'] and x['az'] is not None else 35); P=np.array([f['p'] for f in x['F']]); h=max(np.ptp(p[:,1]) for p in P); sc=(H-50)/1.15/h; gl=P[...,1].min()
    for c,f in enumerate(x['F']):
        q=P[c]; ce=q.mean(0); X=lambda v:(W*c+W/2+((v[0]-ce[0])*np.cos(az)-(v[2]-ce[2])*np.sin(az))*sc,H*r+H-18-(v[1]-gl)*sc)
        for a,b in E: d.line([X(q[a]),X(q[b])],fill='#ff8855' if (6<=b<=13) else '#55aaff' if b>=14 else '#ddd',width=3)
        d.line([(W*c+8,H*r+H-18),(W*c+W-8,H*r+H-18)],fill='#555'); d.text((W*c+4,H*r+3),f"{f['t']:.1f}",fill='#fff')
    d.text((40,H*r+3),x['n'],fill='#8bff3a')
im.save(out,quality=85)
