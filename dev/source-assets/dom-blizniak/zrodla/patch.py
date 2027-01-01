import bpy
f='/home/claude/deliver/Dom_blizniak/Dom_blizniak.blend'; bpy.ops.wm.open_mainfile(filepath=f)
w=bpy.data.worlds['Niebo_wieczor']; nt=w.node_tree; bg=nt.nodes['Background']; bg.inputs[1].default_value=.035
if not nt.nodes.get('Chlod'):
    x=nt.nodes.new('ShaderNodeMix'); x.name='Chlod'; x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=1; x.inputs[7].default_value=(.50,.68,1.0,1); l=bg.inputs[0].links[0]; src=l.from_socket; nt.links.new(src,x.inputs[6]); nt.links.new(x.outputs[2],bg.inputs[0])
S={q.name[0]:q for q in bpy.data.scenes}; v=S['3'].view_settings; v.exposure=3.9; v.white_balance_temperature=7000; v.white_balance_tint=10
S['2'].view_settings.white_balance_temperature=6300
for o in bpy.data.objects:
    if o.type=='LIGHT' and o.data.type=='AREA': o.visible_glossy=False
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=f,compress=True); print('OK patch')
