import sys,re,subprocess,html
for i in sys.argv[1:]:
    t=subprocess.run(['curl','-sSL','-m','30','https://freesound.org/s/%s/'%i],capture_output=True,text=True).stdout
    m=re.search(r'<title>(.*?)</title>',t,re.S); d=re.search(r'id="soundDescriptionSection"[^>]*>(.*?)</div>',t,re.S) or re.search(r'<meta property="og:description" content="(.*?)"',t,re.S)
    lic=re.search(r'creativecommons.org/(publicdomain/zero|licenses/[a-z-]+)',t)
    c=lambda x:re.sub(r'\s+',' ',html.unescape(re.sub(r'<[^>]+>',' ',x))).strip()
    print(i,'|',c(m.group(1)) if m else '?','|',lic.group(1) if lic else '?','|',c(d.group(1))[:350] if d else '')
