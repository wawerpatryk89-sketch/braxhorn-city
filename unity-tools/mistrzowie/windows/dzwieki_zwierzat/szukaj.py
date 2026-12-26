import sys,re,urllib.parse,subprocess,html
q=sys.argv[1]; f='license:"Creative Commons 0" duration:[%s TO %s]'%(sys.argv[2],sys.argv[3])
u='https://freesound.org/search/?'+urllib.parse.urlencode({'q':q,'f':f,'s':'Rating (highest first)'})
t=subprocess.run(['curl','-sSL','-m','40',u],capture_output=True,text=True).stdout
for m in re.finditer(r'data-sound-id="(\d+)"[^>]*?>',t,re.S):
    b=m.group(0); g=lambda k:(re.search(k+r'="([^"]*)"',b) or [None,''])[1]
    print(m.group(1),g('data-title')[:60],g('data-duration'),g('data-samplerate'),'pob',g('data-num-downloads') or '?',g('data-ogg') )
if 'data-sound-id' not in t: print(len(t),t[:300])
