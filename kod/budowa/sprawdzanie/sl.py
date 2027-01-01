import sys,json; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
J="""async([a,b])=>{const D=APP.D(),SI=APP.SI(),W=[];const P=D.P.filter(p=>!p.zn).slice(a,b);for(const p of P){APP.id=p.id;const sz=(await APP.szkielet(p.id)).sz;for(const n of APP.potrzebne(p)){const s=SI[n],z=APP.zrodlo(p,s);if(!z)continue;try{const c=await APP.klip(z.key),o=APP.opcje(s,c),r=APP.gotowy(c,o,sz,s),m=Gra.slizg(r,sz);W.push([p.id,n,s.d,z.t,o.idzie?1:0,r.v||0,sz.biodraY,m.v,m.pk])}catch(e){W.push([p.id,n,'BLAD',String(e)])}}}return W}"""
def s(pg):
    n=pg.evaluate("APP.D().P.filter(p=>!p.zn).length"); print(n, pg.evaluate("async()=>{const p=APP.D().P[0];const sz=(await APP.szkielet(p.id)).sz;return Object.keys(sz).slice(0,12).join()}"))
    W=[]
    for a in range(0,n,6): W+=pg.evaluate(J,[a,a+6])
    json.dump(W,open('/tmp/sl.json','w')); print(len(W))
go(s,412,915,1)
