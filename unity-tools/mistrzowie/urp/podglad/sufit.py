#!/usr/bin/env python3
"""Podgląd sufitów LED bez Unity: ten sam kod (fragment OBRAZ-KOSMOS z BraxSufitLED.shader) liczony lokalnie w OpenGL.
    sufit.py atrium|kino czas[,czas…] wynik.png     albo     sufit.py atrium|kino film sekundy wynik.mp4"""
import re, subprocess as sp, sys
from pathlib import Path
import moderngl, numpy as np
from PIL import Image
TU = Path(__file__).resolve().parent; SU = TU.parent / 'projekt/Assets/Mistrzowie/G1Sufit'; OBR = Path(sys.argv.pop(1)) if len(sys.argv) > 1 and Path(sys.argv[1]).is_dir() else SU
def glsl(t):
    for a, b in ((r'\bfloat([234])\b', r'vec\1'), (r'\bfrac\b', 'fract'), (r'\blerp\b', 'mix'), (r'\bsaturate\(', 'sat('), (r'\btex2Dlod\((\w+), vec4\(', r'lod4(\1, vec4('), (r'\btex2D\(', 'texture('), (r'\batan2\(', 'atan('), (r'\bfmod\(', 'mod(')): t = re.sub(a, b, t)
    return t
h = (SU / 'BraxSufitLED.shader').read_text(encoding='utf-8'); kos = glsl(h[h.index('// OBRAZ-KOSMOS (początek'):h.index('// OBRAZ-KOSMOS (koniec)')])
kos = re.sub(r'(?<![\w.])(\d+)(?![\w.])', r'\1.', kos)          # liczby całkowite w wyrażeniach zmiennoprzecinkowych
FS = '''#version 450
uniform sampler2D _Niebo,_Gwiazdy,_Maski; uniform float czas, _Kafel, tryb, _Zwierzat; uniform vec4 _Slonce; uniform vec3 oko; uniform mat3 K; uniform vec2 roz; out vec4 wy;
float sat(float x){return clamp(x,0.,1.);} vec3 sat(vec3 x){return clamp(x,0.,1.);} vec4 lod4(sampler2D s, vec4 u){return textureLod(s,u.xy,u.w);}
''' + kos + '''
vec3 krz(vec3 x){const float a=.2,b=.29,c=.24,d=.272,e=.02,f=.3; return ((x*(a*x+c*b)+d*e)/(x*(a*x+b)+d*f))-e/f;}
vec3 neutral(vec3 x){ vec3 w=1./krz(vec3(5.3)); return clamp(krz(x*w)*w,0.,1.); }          // jak NeutralTonemap w URP
float Brz(float t,float L,float f){float s=abs(2.*t-1.);return pow(max(0.,1.-s*s*s),.42)*min(1.,.90+.075*sin(t*L*1.05+f)+.045*sin(t*L*2.2+f*2.3));}
void main(){ vec2 xy=(gl_FragCoord.xy*2.-roz)/roz.y; vec3 d=normalize(K*vec3(xy,1.6)); vec3 c=vec3(.42,.43,.45);
 if(tryb<.5){ const float R=9.35,H=7.35,Y=12.5,z0=-12.6,z1=27.6; vec3 o=oko; float yy=(Y-o.y); vec2 a=vec2(d.x/R,d.y/H),b=vec2(o.x/R,(o.y-Y)/H); float A=dot(a,a),B=dot(a,b),C=dot(b,b)-1.,D=B*B-A*C; c=vec3(.55,.56,.58)*(.35+.65*max(d.y,0.));
  if(D>0.&&d.y>0.){ float s=(-B+sqrt(D))/A; vec3 q=o+d*s; if(q.y>Y&&q.z>z0&&q.z<z1){ float st=degrees(atan((q.y-Y)/H,-q.x/R)); float t=(q.z-z0)/(z1-z0),dl=z1-z0; float tt=clamp((t*dl-1.9)/(dl-3.8),0.,1.); float lo=90.-68.*Brz(tt,dl*.36,3.1),hi=90.+68.*Brz(tt,dl*.36,.6);
    if(st>lo&&st<hi){ float u=0.; const int n=40; float s0=11.; for(int i=0;i<n;i++){ float m=radians(11.+(st-11.)*(float(i)+.5)/float(n)); u+=radians((st-11.)/float(n))*length(vec2(R*sin(m),H*cos(m))); } vec2 p=vec2(u-11.6,q.z); vec3 N=-normalize(vec3(-cos(radians(st))/R,sin(radians(st))/H,0.)); vec3 T=normalize(cross(vec3(0,0,1),N)); vec2 k=vec2(dot(d,T),d.z)/max(.24,-dot(d,N)); k*=min(1.0,2.2/max(.001,length(k))); c=Kosmos(p,k,czas)*1.15; }
    else { float e=min(abs(st-lo),abs(st-hi)); c=vec3(.80,.81,.83)*(.55+.45*exp(-e*.25))+vec3(1.,.82,.55)*exp(-e*1.4)*1.2; } } } }
 else { float Y=5.4; if(d.y>.02){ float s=(Y-oko.y)/d.y; vec3 q=oko+d*s; if(abs(q.x)<13.&&abs(q.z)<9.4){ vec2 k=d.xz/max(.24,d.y); k*=min(1.0,2.2/max(.001,length(k))); c=Planety(q.xz+_Slonce.zw,k,czas)*1.15; } else c=vec3(.10,.10,.11); } else c=vec3(.05); }
 c=neutral(c); wy=vec4(pow(c,vec3(1./2.2)),1.); }
'''
def kadr(ctx, pr, fbo, tryb, t, W, H, oko, cel):
    z = np.array(cel, float) - oko; z /= np.linalg.norm(z); x = np.cross([0, 1, 0], z); x /= np.linalg.norm(x); y = np.cross(z, x); M = np.stack([x, y, z], 1)
    def u(n, v):
        if n in pr: pr[n].value = v
    u('czas', float(t)); u('tryb', 0. if tryb == 'atrium' else 1.); u('_Kafel', 32.); u('_Zwierzat', 1.); u('_Slonce', (0., 0., -65.9, 40.) if tryb == 'kino' else (-7., 19., 0., 0.)); u('oko', tuple(oko)); u('K', tuple(M.T.ravel())); u('roz', (float(W), float(H))); fbo.use(); VAO.render(moderngl.TRIANGLES); return np.frombuffer(fbo.read(components=3, alignment=1), np.uint8).reshape(H, W, 3)[::-1]
if __name__ == '__main__':
    tryb, co = sys.argv[1], sys.argv[2]; W, H = (1280, 720); ctx = moderngl.create_standalone_context(backend='egl'); pr = ctx.program(vertex_shader='#version 450\nin vec2 p; void main(){gl_Position=vec4(p,0.,1.);}', fragment_shader=FS); VAO = ctx.vertex_array(pr, [(ctx.buffer(np.array([-1, -1, 3, -1, -1, 3], 'f4')), '2f', 'p')]); fbo = ctx.framebuffer([ctx.texture((W, H), 4)])
    for i, (n, f) in enumerate((('_Niebo', 'g1_sufit_kosmos.jpg' if tryb == 'kino' else 'g1_sufit_galaktyka.jpg'), ('_Gwiazdy', 'g1_sufit_gwiazdy.jpg'), ('_Maski', 'g1_sufit_maski.jpg'))):
        a = np.asarray(Image.open(OBR / f if (OBR / f).exists() else SU / f).convert('RGB'))[::-1]; a = a if n == '_Maski' else np.where(a / 255. <= .04045, a / 255. / 12.92, ((a / 255. + .055) / 1.055) ** 2.4)
        t = ctx.texture((a.shape[1], a.shape[0]), 3, (a.astype(np.float32) / (255. if n == '_Maski' else 1.)).astype('f2').tobytes(), dtype='f2'); t.build_mipmaps(); t.repeat_x = t.repeat_y = True; t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.anisotropy = 8.; t.use(i)
        if n in pr: pr[n].value = i
    oko, cel = ((np.array([-1.5, 2.1, 24.]), [.5, 13., 13.]) if tryb == 'atrium' else (np.array([-3., 2., -9.]), [0., 5.6, -1.2]))
    if co == 'film':
        s, o = float(sys.argv[3]), sys.argv[4]; ff = sp.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', '24', '-i', '-', '-c:v', 'libx264', '-crf', '20', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', o], stdin=sp.PIPE)
        for i in range(int(s * 24)): ff.stdin.write(kadr(ctx, pr, fbo, tryb, 20 + i / 24, W, H, oko, cel).tobytes())
        ff.stdin.close(); ff.wait()
    else: Image.fromarray(np.concatenate([kadr(ctx, pr, fbo, tryb, float(t), W, H, oko, cel) for t in co.split(',')], 0)).save(sys.argv[3])
