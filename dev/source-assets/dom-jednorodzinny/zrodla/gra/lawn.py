src=open('/home/claude/game/src/cards.py').read(); src=src[:src.index('import sys as _s')]; exec(src)
ps=[garden.grass_patch(f'g{i}',1.0,6500,i) for i in range(4)]; ob=[]
for a in range(-2,3):
    for b in range(-2,3):
        k=(a%2)*2+(b%2); ob.append(copy(ps[k],(a+.5-.5,b+.5-.5,0),0))
for p in ps: bpy.data.objects.remove(p)
M['ziemia_t']=plain('ziemia_t',(.030,.055,.012),.9); ob.append(box('spod',-3,3,-3,3,-.05,-.003,'ziemia_t',bev=0)); bpy.context.view_layer.update()
bake(ob,.5,.5,2,2,4096,'TrawnikZywy',False,.035,8)
