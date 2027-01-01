import sys,time,argparse; sys.path.insert(0,'/home/claude/dom/src')
import bpy,shot
a=argparse.ArgumentParser(); a.add_argument('--cams',nargs='*'); a.add_argument('--s',type=int,default=24); a.add_argument('--w',type=int,default=704); a.add_argument('--h',type=int,default=396); a.add_argument('--out',default='/tmp/p'); a.add_argument('--evi',type=float,default=1.6); a.add_argument('--evo',type=float,default=.35); a.add_argument('--tl',default=''); a.add_argument('--hdr',default=''); a.add_argument('--blend',default='/home/claude/dom/out/Dom.blend'); a=a.parse_args(sys.argv[1:])
bpy.ops.wm.open_mainfile(filepath=a.blend)
sc=bpy.context.scene
if a.hdr: shot.world(a.hdr,104)
GROUND={'20','21','22','23','24','25'}; UP={'30','31','32','33','34','35','24'}
VIS={'04':GROUND,'05':GROUND,'06':GROUND,'12':GROUND,'10':GROUND,'11':GROUND|{'35'},'07':{'30','31','35'},'08':{'32','35'},'09':{'33','35'},'13':{'34','35'},'14':{'26'},'16':{'31'},'17':{'25'}}
def viewlc(lc,n):
    if lc.name==n: return lc
    for c in lc.children:
        r=viewlc(c,n)
        if r: return r
for i_,c in enumerate(sorted(o.name for o in sc.objects if o.type=='CAMERA'),1):
    k=c.split('_')[1]
    if a.cams and k not in a.cams: continue
    inside=k in VIS
    for co in sc.collection.children:
        p=co.name[:2]; h=False
        if inside:
            if p in ('20','21','22','23','24','25','26','30','31','32','33','34','35'): h=p not in VIS[k]
            if p=='26' and k!='14': h=True
        else: h=(p=='90')
        co.hide_render=h
    sc.frame_set(i_); shot.setup(a.s,(a.w,a.h),ev=sc.view_settings.exposure); sc.cycles.adaptive_threshold=.03
    if inside: sc.cycles.max_bounces=12; sc.cycles.diffuse_bounces=6
    if a.tl: sc.render.use_simplify=True; sc.cycles.texture_limit_render=a.tl
    sc.render.use_texture_cache=True; sc.render.use_auto_generate_texture_cache=True
    fp=bpy.context.preferences.filepaths; [setattr(fp,k,'/home/claude/dom/txcache/') for k in fp.bl_rna.properties.keys() if 'texture_cache' in k]
    shot.render(c,f'{a.out}/{c}.png')
