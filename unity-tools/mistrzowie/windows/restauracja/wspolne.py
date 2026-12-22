import bpy,sys,os,json,math,re,time,collections
import numpy as np
W='/home/claude/win/restauracja/'; G=W+'gra/'
BLEND=W+'zip/BRAXHORN_Restauracja_Marina_V3/model/Restauracja_BRAXHORN_z_zaloga_v3.blend'
def otworz(): bpy.ops.wm.open_mainfile(filepath=BLEND,load_ui=False)
BOX=['orzech','parkiet','kafle podłogi kuchni','orzech pion','kafle kuchni','skóra koniak','welur bursztyn','len jasny','welur zielony','kamień tarasu','teak','skóra fartuch']
KAFLE={'kamień murowany':(2.0,2048),'trawertyn':(2.0,1024),'trawertyn ciemny':(2.0,2048),'marmur biały':(4.0,2048),'marmur czarny':(4.0,2048),'onyks':(3.2,2048)}      # materiały z szumu: bok kafla w metrach, piksele
def plik(n): return re.sub(r'[^a-z0-9]+','_',n.lower().translate(str.maketrans('ąćęłńóśźż','acelnoszz'))).strip('_')
def principled(m): return next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
