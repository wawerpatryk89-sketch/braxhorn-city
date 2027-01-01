from lib import *
def world(rot=0,strength=1.0,f='sky_4k.hdr',name='Niebo'):
    w=bpy.data.worlds.new(name); w.use_nodes=True; nt=w.node_tree; N=nt.nodes; e=N.new('ShaderNodeTexEnvironment'); e.image=img(f); tc=N.new('ShaderNodeTexCoord'); mp=N.new('ShaderNodeMapping'); mp.inputs['Rotation'].default_value=(0,0,rot)
    nt.links.new(tc.outputs['Generated'],mp.inputs[0]); nt.links.new(mp.outputs[0],e.inputs[0]); nt.links.new(e.outputs[0],N['Background'].inputs[0]); N['Background'].inputs[1].default_value=strength; return w
def cam(name,loc,target=None,rot=None,lens=24,shift=(0,0),c=None,dof=None,fstop=4):
    d=bpy.data.cameras.new(name); d.lens=lens; d.shift_x,d.shift_y=shift; d.clip_start=.02; d.clip_end=600; o=bpy.data.objects.new(name,d); o.location=loc
    if target is not None: o.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    else: o.rotation_euler=rot
    if dof: d.dof.use_dof=True; d.dof.focus_distance=dof; d.dof.aperture_fstop=fstop
    (c or bpy.context.scene.collection).objects.link(o); return o
def setup(s,w=1200,h=900,spp=32,exp=0,look='AgX - Medium High Contrast'):
    r=s.render; r.engine='CYCLES'; r.resolution_x=w;r.resolution_y=h;r.resolution_percentage=100; c=s.cycles; c.device='CPU'; c.samples=spp; c.use_adaptive_sampling=True; c.adaptive_threshold=.02; c.use_denoising=True; c.denoiser='OPENIMAGEDENOISE'
    c.max_bounces=10;c.diffuse_bounces=5;c.glossy_bounces=4;c.transmission_bounces=6;c.transparent_max_bounces=24; c.sample_clamp_indirect=8; c.caustics_reflective=False;c.caustics_refractive=False; r.use_persistent_data=False
    s.view_settings.view_transform='AgX'
    try: s.view_settings.look=look
    except Exception as e: print(e)
    try: s.view_settings.use_white_balance=True; s.view_settings.white_balance_temperature=7100; s.view_settings.white_balance_tint=10
    except Exception as e: print(e)
    s.view_settings.exposure=exp; r.image_settings.file_format='PNG'
