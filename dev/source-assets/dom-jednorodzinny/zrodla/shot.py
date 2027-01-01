import bpy,sys,math,time
from mathutils import Vector
def setup(samples=48,res=(1280,720),denoise=True,hdr='/home/claude/dom/hdri/sky_4k.hdr',rotz=0,strength=1,ev=0,look='AgX - Medium High Contrast'):
    s=bpy.context.scene; s.render.engine='CYCLES'; c=s.cycles; c.device='CPU'; c.samples=samples; c.use_adaptive_sampling=True; c.adaptive_threshold=.02; c.use_denoising=denoise
    if denoise:
        c.denoiser='OPENIMAGEDENOISE'; c.denoising_input_passes='RGB_ALBEDO_NORMAL'; c.denoising_prefilter='ACCURATE'
    c.max_bounces=10; c.diffuse_bounces=5; c.glossy_bounces=5; c.transparent_max_bounces=24; c.transmission_bounces=8; c.sample_clamp_indirect=6; c.caustics_reflective=False; c.caustics_refractive=False; c.use_light_tree=True; c.blur_glossy=.5
    s.render.resolution_x,s.render.resolution_y=res; s.render.resolution_percentage=100; s.render.use_persistent_data=False; s.render.threads_mode='AUTO'
    s.view_settings.view_transform='AgX'; 
    try: s.view_settings.look=look
    except Exception as e: print(e)
    s.view_settings.exposure=ev
def world(hdr,rotz=0,strength=1):
    w=bpy.data.worlds.get('Niebo') or bpy.data.worlds.new('Niebo'); bpy.context.scene.world=w; w.use_nodes=True; nt=w.node_tree; nt.nodes.clear(); N=nt.nodes; L=nt.links
    o=N.new('ShaderNodeOutputWorld'); b=N.new('ShaderNodeBackground'); e=N.new('ShaderNodeTexEnvironment'); e.image=bpy.data.images.load(hdr,check_existing=True); m=N.new('ShaderNodeMapping'); t=N.new('ShaderNodeTexCoord'); m.inputs['Rotation'].default_value[2]=math.radians(rotz); b.inputs[1].default_value=strength
    L.new(t.outputs['Generated'],m.inputs[0]); L.new(m.outputs[0],e.inputs[0]); L.new(e.outputs[0],b.inputs[0]); L.new(b.outputs[0],o.inputs[0]); return w
def cam(name,loc,target,hfov=70,shift=(0,0),level=False):
    c=bpy.data.cameras.get(name) or bpy.data.cameras.new(name); o=bpy.data.objects.get(name)
    if not o: o=bpy.data.objects.new(name,c); bpy.context.scene.collection.objects.link(o)
    c.sensor_width=36; c.lens=18/math.tan(math.radians(hfov/2)); c.shift_x,c.shift_y=shift; c.clip_start=.05; c.clip_end=2000; o.location=loc
    d=Vector(target)-Vector(loc)
    if level: d.z=0
    o.rotation_euler=d.to_track_quat('-Z','Y').to_euler(); return o
def render(camname,path,**k):
    bpy.context.scene.camera=bpy.data.objects[camname]; bpy.context.scene.render.filepath=path; t=time.time(); bpy.ops.render.render(write_still=True); print('RENDER',camname,round(time.time()-t,1),'s',flush=True)
