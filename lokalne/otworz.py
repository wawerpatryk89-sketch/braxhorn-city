"""Udostępnij wyłącznie pliki edytora na pętli zwrotnej komputera."""
import http.server
from pathlib import Path
import threading
import webbrowser
from urllib.parse import urlsplit
from sumy import MODULY
from instaluj import ok,DEST

ROOT=Path(__file__).resolve().parent
ALLOWED={'/'+name for name in ('app.js','profile.js','engine.js','style.css','index.html')}
ALLOWED.update('/modules/'+s for s in (*MODULY,'licencje.txt','font-license.txt'))

class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self,*args,**kwargs):
        super().__init__(*args,directory=str(ROOT),**kwargs)
    def send_head(self):
        path=urlsplit(self.path).path
        if path=='/':path='/index.html'
        if path not in ALLOWED or self.headers.get('Host')!=self.server.origin:
            return self.send_error(404)
        self.path=path
        return super().send_head()

if __name__=='__main__':
    if not all(ok(DEST/n,h) for n,h in MODULY.items()):
        raise SystemExit('Najpierw uruchom instaluj.py w tym samym katalogu.')
    with http.server.ThreadingHTTPServer(('127.0.0.1',0),Handler) as server:
        server.origin='127.0.0.1:'+str(server.server_port)
        url='http://'+server.origin+'/'
        print('Studio gotowe. Otwórz',url,'Zatrzymaj przez Ctrl+C.',flush=True)
        threading.Timer(.3,webbrowser.open,args=[url]).start()
        try:server.serve_forever()
        except KeyboardInterrupt:pass
