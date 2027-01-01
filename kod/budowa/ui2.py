import sys,re,os
from playwright.sync_api import sync_playwright
NM='/home/claude/work/nm/node_modules/three/'; A='/home/claude/app2/'; P='/home/claude/brax/pub/'
def go(steps,w=412,h=915,scale=1.5,touch=True,foto=False):
    with sync_playwright() as p:
        b=p.chromium.launch(args=['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']); cx=b.new_context(viewport={'width':w,'height':h},device_scale_factor=scale,has_touch=touch); pg=cx.new_page()
        pg.on('console',lambda m:None if any(x in m.text for x in('GL Driver','no longer','ERR_FAILED','GPU stall')) else print('LOG',m.type,m.text[:400])); pg.on('pageerror',lambda e:print('ERR',e.message[:400],(e.stack or '')[:500]))
        def rt(r):
            u=r.request.url; m=re.search(r'three@0\.147\.0/(.*)',u)
            if m: return r.fulfill(path=NM+m.group(1),content_type='application/javascript')
            if u.startswith('http://localhost/'):
                q=u[17:].split('?')[0] or 'index.html'; f=A+q if os.path.exists(A+q) else '/home/claude/w/'+q
                if os.path.exists(f): return r.fulfill(path=f)
                g='/home/claude/w/'+q
                if os.path.exists(g): return r.fulfill(path=g)
                return r.fulfill(status=404)
            if u.startswith(('blob:','data:')): return r.continue_()
            return r.abort()
        pg.route('**/*',rt); pg.goto('http://localhost/index.html'); 
        if foto: pass
        pg.wait_for_function('window.APP&&APP.gotowe',timeout=60000); pg.wait_for_timeout(600); r=steps(pg); b.close(); return r
