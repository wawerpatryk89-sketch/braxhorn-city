import sys,json; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
J="""async()=>{const D=APP.D(),ix={};D.K.forEach((k,i)=>ix[APP.klucz(k)]=i);const out=[];for(const p of D.P){if(p.zw||p.zn)continue;for(const n of Object.keys(APP.SI())){const z=APP.zrodlo(p,APP.SI()[n]);if(z&&ix[z.key]!==undefined)out.push([p.id,n,ix[z.key],n in p.need?1:0])}}return out}"""
def s(pg): json.dump(pg.evaluate(J),open('/tmp/pary.json','w'))
go(s,412,915,1)
