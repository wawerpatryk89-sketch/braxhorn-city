import sys,json,re,collections
nr=sys.argv[1]; O=json.load(open(f'level{nr}.obiekty.json'))
def norm(n): return re.sub(r'[\s_\-#(]*\d+(\.\d+)?\)?\s*$','',re.sub(r'[\s_\-#(]*\d+(\.\d+)?\)?\s*$','',n)).strip()[:64]
if len(sys.argv)>2 and sys.argv[2]=='vol':
    V=[float(v) for v in sys.argv[3].split(',')]
    G=collections.Counter();C=collections.Counter();B={}
    for p,t,lo,hi,en,sb in O:
        if hi[0]<V[0] or lo[0]>V[1] or hi[1]<V[2] or lo[1]>V[3] or hi[2]<V[4] or lo[2]>V[5]: continue
        k=' > '.join(norm(x) for x in p[:3]); G[k]+=t; C[k]+=1
        b=B.setdefault(k,[1e9,-1e9,1e9,-1e9,1e9,-1e9])
        b[0]=min(b[0],lo[0]);b[1]=max(b[1],hi[0]);b[2]=min(b[2],lo[1]);b[3]=max(b[3],hi[1]);b[4]=min(b[4],lo[2]);b[5]=max(b[5],hi[2])
    print('w bryle',V,': grup',len(G),'trójkątów',sum(G.values()))
    for k,t in sorted(G.items(),key=lambda kv:-C[kv[0]])[:int(sys.argv[4]) if len(sys.argv)>4 else 45]:
        b=B[k]; print(f'{t:8} tr ×{C[k]:<4} x {b[0]:.1f}..{b[1]:.1f} y {b[2]:.1f}..{b[3]:.1f} z {b[4]:.1f}..{b[5]:.1f} | {k[:120]}')
else:
    lv=int(sys.argv[2]) if len(sys.argv)>2 else 2
    G=collections.Counter();C=collections.Counter()
    for p,t,lo,hi,en,sb in O:
        k=' > '.join(norm(x) for x in p[:lv]); G[k]+=t; C[k]+=1
    print('razem',sum(G.values()))
    for k,t in G.most_common(int(sys.argv[3]) if len(sys.argv)>3 else 30): print(f'{t:9} tr ×{C[k]:<5} | {k[:130]}')
