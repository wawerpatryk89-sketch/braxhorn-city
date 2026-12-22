"""Każde stanowisko z bliska, sprzęt na pierwszym planie. zblizenia.py <szer> <próbki> <po|przed|szkic> <lista|wszystkie> [noc]"""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
ZK={'skoki':((48.0,20.5,1.6),(52.6,24.7,.42),50),'drabinka':((46.95,12.4,1.75),(51.9,16.1,.15),56),'skakanka':((50.7,3.7,1.55),(54.5,6.15,1.15),50),'wahadlo':((47.3,-6.5,1.7),(52.2,-2.5,1.75),62),'gruszki':((48.3,-8.9,1.65),(52.4,-12.6,1.45),64),'tarcze':((20.0,-50.2,1.85),(26.9,-54.8,.55),58),'lina':((46.9,-34.8,1.7),(52.2,-29.8,3.7),78),'bale':((56.6,-35.0,1.9),(51.0,-40.7,.35),58),'przeciaganie':((57.2,-51.2,1.8),(51.4,-47.4,.05),54),
 'drazki':((29.5,29.8,1.7),(35.9,34.5,1.35),62),'porecze':((29.7,15.5,1.65),(35.5,19.5,.8),58),'stopnie':((30.0,-.5,1.85),(35.4,5.1,.35),58),'sanie':((30.4,-28.6,1.65),(35.0,-23.2,.35),56),'opony':((30.1,-48.8,1.85),(35.7,-44.3,.35),58),'rozgrzewka':((-18.7,26.7,1.85),(-10.8,31.0,.2),56),'liny':((6.5,24.9,1.75),(12.4,30.2,.2),56)}
if __name__=='__main__':
    import bibl; from bibl import *
    szer,spp,tr=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3]; L=list(ZK) if sys.argv[4]=='wszystkie' else sys.argv[4].split(',')
    if tr!='po':
        bpy.ops.wm.open_mainfile(filepath=BAZA+('oboz.blend' if tr=='przed' else 'premium_stanowiska.blend')); slonce(-125,34,3.8,(1,.86,.68)); bpy.context.scene.render.use_simplify=True; bpy.context.scene.cycles.texture_limit_render='2048'
        for k in L: render(BAZA+f'v/zb_{k}_{tr}.jpg',*ZK[k],szer,spp,.62,-.1)
