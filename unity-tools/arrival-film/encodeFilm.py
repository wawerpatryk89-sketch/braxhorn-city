"""Verify the complete Unity frame sequence, encode MP4 and export a contact sheet."""
from pathlib import Path
import hashlib
import json
import subprocess

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'arrival-render'


def run(args):
    subprocess.run(args,check=True)


def main():
    manifest=json.loads((OUT/'render-complete.json').read_text())
    assert manifest['frameCount']==1440 and manifest['fps']==24 and manifest['duration']==60
    assert manifest['playerBuild'] is False
    paths=[OUT/'frames'/f'{i:05}.png' for i in range(1440)]
    if any(not p.is_file() or p.stat().st_size<2000 for p in paths):
        raise ValueError('Incomplete/empty Unity frame sequence')
    if len(list((OUT/'frames').glob('*.png')))!=1440:
        raise ValueError('Unexpected frames; never concatenate another run')
    sample_hashes={hashlib.sha256(paths[i].read_bytes()).hexdigest() for i in range(0,1440,120)}
    if len(sample_hashes)<10:
        raise ValueError('Render appears frozen or repeated')
    mp4=OUT/'BRAXHORN_Przyjazd_na_oboz_PROBA_8.mp4'
    title=("drawtext=fontfile=/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf:"
           "text='BRAXHORN':fontsize=31:fontcolor=white:x=48:y=48:"
           "shadowcolor=black@0.6:shadowx=1:shadowy=2:enable='between(t,0.5,4)':"
           "alpha='min(1,min((t-0.5)*2,(4-t)*2))',"
           "drawtext=fontfile=/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf:"
           "text='PRZYJAZD NA OBÓZ':fontsize=14:fontcolor=white@0.9:x=50:y=88:"
           "shadowcolor=black@0.6:shadowx=1:shadowy=1:enable='between(t,0.5,4)':"
           "alpha='min(1,min((t-0.5)*2,(4-t)*2))',"
           "fade=t=in:st=0:d=0.35,fade=t=out:st=58.8:d=1.2,format=yuv420p")
    run(['ffmpeg','-hide_banner','-loglevel','warning','-y','-framerate','24','-i',str(OUT/'frames/%05d.png'),
         '-i',str(OUT/'arrival-soundtrack.wav'),'-vf',title,'-af','loudnorm=I=-18:LRA=9:TP=-1.5',
         '-c:v','libx264','-preset','medium','-crf','17','-c:a','aac','-b:a','192k','-ar','48000',
         '-t','60','-movflags','+faststart',str(mp4)])
    probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_format','-show_streams','-of','json',str(mp4)],text=True))
    video=next(s for s in probe['streams'] if s['codec_type']=='video')
    audio=next(s for s in probe['streams'] if s['codec_type']=='audio')
    assert (video['width'],video['height'])==(1280,720)
    assert video['r_frame_rate']=='24/1'
    assert abs(float(probe['format']['duration'])-60)<.1
    assert audio['channels']==2 and audio['sample_rate']=='48000'
    run(['ffmpeg','-hide_banner','-loglevel','warning','-y','-i',str(mp4),'-vf',
         'fps=1/5,scale=320:180,tile=4x3:padding=3:margin=6:color=0x111820',
         '-frames:v','1','-update','1',str(OUT/'contact-sheet.jpg')])
    report={'status':'encoded','unity':manifest,'file':mp4.name,'bytes':mp4.stat().st_size,
            'sha256':hashlib.sha256(mp4.read_bytes()).hexdigest(), 'stream_validation':probe,
            'visual_review':'Contact sheet and continuous video require human/assistant review; encoding is not appearance approval.'}
    (OUT/'film-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('ARRIVAL_FILM_PASS',mp4.name,mp4.stat().st_size,'bytes')


if __name__=='__main__': main()
