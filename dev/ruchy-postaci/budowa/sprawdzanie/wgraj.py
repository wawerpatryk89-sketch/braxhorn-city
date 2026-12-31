import sys,json,base64; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
P=json.load(open('/tmp/pliki.json')); KU=[k for k in P if k.startswith('kurier')][0]
def info(pg): return pg.evaluate("(document.querySelector('#info')||document.querySelector('.info')||{}).textContent||''")
def s(pg):
    pg.evaluate("()=>{window.claude={use:async n=>n==='downloads'?{save:async o=>{const b=new Uint8Array(await o.data.arrayBuffer());let s='';for(let i=0;i<b.length;i+=32768)s+=String.fromCharCode(...b.subarray(i,i+32768));window.__zip=[o.filename,btoa(s)]}}:Promise.reject(Error('brak'))}}")
    with pg.expect_file_chooser() as fc: pg.locator('.k.dod').first.click()
    fc.value.set_files([P['wiechu'][0],P['wiechu'][1]]); pg.wait_for_selector('#nim',timeout=90000); pg.wait_for_timeout(500); pg.screenshot(path='/tmp/w1.png'); print('1',pg.locator('#ark p').first.text_content())
    pg.fill('#nim','Mój nowy'); pg.click('#ndo'); pg.wait_for_timeout(5000); pg.screenshot(path='/tmp/w2.png'); print('2',info(pg))
    pg.get_by_text('Postacie',exact=True).last.click(); pg.wait_for_timeout(500)
    with pg.expect_file_chooser() as fc: pg.locator('.k.dod').first.click()
    fc.value.set_files(['/tmp/ewa.glb',P['ewa'][1]]); pg.wait_for_selector('#nim',timeout=90000); print('3 GLB',pg.locator('#ark p').first.text_content()); pg.select_option('#npl','1'); pg.fill('#nim','Ewa GLB'); pg.click('#ndo'); pg.wait_for_timeout(5000); pg.screenshot(path='/tmp/w3.png'); print('3',info(pg))
    # znajomy
    zid=pg.evaluate("APP.D().P.find(p=>p.zn).id"); pg.evaluate("i=>APP.otworz(i)",zid); pg.wait_for_timeout(2500); pg.screenshot(path='/tmp/w4.png'); print('4',zid,pg.evaluate("document.querySelector('#lista,#panel,main')?.innerText.slice(0,500)"))
    # animacja z pliku
    pg.get_by_text('Ruchy',exact=True).last.click(); pg.wait_for_timeout(800)
    with pg.expect_file_chooser() as fc: pg.get_by_text('Dodaj ruchy z plików').click()
    fc.value.set_files(['/home/claude/brax/lib/T/Bencao.fbx','/home/claude/brax/lib/T/Big Jump.fbx']); pg.wait_for_timeout(6000); pg.screenshot(path='/tmp/w5.png'); print('5',info(pg))
    pg.get_by_text('Zrób nowy ruch').click(); pg.wait_for_timeout(3500); pg.screenshot(path='/tmp/w6.png')
    pg.evaluate("()=>{const z=document.querySelector('#zam');z&&z.click()}"); pg.evaluate("()=>{const z=APP.D().Z[14];APP.otworz(z.id)}"); pg.wait_for_timeout(5000); pg.screenshot(path='/tmp/w7.png')
    # zapis
    pg.evaluate("i=>APP.otworz(i)",KU); pg.wait_for_timeout(3000); pg.click('#zapp'); pg.wait_for_function('window.__zip',timeout=120000); z=pg.evaluate('window.__zip'); open('/tmp/'+z[0],'wb').write(base64.b64decode(z[1])); print('7',z[0],len(z[1])*3//4>>10,'KB',info(pg))
go(s,412,915,1)
