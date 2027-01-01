from core import *
def stage(hdr='kloofendal_48d_partly_cloudy_puresky_2k.hdr',strength=1.0,rot=0,exp=0,samples=24,res=(1200,675)):
    s=bpy.context.scene; s.render.engine='CYCLES'; c=s.cycles; c.samples=samples; c.use_denoising=True; c.denoiser='OPENIMAGEDENOISE'; c.adaptive_threshold=.03; s.render.resolution_x,s.render.resolution_y=res
    w=bpy.data.worlds.new('Niebo'); s.world=w; nt=w.node_tree
    e=nt.nodes.new('ShaderNodeTexEnvironment'); e.image=bpy.data.images.load(A+'/hdri/'+hdr,check_existing=True); m=nt.nodes.new('ShaderNodeMapping'); m.name='Obrot'; t=nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(t.outputs['Generated'],m.inputs[0]); nt.links.new(m.outputs[0],e.inputs[0])
    bg=[n for n in nt.nodes if n.type=='BACKGROUND'][0]; nt.links.new(e.outputs[0],bg.inputs[0]); bg.inputs[1].default_value=strength; m.inputs['Rotation'].default_value[2]=math.radians(rot)
    s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - Medium High Contrast'; s.view_settings.exposure=exp
    return s
def cam(name,loc,tgt,lens,shift=(0,0),coll_=None,fstop=None,focus=None):
    cd=bpy.data.cameras.new(name); cd.lens=lens; cd.shift_x,cd.shift_y=shift; cd.clip_start=.02; o=bpy.data.objects.new(name,cd); (coll_ or bpy.context.scene.collection).objects.link(o); o.location=loc; o.rotation_euler=(Vector(tgt)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    if fstop: cd.dof.use_dof=True; cd.dof.aperture_fstop=fstop; cd.dof.focus_distance=focus
    return o
def shot(o,path,samples=None):
    import time; s=bpy.context.scene; s.camera=o; s.render.filepath=path; t=time.time()
    if samples: s.cycles.samples=samples
    bpy.ops.render.render(write_still=True); print('RENDER',path,round(time.time()-t,1),flush=True)
