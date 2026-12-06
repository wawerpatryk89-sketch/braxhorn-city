"""Render the camp's actual restored fighter clips as a side-by-side MP4 before Unity."""
from pathlib import Path
import sys
import subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'twarz'))
from podglad import postac, tekstura

W, H, FPS = 800, 460, 24
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'
BOLD = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
white = (244,246,242)
sections = (
    ('Bieżnia i dojście','Chód','ADVENTURE_WALK'),
    ('Bieżnia i dojście','Bieg','ENTRY_RUN'),
    ('Tarcze i walka','Lekki cios ręką','LIGHT_PUNCH'),
    ('Tarcze','Dwa ciosy rękami','DOUBLE_PUNCH'),
    ('Ring i klatka','Mocny cios ręką','HEAVY_PUNCH'),
    ('Tarcze i walka','Lekkie kopnięcie','LIGHT_KICK'),
    ('Tarcze i walka','Mocne kopnięcie','HEAVY_KICK'),
    ('Gruszki unikowe','Unik w lewo','LEAN:L'),
    ('Gruszki unikowe','Unik w prawo','LEAN:P'),
    ('Ring i klatka','Wysoki blok','BLOCK'),
    ('Ring i klatka','Niski blok','BLOCK_LOW'),
    ('Ring i klatka','Reakcja na trafienie','HIT_R1_HEAD'),
)


def normalize(v):
    return v/max(1e-9,np.linalg.norm(v))


def clip_frames(person, tex, action):
    action, _, slip = action.partition(':')
    times = person.akcja(action)[1]
    first_time, last_time = 0., float(times[-1])
    n = max(1,round(times[-1]*FPS))
    # Align the original anatomical forward axis once. Leave shoulder rotation
    # and the vertical motion of the hips intact throughout the clip.
    first = person.swiat(person.lokal(action,0))
    forward = sum((person.pozycja(first,side+'ToeBase')-person.pozycja(first,side+'Foot')
                   for side in ('Left','Right')),np.zeros(3))
    forward[1]=0
    front=normalize(forward)
    side=normalize(np.cross([0,1,0],front))
    eye=normalize(.77*front+.87*side+[0,.14,0])
    right=normalize(np.cross([0,1,0],eye))
    view=np.column_stack((right,np.cross(eye,right),eye))
    if slip:
        right_side=person.pozycja(first,"RightArm")-person.pozycja(first,"LeftArm")
        right_side[1]=0
        right_side=normalize(right_side)
        head0=person.pozycja(first,"Head")
        heights=[]
        for k in range(len(times)):
            pose=person.swiat(person.lokal(action,k))
            heights.append((person.pozycja(pose,"Head")-head0)@right_side)
        curve=np.array(heights)*(-1 if slip=="L" else 1)
        peak=int(curve.argmax())
        if curve[peak]<=1e-6:
            raise ValueError(f"{person.kat}: missing {slip} head excursion")
        gate=curve[peak]*.15
        lo=hi=peak
        while lo and curve[lo]>gate:lo-=1
        while hi+1<len(curve) and curve[hi]>gate:hi+=1
        first_time,last_time=float(times[lo]),float(times[hi])
        n=max(2,round((last_time-first_time)*FPS)+1)
        print("DODGE_REVIEW",person.kat,slip,lo,peak,hi,round(curve[peak],3),flush=True)
    frames=[]
    for j in range(n):
        k=int(np.argmin(np.abs(times-min(last_time,first_time+j/FPS))))
        world=person.swiat(person.lokal(action,k))
        sk=person.skin(world)
        hip=person.pozycja(first if slip else world,'Hips')
        projected=(sk[:,:3]-hip*[1,0,1])@view
        if j==0:
            uvs=sk[:,6:8].reshape(-1,3,2)
            # Original texture at each triangle centroid. Z-sort subpixel
            # triangles on the small phone-sized review panel.
            u,v=uvs.mean(axis=1).T
            colors=tex[((1-v)%1*(tex.shape[0]-1)).astype(int),(u%1*(tex.shape[1]-1)).astype(int)].astype(float)
        shade=.75+.29*np.maximum(0,sk[:,3:6].reshape(-1,3,3).mean(axis=1)@normalize(eye+[0,1,0]))
        packed=np.clip(colors*shade[:,None],0,255).astype(np.uint8)
        frames.append((projected.astype(np.float32).reshape(-1,3,3),packed))
    # One camera window for the whole movement, including fully extended kicks.
    low=np.min([p.min(axis=(0,1)) for p,_ in frames],axis=0)
    high=np.max([p.max(axis=(0,1)) for p,_ in frames],axis=0)
    center=(low+high)*.5
    scale=min(360/max(.001,high[0]-low[0]),337/max(.001,high[1]-low[1]))
    result=[]
    for points,colors in frames:
        xy=np.rint((points[:,:,:2]-center[:2])*[scale,-scale]+[W/4,180]).astype(int)
        order=np.argsort(points[:,:,2].mean(axis=1))
        im=Image.new('RGB',(W//2,360),(224,229,225))
        draw=ImageDraw.Draw(im)
        for idx in order:
            draw.polygon(tuple(xy[idx].ravel().tolist()),fill=tuple(colors[idx]))
        result.append(im)
    return result


def main(output):
    people=[postac(k) for k in ('BRAX','NYXA')]
    textures=[tekstura(k) for k in ('BRAX','NYXA')]
    labels=[ImageFont.truetype(BOLD,15),ImageFont.truetype(BOLD,25),ImageFont.truetype(FONT,14)]
    proc=subprocess.Popen(['ffmpeg','-nostdin','-v','error','-y','-f','rawvideo','-pixel_format','rgb24',
                           '-video_size',f'{W}x{H}','-framerate',str(FPS),'-i','-','-an','-c:v','libx264',
                           '-preset','veryfast','-crf','18','-pix_fmt','yuv420p','-movflags','+faststart',output],stdin=subprocess.PIPE)
    try:
        for area,title,action in sections:
            panels=[clip_frames(p,t,action) if (Path(p.kat)/'actions'/(action.split(':')[0]+'.bytes')).is_file() else []
                    for p,t in zip(people,textures)]
            if not any(panels):
                raise ValueError(f'Missing active move {action}')
            duration=max(FPS*2,max(map(len,panels)))
            print('REVIEW_CLIP',action,[len(c) for c in panels],flush=True)
            for i in range(duration):
                im=Image.new('RGB',(W,H),(27,38,36));d=ImageDraw.Draw(im)
                for side,frames in enumerate(panels):
                    if frames:
                        im.paste(frames[i%len(frames)],(side*W//2,28))
                    else:
                        d.text((side*W//2+18,160),'Brak przypisanego klipu',font=labels[2],fill=white)
                    d.text((side*W//2+15,4),('BRAX','NYXA')[side],font=labels[0],fill=white)
                d.line((W//2,28,W//2,388),fill=(72,84,77),width=2)
                d.text((14,393),title,font=labels[1],fill=white)
                d.text((15,430),area+'   /   oryginalne klipy postaci',font=labels[2],fill=white)
                proc.stdin.write(im.tobytes())
    finally:
        proc.stdin.close()
        status=proc.wait()
    if status:
        raise SystemExit(status)


if __name__=='__main__':
    main(sys.argv[1])
