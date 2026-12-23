using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// GALERIA GŁÓWNA V2, WNĘTRZE NOWOCZESNE (właściciel 23.12.2026 02:25–02:33: „drewno do likwidacji, za dużo tego”, „najnowocześniejszą galerię, jaka istnieje
// na świecie”, „szyld lepszy, zjawiskowy”, „kawałek sufitu w 3D jak na statku MSC World Europa, ocean, jakby ryby pływały … w tej kopule szklanej półokrągłej”,
// „szklaną podłogę taką 3D”, „w kinie też, tylko wtedy inny”). Zamiast drewna: satynowa biel, grafit, czerwień i światło.
//  · sufity: białe żebra o falującej krawędzi, między nimi dwie płynące linie światła,
//  · atrium: pod szklanym sklepieniem łukowy ekran LED (Braxhorn/SufitLED), balkony piętra jak biała fala, szklana podłoga z głębią oceanu,
//  · restauracje: białe słupy-kielichy, sklepy: zaokrąglone ramy ze światłem i większe litery, wejście: litery 3D na krawędzi daszku.
public static partial class BraxChampionsD2
{
    static Material vBiel,vGrafit,vCzern,vPodlBiel,vPodlGrafit,vLedAtrium,vLedKino,vLedPodloga,vLedGwiazdy,vLedOcean,vLedNiebo,vMarmur,vChrom;
    static Material _walnut,_oakSlat,_bench,_sign,_panel;
    static void V2BezDrewna()
    {
        _walnut=walnut;_oakSlat=oakSlat;_bench=benchWood;_sign=signBlue;_panel=wallPanel;
        vBiel=Inside(S("g1v2_white_satin_metal",new Color(.90f,.905f,.915f),.30f,.05f,new Color(.045f,.045f,.05f)),.95f);
        vGrafit=Inside(S("g1v2_graphite_satin",new Color(.088f,.090f,.098f),.34f,.35f),.9f);
        vCzern=Inside(S("g1v2_fixture_black_satin",new Color(.052f,.053f,.058f),.30f,.15f),.9f);
        var sr=BraxChampionsFoundation.MeanBeigeWall;                                 // gładka, drobna faktura bez fug i rys; fugi z cienkich linii (V2Fugi)
        vPodlBiel=Inside(BraxChampionsFoundation.Fotoskan("d2_g1v2_floor_white_microcement","beige_wall_001",3.0f,new Color(226f/255f,228f/255f,232f/255f),sr),.85f);
        vPodlGrafit=Inside(BraxChampionsFoundation.Fotoskan("d2_g1v2_floor_graphite_microcement","beige_wall_001",3.0f,new Color(84f/255f,86f/255f,93f/255f),sr),.85f);
        gMallBand=Inside(BraxChampionsFoundation.Fotoskan("d2_g1v2_band_black_granite","granite_tile",2.4f,new Color(40f/255f,41f/255f,46f/255f),BraxChampionsFoundation.MeanGraniteTile),.85f);
        vMarmur=Inside(S("g1v2_black_marble_polished",new Color(1f,1f,1f),.10f,0f),.9f);
        {var t=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mistrzowie/G1Sufit/g1_marmur_czarny.jpg");if(!t)Debug.LogWarning("G1V2_BRAK_MARMURU");else{vMarmur.SetTexture("_MainTex",t);vMarmur.SetTextureScale("_MainTex",Vector2.one/3.6f);EditorUtility.SetDirty(vMarmur);}}
        gMallFloor=vMarmur;gMallFloor2=vMarmur;gWood=vGrafit;gOak=vBiel;walnut=vCzern;oakSlat=vCzern;benchWood=vCzern;wallPanel=vGrafit;signBlue=gCinemaDark;
        gChairLeather=Inside(Tex("g1v2_chair_red_leather","leather_white",.6f,new Color(1.10f,.10f,.12f)),.85f);
        gWallPanels=Inside(Tex("g1v2_wall_fashion_graphite",BraxChampionsFoundation.InteriorPaintSlug,2.0f,BraxChampionsFoundation.PaintTint(new Color(.20f,.205f,.22f))),.9f);
        vLedGwiazdy=V2Ekran("g1v2_sufit_led_gwiazdy","g1_sufit_galaktyka.jpg",32f,0f,new Vector4(0f,0f,0f,0f),1.15f,0,0f);
        vLedOcean=V2Ekran("g1v2_sufit_led_ocean","g1_sufit_galaktyka.jpg",32f,1f,new Vector4(-15f,-40f,0f,0f),1.10f,G1Bogata?6:3,0f);
        vLedNiebo=V2Ekran("g1v2_sufit_led_niebo","g1_sufit_galaktyka.jpg",32f,2f,new Vector4(0f,50f,0f,0f),1.05f,0,0f);
        vChrom=Inside(S("g1v2_chrome_mirror",new Color(.86f,.87f,.89f),.05f,1f),.95f);
        vLedAtrium=V2Ekran("g1v2_sufit_led_atrium","g1_sufit_galaktyka.jpg",32f,3f,new Vector4(-7f,19f,0f,0f),1.15f,G1Bogata?7:4,0f);
        vLedKino=V2Ekran("g1v2_sufit_led_kino","g1_sufit_kosmos.jpg",32f,5f,new Vector4(0f,0f,-65.9f,40f),1.15f,0,0f);
        vLedPodloga=V2Ekran("g1v2_sufit_led_podloga","g1_sufit_galaktyka.jpg",48f,4f,new Vector4(0f,0f,0f,0f),1.20f,G1Bogata?6:3,.8f);
    }
    /// <summary>Pozostałe budynki i salon meblowy dalej używają prawdziwego drewna.</summary>
    static void V2OddajDrewno(){if(_walnut==null)return;walnut=_walnut;oakSlat=_oakSlat;benchWood=_bench;signBlue=_sign;wallPanel=_panel;}
    static Material V2Ekran(string id,string obraz,float kafel,float scena,Vector4 slonce,float moc,float zwierzat,float szklo)
    {
        const string K="Assets/Mistrzowie/G1Sufit/";var sh=Shader.Find("Braxhorn/SufitLED");
        if(!sh){Debug.LogWarning("G1V2_SUFIT_BRAK_SHADERA");return S(id,new Color(.02f,.06f,.16f),.2f,0f,new Color(.04f,.18f,.55f));}
        var mt=new Material(sh){name="Mistrzowie "+id};
        foreach(var (p,f) in new[]{("_Niebo",obraz),("_Gwiazdy","g1_sufit_gwiazdy.jpg"),("_Maski","g1_sufit_maski.jpg"),("_Ryby","g1_sufit_ryby.png")})
        {
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(K+f);if(!t)Debug.LogWarning("G1V2_SUFIT_BRAK_OBRAZU "+f);else mt.SetTexture(p,t);
        }
        mt.SetFloat("_Kafel",kafel);mt.SetFloat("_Scena",scena);mt.SetVector("_Slonce",slonce);mt.SetFloat("_Moc",moc);mt.SetFloat("_Zwierzat",zwierzat);mt.SetFloat("_Szklo",szklo);
        System.IO.Directory.CreateDirectory(Out+"/Materials");string path=Out+"/Materials/"+id+".mat";if(AssetDatabase.LoadAssetAtPath<Material>(path))AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mt,path);return mt;
    }

    // ---- sufity
    static void G1Sufit(char rodzaj,float x0,float x1,float z0,float z1,float y,List<(float x0,float x1,float z0,float z1)> holes)
    {
        if(!G1V2){SlatCeiling(x0,x1,z0,z1,y,holes);return;}
        if(rodzaj=='s'){V2SufitSklepu(x0,x1,z0,z1,y);return;}
        if(rodzaj=='f'||rodzaj=='h')y-=.40f;          // tuż nad tym sufitem jest już strop dachu
        V2SufitTace(rodzaj,x0,x1,z0,z1,y,holes??new List<(float,float,float,float)>());
    }
    // biały strop z wgłębieniami w stopniach i ciepłym światłem na krawędziach, w środku ekran z Drogą Mleczną (wzór: zdjęcia właściciela 02:32)
    static void V2SufitTace(char rodzaj,float x0,float x1,float z0,float z1,float yc,List<(float x0,float x1,float z0,float z1)> holes)
    {
        var tace=new List<(float x0,float x1,float z0,float z1)>();
        if(rodzaj=='f'||rodzaj=='d')      // pola między słupami co 10 m
        {
            float s=rodzaj=='f'?10f:10f,o=rodzaj=='f'?5f:0f;
            for(float cx=-80f+o;cx<=80f;cx+=s)for(float cz=-50f;cz<=50f;cz+=10f)
            {
                var r=(x0:Mathf.Max(x0+.9f,cx-3.9f),x1:Mathf.Min(x1-.9f,cx+3.9f),z0:Mathf.Max(z0+.9f,cz-3.9f),z1:Mathf.Min(z1-.9f,cz+3.9f));if(r.x1-r.x0<3f||r.z1-r.z0<3f)continue;
                bool zle=false;foreach(var h in holes)if(r.x0<h.x1+.4f&&r.x1>h.x0-.4f&&r.z0<h.z1+.4f&&r.z1>h.z0-.4f)zle=true;if(!zle)tace.Add(r);
            }
        }
        else
        {
            bool wx=x1-x0>=z1-z0;float a0=wx?x0:z0,a1=wx?x1:z1,b0=wx?z0:x0,b1=wx?z1:x1,mg=Mathf.Clamp((b1-b0)*.13f,.45f,1.6f);
            int n=Mathf.Max(1,Mathf.RoundToInt((a1-a0)/(rodzaj=='h'?60f:15.5f)));float L=(a1-a0)/n;
            for(int i=0;i<n;i++){float u0=a0+i*L+mg*.8f,u1=a0+(i+1)*L-mg*.8f;if(u1-u0>1.5f&&b1-b0>2f*mg+.8f)tace.Add(wx?(u0,u1,b0+mg,b1-mg):(b0+mg,b1-mg,u0,u1));}
        }
        var ot=new List<(float x0,float x1,float z0,float z1)>(holes);ot.AddRange(tace);FlipHoles(vBiel,x0,x1,z0,z1,yc,ot);
        int nr=0;foreach(var r in tace)V2Chmura(rodzaj,r.x0,r.x1,r.z0,r.z1,yc,nr++);
    }
    static Material V2Panorama(char rodzaj,float yc,int nr)=>rodzaj=='k'?vLedKino:rodzaj=='h'?vLedNiebo:rodzaj=='f'?vLedOcean:yc>8f?(nr%2==0?vLedNiebo:vLedGwiazdy):vLedGwiazdy;
    // brzeg otworu: wydłużona chmura z miękkimi falami (wzór: Galleria na statku World Europa, zdjęcia właściciela 02:47)
    static float V2Brzeg(float t,float L,float f){float s=Mathf.Abs(2f*t-1f);return Mathf.Pow(Mathf.Max(0f,1f-s*s*s),.42f)*Mathf.Min(1f,.90f+.075f*Mathf.Sin(t*L*1.05f+f)+.045f*Mathf.Sin(t*L*2.2f+f*2.3f));}
    static void V2Chmura(char rodzaj,float x0,float x1,float z0,float z1,float yc,int nr)
    {
        bool wx=x1-x0>=z1-z0;float a0=wx?x0:z0,a1=wx?x1:z1,b0=wx?z0:x0,b1=wx?z1:x1,L=a1-a0,mid=(b0+b1)*.5f,hw=(b1-b0)*.5f-.12f,ph=x0*.7f+z0*.4f;
        Vector3 P(float a,float b,float y)=>wx?new Vector3(a,y,b):new Vector3(b,y,a);var nb=P(0f,1f,0f);int n=Mathf.Max(10,Mathf.CeilToInt(L/(G1Bogata?.30f:.6f)));
        var pl=new V2Siatka();var kr=new V2Siatka();var sw=new V2Siatka();var cz=new V2Siatka();
        foreach(float g in new[]{-1f,1f})
        {
            float B0(float t)=>mid+g*hw*V2Brzeg(Mathf.Clamp01((t*L-.18f)/(L-.36f)),L*Mathf.Min(1f,4.6f/hw),ph+(g>0f?0f:2.1f));   // szeroki otwór (kino) ma dłuższe, spokojniejsze fale
            void Pas(V2Siatka s,Func<int,(Vector3 a,Vector3 b,Vector3 n)> f){for(int i=0;i<=n;i++){var q=f(i);s.Pas(q.a,q.b,q.n,i==0);}}
            float T_(int i){float q=(float)i/n;return .5f-.5f*Mathf.Cos(q*Mathf.PI);}float A(int i)=>a0+L*T_(i);
            Pas(pl,i=>(P(A(i),g<0f?b0:b1,yc),P(A(i),B0(T_(i)),yc),Vector3.down));Pas(kr,i=>(P(A(i),B0(T_(i)),yc),P(A(i),B0(T_(i)),yc+.09f),-nb*g));
            Pas(sw,i=>(P(A(i),B0(T_(i)),yc+.09f),P(A(i),B0(T_(i))+g*.05f,yc+.135f),-nb*g));Pas(cz,i=>(P(A(i),B0(T_(i))+g*.05f,yc+.135f),P(A(i),B0(T_(i))+g*.10f,yc+.36f),-nb*g));
        }
        pl.Do(vBiel);kr.Do(vBiel);sw.Do(rodzaj=='k'?gRedLit:ledWarm);cz.Do(gCinemaDark);float ys=yc+.36f;
        if(rodzaj=='d'){Q(gCinemaDark,new Vector3(x0,ys,z0),new Vector3(x1,ys,z0),new Vector3(x1,ys,z1),new Vector3(x0,ys,z1),Vector3.down);for(float x=x0+1.4f;x<x1-1f;x+=1.7f)for(float z=z0+1.4f;z<z1-1f;z+=1.7f)m.Cylinder(led,new Vector3(x,ys-.002f,z),.07f,.012f,12,Quaternion.Euler(180,0,0),true,false);}
        else m.Siatka(V2Panorama(rodzaj,yc,nr),new[]{new Vector3(x0,ys,z0),new Vector3(x1,ys,z0),new Vector3(x1,ys,z1),new Vector3(x0,ys,z1)},new[]{Vector3.down,Vector3.down,Vector3.down,Vector3.down},new[]{new Vector2(x0,z0),new Vector2(x1,z0),new Vector2(x1,z1),new Vector2(x0,z1)},new[]{0,1,2,0,2,3});
        for(float a=a0+.7f;a<a1-.4f;a+=1.9f)foreach(float b in new[]{b0-.30f,b1+.30f})m.Cylinder(ledWarm,P(a,b,yc-.002f),.055f,.008f,12,Quaternion.Euler(180,0,0),true,false);
    }
    static float V2Wave(float x,float z)=>Mathf.Pow(Mathf.Clamp01(.5f+.5f*Mathf.Sin(x*.23f+1.5f*Mathf.Sin(z*.21f+.6f))*Mathf.Cos(z*.16f-x*.06f+.4f)),1.2f);
    class V2Siatka
    {
        public List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();public List<Vector2> uv=new List<Vector2>();public List<int> t=new List<int>();
        public void Pas(Vector3 a,Vector3 b,Vector3 na,bool nowy)     // kolejna para punktów pasa
        {
            int k=v.Count;v.Add(a);v.Add(b);n.Add(na);n.Add(na);uv.Add(new Vector2(a.x+a.z,a.y));uv.Add(new Vector2(b.x+b.z,b.y));if(nowy)return;
            if(Vector3.Dot(Vector3.Cross(v[k-1]-v[k-2],v[k+1]-v[k-2]),na)>0f)t.AddRange(new[]{k-2,k-1,k+1,k-2,k+1,k});else t.AddRange(new[]{k-2,k+1,k-1,k-2,k,k+1});
        }
        public void Do(Material mat){if(t.Count>0)m.Siatka(mat,v,n,uv,t);}
    }
    static void V2FalaSufit(float x0,float x1,float z0,float z1,float yc,float amp,float skala,List<(float x0,float x1,float z0,float z1)> holes)
    {
        holes=holes??new List<(float,float,float,float)>();FlipHoles(gCinemaDark,x0,x1,z0,z1,yc,holes);
        bool wx=x1-x0>=z1-z0;float a0=wx?x0:z0,a1=wx?x1:z1,b0=wx?z0:x0,b1=wx?z1:x1,W=b1-b0;
        Vector3 P(float a,float b,float y)=>wx?new Vector3(a,y,b):new Vector3(b,y,a);
        float Dol(float a,float b){var p=P(a,b,0f);float br=V2S(Mathf.Min(b-b0,b1-b)/Mathf.Min(1.5f,W*.35f));return yc-.09f-amp*br*V2Wave(p.x/skala,p.z/skala);}
        bool Dziura(float a,float b){var p=P(a,b,0f);foreach(var h in holes)if(p.x>h.x0-.03f&&p.x<h.x1+.03f&&p.z>h.z0-.03f&&p.z<h.z1+.03f)return true;return false;}
        float roz=(G1Bogata?.40f:.80f)*(skala>1f?1.35f:1f),gr=.045f,krok=(G1Bogata?.75f:1.5f)*(skala>1f?1.25f:1f);var s=new V2Siatka();var na=P(1f,0f,0f);
        for(float a=a0+roz*.5f;a<a1-.05f;a+=roz)
        {
            // odcinki poza otworami
            var od=new List<(float,float)>();float p0=b0+.01f;var hz=new List<(float,float)>();
            foreach(var h in holes){float ha0=wx?h.x0:h.z0,ha1=wx?h.x1:h.z1;if(a>ha0-.05f&&a<ha1+.05f)hz.Add(wx?(h.z0,h.z1):(h.x0,h.x1));}
            hz.Sort((p,q)=>p.Item1.CompareTo(q.Item1));foreach(var (h0,h1) in hz){if(h0>p0+.1f)od.Add((p0,h0-.02f));p0=Mathf.Max(p0,h1+.02f);}if(b1-.01f>p0+.1f)od.Add((p0,b1-.01f));
            foreach(var (u,w) in od)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt((w-u)/krok));
                foreach(float g in new[]{-1f,1f})for(int i=0;i<=n;i++){float b=Mathf.Lerp(u,w,(float)i/n);s.Pas(P(a+g*gr*.5f,b,yc-.004f),P(a+g*gr*.5f,b,Dol(a,b)),na*g,i==0);}
                for(int i=0;i<=n;i++){float b=Mathf.Lerp(u,w,(float)i/n);s.Pas(P(a-gr*.5f,b,Dol(a,b)),P(a+gr*.5f,b,Dol(a,b)),Vector3.down,i==0);}
            }
        }
        s.Do(vBiel);
        // rzeki światła: pasy idące pod żebrami, nieregularnie wygięte
        var l=new V2Siatka();var cz=new V2Siatka();float dk=G1Bogata?.5f:1f;
        foreach(float f in W>6f?new[]{.31f,.69f}:new[]{.5f})
        {
            bool nowy=true;float sz=skala>1f?.075f:.05f;
            for(float a=a0+.15f;a<a1-.1f;a+=dk)
            {
                float b=b0+W*(f+(W>6f?.12f:.16f)*Mathf.Sin(a*.21f/skala+f*7f+b0*.3f)+.035f*Mathf.Sin(a*.47f+f*3f));
                if(Dziura(a,b)){nowy=true;continue;}
                float y=Dol(a,b)-.03f;l.Pas(P(a,b-sz,y),P(a,b+sz,y),Vector3.down,nowy);cz.Pas(P(a,b-sz-.035f,y+.012f),P(a,b+sz+.035f,y+.012f),Vector3.down,nowy);nowy=false;
            }
        }
        cz.Do(gCinemaDark);l.Do(led);
    }
    // sklep: czarny strop, pod nim biała obła płyta ze świecącą krawędzią i czarnym oczkiem w środku
    static void V2SufitSklepu(float x0,float x1,float z0,float z1,float yc)
    {
        Q(gCinemaDark,new Vector3(x0,yc,z0),new Vector3(x1,yc,z0),new Vector3(x1,yc,z1),new Vector3(x0,yc,z1),Vector3.down);
        bool wx=x1-x0>=z1-z0;float L=Mathf.Max(x1-x0,z1-z0)-1.4f,W=Mathf.Min(x1-x0,z1-z0)-1.4f;if(W<1.2f)return;
        // przy długich lokalach dwie płyty zamiast jednej kiszki
        int ile=L>W*2.3f?2:1;float Lp=(L-(ile-1)*.8f)/ile;int sg=G1Bogata?18:10;
        for(int i=0;i<ile;i++)
        {
            float prz=(i-(ile-1)*.5f)*(Lp+.8f);var c=new Vector3((x0+x1)*.5f+(wx?prz:0f),yc-.20f,(z0+z1)*.5f+(wx?0f:prz));
            var o=V2Prost(Lp,W,Mathf.Min(W*.5f,2.4f),sg);
            V2Profil(vBiel,o,c,wx,-.02f,0f,0f,.02f,0f,.11f,-.03f,.13f);V2Plyta(vBiel,o,c,wx,-.02f,0f,false);V2Profil(led,o,c,wx,-.10f,.135f,-.02f,.135f);
            V2Profil(led,o,c,wx,-.36f,-.005f,-.30f,-.005f);
            var o2=V2Prost(Lp-Mathf.Min(3.4f,Lp*.42f),W-Mathf.Min(3.4f,W*.46f),Mathf.Min((W-Mathf.Min(3.4f,W*.46f))*.5f,1.5f),sg);
            V2Plyta(vOwal,o2,c,wx,0f,-.006f,false);V2Profil(led,o2,c,wx,.0f,-.010f,.05f,-.010f);
            float a2=(Lp-Mathf.Min(3.4f,Lp*.42f))*.5f-.7f,b2=(W-Mathf.Min(3.4f,W*.46f))*.5f-.7f;
            int na=Mathf.Max(1,Mathf.RoundToInt(a2*2f/2.0f)+1),nb=Mathf.Max(1,Mathf.RoundToInt(b2*2f/2.0f)+1);
            for(int p=0;p<na;p++)for(int q=0;q<nb;q++){var w=V2Pkt(c,wx,new Vector2(na>1?Mathf.Lerp(-a2,a2,(float)p/(na-1)):0f,nb>1?Mathf.Lerp(-b2,b2,(float)q/(nb-1)):0f),-.012f);m.Cylinder(ledWarm,w,.07f,.006f,14,Quaternion.Euler(180,0,0),true,false);}
        }
    }
    // prostokąt z zaokrąglonymi rogami (promień r), taki sam zapis jak V2Tor
    static List<(Vector2 p,Vector2 n)> V2Prost(float L,float W,float r,int seg)
    {
        var o=new List<(Vector2,Vector2)>();r=Mathf.Clamp(r,.05f,Mathf.Min(L,W)*.5f);float hx=L*.5f-r,hy=W*.5f-r;int n=Mathf.Max(3,seg/2);
        for(int k=0;k<4;k++){var c=new Vector2(k==0||k==3?hx:-hx,k<2?hy:-hy);for(int i=0;i<=n;i++){float a=(k*90f+90f*i/n)*Mathf.Deg2Rad;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));o.Add((c+d*r,d));}}
        return o;
    }

    // ---- balkony: biała falująca krawędź stropu od strony pustki, w szerszych miejscach zieleń
    static void V2Balkon(Vector3 a,Vector3 b,Vector3 n,float yb,float yt,Func<float,float> wys,int ziarno)
    {
        float L=(b-a).magnitude;int k=Mathf.Max(2,Mathf.CeilToInt(L/(G1Bogata?.45f:.9f)));var d=(b-a)/L;
        Vector2[] Pr(float o)=>new[]{new Vector2(.052f,yb),new Vector2(.10f+.34f*o,yb+.03f),new Vector2(.12f+.74f*o,yt-.66f),new Vector2(.13f+.80f*o,yt-.58f),new Vector2(.15f+.93f*o,yt-.42f),new Vector2(.16f+o,yt-.26f),new Vector2(.15f+.985f*o,yt-.12f),new Vector2(.12f+.93f*o,yt-.035f),new Vector2(.08f+.84f*o,yt-.012f),new Vector2(-.01f,yt-.012f)};
        for(int j=0;j<9;j++)
        {
            var s=new V2Siatka();
            for(int i=0;i<=k;i++)
            {
                float u=L*i/k,o=wys(u),o2=wys(Mathf.Min(L,u+.1f)),o1=wys(Mathf.Max(0f,u-.1f));var p=Pr(o);var e=p[j+1]-p[j];var nr=new Vector2(e.y,-e.x).normalized;if(nr.sqrMagnitude<.5f)nr=Vector2.up;
                float na=(o2-o1)/.2f;var q=(n*nr.x+Vector3.up*nr.y-d*nr.x*na*.8f).normalized;
                s.Pas(a+d*u+n*p[j].x+Vector3.up*p[j].y,a+d*u+n*p[j+1].x+Vector3.up*p[j+1].y,q,i==0);
            }
            s.Do(j==2?led:vBiel);
        }
        // płynące linie światła na licu i jasna krawędź od spodu
        float Of(float o,float y){var p=Pr(o);for(int q=0;q<8;q++)if(y>=p[q].y&&y<=p[q+1].y)return Mathf.Lerp(p[q].x,p[q+1].x,(y-p[q].y)/Mathf.Max(.001f,p[q+1].y-p[q].y));return p[5].x;}
        for(int l=0;l<4;l++)
        {
            var s=new V2Siatka();for(int i=0;i<=k*2;i++){float u=L*i/(k*2),o=wys(u),y=yt-.17f-.155f*l+.05f*Mathf.Sin(u*1.15f+l*.75f)+.03f*Mathf.Sin(u*.43f+l),g=l==3?.022f:.013f;s.Pas(a+d*u+n*(Of(o,y-g)+.006f)+Vector3.up*(y-g),a+d*u+n*(Of(o,y+g)+.006f)+Vector3.up*(y+g),n,i==0);}
            s.Do(l%2==0?ledWarm:led);
        }
        // zieleń tylko tam, gdzie fala wychodzi najdalej
        var r=new System.Random(ziarno);
        for(float u=.3f;u<L-.3f;u+=G1Bogata?.34f:.75f)
        {
            float o=wys(u);if(o<.62f)continue;var c=a+d*u+n*(.08f+.50f*o)+Vector3.up*(yt-.012f);
            m.RoundedBox(vZiemia,c+Vector3.up*.004f,new Vector3(Mathf.Abs(d.x)>.5f?.36f:.40f*o,.012f,Mathf.Abs(d.x)>.5f?.40f*o:.36f),.004f,Quaternion.identity,1);
            V2Roslina(c,0,(float)(.42+.30*r.NextDouble()),ziarno*7+(int)(u*10));
            if(r.Next(5)<3)V2Roslina(a+d*u+n*(.10f+.90f*o)+Vector3.up*(yt-.02f),2,.55f,ziarno*11+(int)(u*10));
        }
    }
    static void V2Balkony()
    {
        float yb=G1Ceil0-.03f,yt=G1F1;
        float Fala(float u,float f)=>.10f+.86f*Mathf.Pow(.5f+.5f*Mathf.Sin(u*.36f+f),1.3f);
        foreach(float sx in new[]{-1f,1f})
        {
            float z0=G1SouthMallZ1+.05f,z1=G1NorthMallZ0-.05f;
            V2Balkon(new Vector3(sx*G1VoidX,0,z0),new Vector3(sx*G1VoidX,0,z1),new Vector3(-sx,0,0),yb,yt,u=>{float z=z0+u;return Fala(u,sx*1.3f)*V2S((Mathf.Abs(z-G1LiftZ)-1.5f)/2.4f)*V2S((z-z0)/2f)*V2S((z1-z)/2f);},sx>0?71:72);
        }
        // nad holem głównym (przerwy na schody) i nad restauracjami
        V2Balkon(new Vector3(-19.9f,0,G1NorthMallZ1),new Vector3(19.9f,0,G1NorthMallZ1),Vector3.forward,yb,yt,u=>{float x=u-19.9f;return Fala(u,.8f)*V2S((Mathf.Abs(Mathf.Abs(x)-G1StairX)-1.5f)/2.2f)*V2S((19.9f-Mathf.Abs(x))/1.6f);},73);
        V2Balkon(new Vector3(-G1FoodX+.1f,0,G1SouthMallZ0),new Vector3(G1FoodX-.1f,0,G1SouthMallZ0),Vector3.back,yb,yt,u=>Fala(u,2.1f)*V2S(u/2f)*V2S((2f*G1FoodX-.2f-u)/2f),74);
    }

    // ---- łukowy ekran pod szklanym sklepieniem atrium
    static void V2Kopula()
    {
        const float a0=11f,a1=169f;float z0=-12.6f,z1=27.6f,R=9.35f,H=7.35f,y=G1Roof;int n=G1Bogata?56:32,k=G1Bogata?8:4;
        Vector3 E(float st,float d){float a=st*Mathf.Deg2Rad;return new Vector3(-(R+d)*Mathf.Cos(a),y+(H+d)*Mathf.Sin(a),0f);}
        Vector3 N(float st){float a=st*Mathf.Deg2Rad;return -new Vector3(-Mathf.Cos(a)/R,Mathf.Sin(a)/H,0f).normalized;}
        var v=new List<Vector3>();var nn=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();var u=new float[n+1];
        for(int i=1;i<=n;i++)u[i]=u[i-1]+(E(Mathf.Lerp(a0,a1,(float)i/n),0f)-E(Mathf.Lerp(a0,a1,(i-1f)/n),0f)).magnitude;
        for(int j=0;j<=k;j++)for(int i=0;i<=n;i++){float st=Mathf.Lerp(a0,a1,(float)i/n),z=Mathf.Lerp(z0,z1,(float)j/k);v.Add(E(st,0f)+Vector3.forward*z);nn.Add(N(st));uv.Add(new Vector2(u[i]-u[n]*.5f,z));}
        for(int j=0;j<k;j++)for(int i=0;i<n;i++){int p=j*(n+1)+i;if(Vector3.Dot(Vector3.Cross(v[p+1]-v[p],v[p+n+2]-v[p]),nn[p])>0f)t.AddRange(new[]{p,p+1,p+n+2,p,p+n+2,p+n+1});else t.AddRange(new[]{p,p+n+2,p+1,p,p+n+1,p+n+2});}
        m.Siatka(vLedAtrium,v,nn,uv,t);
        // plecy ekranu widoczne przez szkło z zewnątrz i białe obręcze na obu końcach
        void Luk(Material mat,float d0,float zz0,float d1,float zz1,Func<float,Vector3> no){var s=new V2Siatka();for(int i=0;i<=n;i++){float st=Mathf.Lerp(a0,a1,(float)i/n);s.Pas(E(st,d0)+Vector3.forward*zz0,E(st,d1)+Vector3.forward*zz1,no(st),i==0);}s.Do(mat);}
        Luk(gCinemaDark,.10f,z0,.10f,z1,st=>-N(st));
        foreach(var (z,g) in new[]{(z0,-1f),(z1,1f)})
        {
            Luk(vBiel,-.34f,z+g*.55f,-.34f,z-g*.06f,N);Luk(vBiel,-.34f,z+g*.55f,.10f,z+g*.55f,st=>Vector3.forward*g);Luk(vBiel,.10f,z+g*.55f,.10f,z,st=>-N(st));
            Luk(vBiel,-.34f,z-g*.06f,-.02f,z-g*.06f,st=>Vector3.back*g);Luk(led,-.20f,z+g*.556f,-.13f,z+g*.556f,st=>Vector3.forward*g);Luk(led,-.347f,z+g*.20f,-.347f,z+g*.28f,N);
        }
        {
            float dl=z1-z0;int kz=G1Bogata?110:56,ns=G1Bogata?30:10;
            foreach(float g in new[]{-1f,1f})
            {
                // otwór zamyka się 1,9 m przed końcem łuku (właściciel 03:25: „prześwit u góry”)
                float Br(float t)=>90f+g*68f*V2Brzeg(Mathf.Clamp01((t*dl-1.9f)/(dl-3.8f)),dl*.36f,g>0f?.6f:3.1f);float Z(int i)=>i==0?z0:i==kz?z1:z0+1.9f+(dl-3.8f)*(.5f-.5f*Mathf.Cos(Mathf.PI*(i-1f)/(kz-2f)));float Tt(int i)=>(Z(i)-z0)/dl;var pl=new V2Siatka();
                for(int q=0;q<ns;q++)for(int i=0;i<=kz;i++){float e=g<0f?a0:a1,b=Br(Tt(i)),s0=Mathf.Lerp(e,b,(float)q/ns),s1=Mathf.Lerp(e,b,(q+1f)/ns);pl.Pas(E(s0,-.42f)+Vector3.forward*Z(i),E(s1,-.42f)+Vector3.forward*Z(i),N(s0),i==0);pl.n[pl.n.Count-1]=N(s1);}
                pl.Do(vBiel);var kr=new V2Siatka();var sw=new V2Siatka();var cz=new V2Siatka();
                for(int i=0;i<=kz;i++){float b=Br(Tt(i)),st=b*Mathf.Deg2Rad;var no=new Vector3(-Mathf.Sin(st),-Mathf.Cos(st)*.8f,0f)*-g;var f=Vector3.forward*Z(i);kr.Pas(E(b,-.42f)+f,E(b,-.30f)+f,no,i==0);sw.Pas(E(b,-.30f)+f,E(b+g*.4f,-.25f)+f,no,i==0);cz.Pas(E(b+g*.4f,-.25f)+f,E(b+g*1.2f,-.01f)+f,no,i==0);}
                kr.Do(vBiel);sw.Do(ledWarm);cz.Do(gCinemaDark);
            }
        }
        // dolne krawędzie: biały falisty gzyms ze światłem skierowanym na ekran
        foreach(float sx in new[]{-1f,1f})
        {
            var e=E(sx<0?a0:a1,0f);var s=new V2Siatka();var s2=new V2Siatka();var s3=new V2Siatka();var s4=new V2Siatka();float x=Mathf.Abs(e.x);int kk=G1Bogata?80:40;
            for(int i=0;i<=kk;i++)
            {
                float z=Mathf.Lerp(z0-.55f,z1+.55f,(float)i/kk),w=.30f+.30f*Mathf.Sin(z*.36f+sx);Vector3 P(float o,float yy)=>new Vector3(sx*(x-o),yy,z);var nd=new Vector3(-sx,0,0);
                s.Pas(P(.45f+w,e.y-.05f),P(.30f+w*.6f,G1Roof-.55f),(nd+Vector3.down*.25f).normalized,i==0);s2.Pas(P(.30f+w*.6f,G1Roof-.55f),P(-.84f,G1Ceil1-.05f),(nd*.45f+Vector3.down).normalized,i==0);
                s3.Pas(P(.45f+w,e.y-.05f),P(.33f+w,e.y+.02f),Vector3.up,i==0);s4.Pas(P(.33f+w,e.y+.02f),P(.0f,e.y-.10f),Vector3.up,i==0);
            }
            s.Do(vBiel);s2.Do(vBiel);s3.Do(vBiel);s4.Do(led);
        }
    }
    // ---- szklana podłoga na środku atrium: okrągły ekran w posadzce ze stalową obręczą i ramą między taflami
    static void V2SzklanaPodloga()
    {
        var c=new Vector3(0f,G1F0+.012f,8f);const float R=4.4f;int n=G1Bogata?64:36;var v=new List<Vector3>{c};var nn=new List<Vector3>{Vector3.up};var uv=new List<Vector2>{Vector2.zero};var t=new List<int>();
        for(int i=0;i<=n;i++){float a=i*2f*Mathf.PI/n;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*R;v.Add(c+d);nn.Add(Vector3.up);uv.Add(new Vector2(-d.x,d.z));}
        for(int i=1;i<=n;i++)t.AddRange(new[]{0,i+1,i});m.Siatka(vLedPodloga,v,nn,uv,t);
        var o=V2Tor(2f*R,2f*R,G1Bogata?40:22);var p=new Vector3(0f,G1F0,8f);
        V2Profil(stainless,o,p,true,.10f,.0f,.10f,.020f,-.05f,.020f,-.05f,.012f);V2Profil(Inlay(led),o,p,true,.20f,.012f,.12f,.012f);V2Profil(Inlay(gMallBand),o,p,true,.95f,.012f,.20f,.012f);V2Profil(Inlay(gRedLit),o,p,true,1.12f,.012f,1.06f,.012f);
        foreach(float q in new[]{-2.2f,0f,2.2f}){float h=Mathf.Sqrt(R*R-q*q)-.06f;B(frame,q-.012f,q+.012f,G1F0+.012f,G1F0+.017f,8f-h,8f+h);B(frame,-h,h,G1F0+.012f,G1F0+.018f,8f+q-.012f,8f+q+.012f);}
    }

    // donica: czarna obła misa z zielenią (zamiast glinianych doniczek)
    static void V2Donica(Vector3 c,int ziarno,float sk=1f)
    {
        m.Lathe(vOwal,c,new[]{new Vector2(.22f*sk,0f),new Vector2(.34f*sk,.12f*sk),new Vector2(.38f*sk,.42f*sk),new Vector2(.35f*sk,.50f*sk),new Vector2(.32f*sk,.46f*sk)},G1Bogata?28:16,Quaternion.identity,true,false);m.Cylinder(vZiemia,c+Vector3.up*.44f*sk,.33f*sk,.01f,18,Quaternion.identity,true);
        m.Cylinder(led,c+Vector3.up*.004f,.235f*sk,.02f,24,Quaternion.identity,false);V2Roslina(c+Vector3.up*.44f*sk,1,1.15f*sk,ziarno);for(int i=0;i<3;i++)V2Roslina(c+new Vector3(Mathf.Cos(i*2.1f)*.15f,.44f,Mathf.Sin(i*2.1f)*.15f)*sk,0,.6f*sk,ziarno*5+i);
    }
    // cienkie ciemne fugi wielkich płyt w pasażach, atrium, holu i strefie restauracyjnej
    static void V2Fugi()
    {
        var f=Inlay(gStone);const float g=.006f;
        void Pole(float x0,float x1,float z0,float z1,float y){for(float x=Mathf.Ceil(x0/2.4f)*2.4f;x<x1-.1f;x+=2.4f)if(x>x0+.1f)Flat(f,x-g,x+g,z0,z1,y+.012f);for(float z=Mathf.Ceil(z0/2.4f)*2.4f;z<z1-.1f;z+=2.4f)if(z>z0+.1f)Flat(f,x0,x1,z-g,z+g,y+.012f);}
        foreach(int l in new[]{0,1}){float y=LevelY(l);Pole(G1CinemaX1,G1EastX0,G1NorthMallZ0+.6f,G1NorthMallZ1-.6f,y);Pole(G1CinemaX1,G1EastX0,G1SouthMallZ0+(l==0?0f:.3f),G1SouthMallZ1-.6f,y);
            if(l==0){Pole(-G1MallX+.6f,-4.6f,G1SouthMallZ1,G1NorthMallZ0,y);Pole(4.6f,G1MallX-.6f,G1SouthMallZ1,G1NorthMallZ0,y);Pole(-20f,20f,G1NorthMallZ1,G1HD+2f,y);Pole(-G1FoodX,G1FoodX,-G1HD+.3f,G1SouthMallZ0,y);}
            else foreach(float s in new[]{-1f,1f})Pole(Mathf.Min(s*G1VoidX,s*(G1MallX-.6f)),Mathf.Max(s*G1VoidX,s*(G1MallX-.6f)),G1SouthMallZ1,G1NorthMallZ0,y);}
    }

    static void V2KrataPole(Material bl,float x0,float x1,float z0,float z1,float y)
    {
        const float g=.055f,s=3.2f;float yy=y+.012f;
        foreach(float k in new[]{-1f,1f})      // proste x*k+z=c przycięte do pola
        {
            float c0=Mathf.Min(k*x0,k*x1)+z0,c1=Mathf.Max(k*x0,k*x1)+z1;
            for(float c=Mathf.Ceil(c0/s)*s;c<c1;c+=s)
            {
                float xa=Mathf.Max(x0,k>0f?c-z1:z0-c),xb=Mathf.Min(x1,k>0f?c-z0:z1-c);if(xb-xa<.15f)continue;var A=new Vector3(xa,yy,c-k*xa);var B_=new Vector3(xb,yy,c-k*xb);var w=new Vector3(k,0f,1f).normalized*g;Q(bl,A-w,B_-w,B_+w,A+w,Vector3.up);
            }
        }
        foreach(var (a,b,c,d) in new[]{(x0,x1,z0,z0+.16f),(x0,x1,z1-.16f,z1),(x0,x0+.16f,z0,z1),(x1-.16f,x1,z0,z1)})Flat(bl,a,b,c,d,yy+.002f);
    }
    static void V2Krata()
    {
        var bl=Inlay(vBiel);
        void Pole(float x0,float x1,float z0,float z1,float y)=>V2KrataPole(bl,x0,x1,z0,z1,y);
        foreach(int l in new[]{0,1})
        {
            float y=LevelY(l);foreach(float s2 in new[]{-1f,1f}){float a=Mathf.Min(s2*(l==0?13f:21f),s2*46f),b=Mathf.Max(s2*(l==0?13f:21f),s2*46f);Pole(a,b,G1NorthMallZ0+1.6f,G1NorthMallZ1-1.6f,y);Pole(l==0?a:Mathf.Min(s2*27f,s2*46f),l==0?b:Mathf.Max(s2*27f,s2*46f),G1SouthMallZ0+1.6f,G1SouthMallZ1-1.6f,y);}
            if(l==0){Pole(KX0+1.2f,-72.2f,KLobbyZ+6.2f,G1HD-1.4f,y);Pole(-65.0f,G1CinemaX1-1.4f,KLobbyZ+6.2f,G1HD-1.4f,y);}
            if(l==0){Pole(-6.6f,6.6f,-.6f,15.4f,y);Pole(-18.4f,18.4f,41.2f,55.6f,y);Pole(-12f,12f,G1NorthMallZ0+1.6f,G1NorthMallZ1-1.6f,y);Pole(-12f,12f,G1SouthMallZ0+1.6f,G1SouthMallZ1-1.6f,y);Pole(-20.5f,20.5f,-53.2f,-26.6f,y);}
        }
    }
    // lustrzana rzeźba na środku atrium: ostre fasetowane kryształy, które odbijają ekran na suficie
    static void V2Krysztal()
    {
        var r=new System.Random(77);float R()=>(float)r.NextDouble();var c=new Vector3(0f,G1F0,7.4f);
        m.Cylinder(gCinemaDark,c,1.75f,.22f,48,Quaternion.identity,true);m.Cylinder(ledWarm,c+Vector3.up*.05f,1.765f,.03f,48,Quaternion.identity,false);
        void Odlam(Vector3 b,Vector3 os,float dl,float gr)
        {
            var o=os.normalized;var u=Vector3.Cross(o,Vector3.right+Vector3.forward*.3f).normalized;var w=Vector3.Cross(o,u);int n=5;var pk=new List<Vector3[]>();float f0=R()*6f;
            foreach(var (h,s) in new[]{(0f,.55f),(.42f,1f),(.74f,.72f)}){var p=new Vector3[n];for(int i=0;i<n;i++){float a=f0+i*2f*Mathf.PI/n+(R()-.5f)*.5f,q=gr*s*(.75f+.5f*R());p[i]=b+o*dl*(h+(R()-.5f)*.10f)+u*Mathf.Cos(a)*q+w*Mathf.Sin(a)*q;}pk.Add(p);}
            var t=b+o*dl;void Tr(Vector3 A,Vector3 B_,Vector3 C){var sr=b+o*Vector3.Dot((A+B_+C)/3f-b,o);T(vChrom,A,B_,C,((A+B_+C)/3f-sr).normalized);}
            for(int k=0;k<2;k++)for(int i=0;i<n;i++){int j=(i+1)%n;Tr(pk[k][i],pk[k][j],pk[k+1][j]);Tr(pk[k][i],pk[k+1][j],pk[k+1][i]);}for(int i=0;i<n;i++)Tr(pk[2][i],pk[2][(i+1)%n],t);
        }
        Odlam(c+Vector3.up*.2f,new Vector3(.10f,1f,.05f),6.4f,.95f);
        for(int i=0;i<7;i++){float a=i*2f*Mathf.PI/7f+R()*.5f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Odlam(c+Vector3.up*.2f+d*.55f,d*(.35f+.30f*R())+Vector3.up,2.4f+2.9f*R(),.42f+.25f*R());}
        Col(c.x-1.6f,c.x+1.6f,G1F0,G1F0+5f,c.z-1.6f,c.z+1.6f,"rzeźba");
    }
    static void V2SlupChrom(float x,float z,float y0,float y1)
    {
        var c=new Vector3(x,y0,z);float h=y1-y0;m.Cylinder(vChrom,c,.36f,h,G1Bogata?48:28,Quaternion.identity,false);m.Cylinder(gCinemaDark,c,.44f,.14f,36,Quaternion.identity,true);m.Cylinder(ledWarm,c+Vector3.up*.14f,.40f,.025f,36,Quaternion.identity,true);
        m.Lathe(vBiel,c+Vector3.up*(h-.9f),new[]{new Vector2(.365f,0f),new Vector2(.42f,.30f),new Vector2(.62f,.62f),new Vector2(1.05f,.90f)},G1Bogata?40:24,Quaternion.identity,false,false);m.Cylinder(ledWarm,c+Vector3.up*(h-.93f),.385f,.03f,36,Quaternion.identity,true,true);
    }

    // ---- słup-kielich: gładka biel, przy suficie rozchyla się jak kwiat, na brzegu światło
    static void V2Kielich(float x,float z,float y0,float y1)
    {
        int n=G1Bogata?18:9,sg=G1Bogata?40:20;float h=y1-y0;var pr=new List<Vector2>();
        float R(float t)=>.33f+.17f*Mathf.Exp(-t*22f)+2.05f*Mathf.Pow(t,4.2f);
        for(int i=0;i<=n;i++){float t=Mathf.Pow((float)i/n,.72f);pr.Add(new Vector2(R(t),h*t));}
        var c=new Vector3(x,y0,z);m.Lathe(vBiel,c,pr.ToArray(),sg,Quaternion.identity,false,false);
        m.Lathe(vBiel,c+Vector3.up*h,new[]{new Vector2(R(1f),0f),new Vector2(R(1f)-.03f,.05f),new Vector2(0f,.05f)},sg,Quaternion.identity,false,false);
        foreach(float t in new[]{.955f,.12f})m.Lathe(led,c+Vector3.up*h*t,new[]{new Vector2(R(t)+.004f,-.02f),new Vector2(R(t+.004f)+.012f,.02f)},sg,Quaternion.identity,false,false);
        m.Lathe(gRedLit,c+Vector3.up*h*.985f,new[]{new Vector2(R(.985f)+.004f,-.012f),new Vector2(R(.988f)+.012f,.012f)},sg,Quaternion.identity,false,false);
        m.Lathe(gCinemaDark,c,new[]{new Vector2(.56f,0f),new Vector2(.56f,.02f),new Vector2(.50f,.05f),new Vector2(.47f,.05f)},sg,Quaternion.identity,false,false);
    }

    // ---- rama sklepu: słupki i nadproże z zaokrąglonymi wewnętrznymi rogami, światło po obrysie, duży napis
    static bool V2Jasny(string t)=>t=="cosmetics"||t=="optician"||t=="salon"||t=="shoes"||t=="flowers";
    static void V2RamaSklepu(G1Unit u,Func<float,float,float,Vector3> F,Action<Material,float,float,float,float,float,float> fb,float f0,float f1,float y,float ym,float yaw,bool narozny)
    {
        bool jas=V2Jasny(u.trade);var (sl,li)=V2Portal(u.trade);if(jas){sl=vBiel;li=vBiel;}
        const float o0=-.17f,o1=.035f,sw=.30f,r=.55f;float yh=y+3.66f,a=f0+.012f,b=f1-.012f;
        fb(li,a,b,yh,ym-.004f,o0,o1);foreach(float s in new[]{-1f,1f}){float p=s<0?a:b-sw;fb(sl,p,p+sw,y+.004f,yh,o0,o1);fb(gStone,p-.004f,p+sw+.004f,y+.002f,y+.09f,o0-.006f,o1);}
        // zaokrąglenia i linia światła po całym wewnętrznym obrysie
        int n=G1Bogata?9:5;var s0=new V2Siatka();var sb=new V2Siatka();var ls=new V2Siatka();var naz=(F(0,0,-1f)-F(0,0,0f)).normalized;
        foreach(float g in new[]{-1f,1f})
        {
            float tk=g<0?a+sw:b-sw;var roz=F(tk,yh,o0);var c=new Vector2(tk-g*r,yh-r);
            Vector3 A(int i,float R,float o){float k=Mathf.PI*.5f*i/n;return F(c.x+g*R*Mathf.Cos(k),c.y+R*Mathf.Sin(k),o);}
            for(int i=0;i<n;i++){T(sl,roz,A(i,r,o0),A(i+1,r,o0),naz);}
            for(int i=0;i<=n;i++){float k=Mathf.PI*.5f*i/n;var wn=(F(c.x,c.y,0f)-F(c.x+g*Mathf.Cos(k),c.y+Mathf.Sin(k),0f)).normalized;sb.Pas(A(i,r,o0),A(i,r,.04f),wn,i==0);}
            ls.Pas(F(tk,y+.12f,o0-.004f),F(tk-g*.045f,y+.12f,o0-.004f),naz,true);for(int i=0;i<=n;i++)ls.Pas(A(i,r,o0-.004f),A(i,r-.045f,o0-.004f),naz,false);ls.Pas(F(fcSr(a,b),yh,o0-.004f),F(fcSr(a,b),yh-.045f,o0-.004f),naz,false);
        }
        float fcSr(float p,float q)=>(p+q)*.5f;
        sb.Do(sl);ls.Do(led);
        var lm=new BraxChampionsMeshBatch();float hh=ym-yh,cap=Mathf.Min(.54f,hh*.56f),fc=(f0+f1)*.5f;bool apt=u.trade=="pharmacy";
        var tw=apt?Inside(S("g1_pharmacy_green_lit",new Color(.2f,.85f,.4f),.3f,0f,new Color(.25f,1.0f,.45f)),.9f):jas?gRedLit:gLetterFace;
        BraxChampionsLetters3D.Text(lm,tw,jas||li==vOwalBok?gLetterSide:apt?gLetterSide:gRedLit,u.name,F(fc,yh+(hh-cap)*.5f,o0-.002f),yaw,cap,.10f,.12f,f1-f0-1.4f);
        BraxChampionsLetters3D.Build(lm,root,"G1 szyld "+u.name+(narozny?" (narożnik)":""));Signs++;
        fb(jas?gRedLit:led,a+.02f,b-.02f,ym-.035f,ym-.012f,o0-.012f,o0);
    }

    // ---- wejście: napis na krawędzi daszku i fala światła pod nim
    static void V2SzyldGlowny(BraxChampionsMeshBatch lm,float zf)
    {
        float yn=V2RyG+V2Rh+.22f,zn=G1HD+V2WstO(0f)+V2Rd-1.15f;
        BraxChampionsLetters3D.Text(lm,gLetterFace,gRedLit,"GALERIA GŁÓWNA",new Vector3(0f,yn,zn),0f,2.95f,.55f,.12f,40f);
        B(vCzarny,-19.6f,19.6f,yn-.14f,yn-.02f,zn-.55f,zn-.05f);for(float x=-18f;x<=18.1f;x+=4f)B(vCzarny,x-.05f,x+.05f,yn-.40f,yn-.10f,zn-.40f,zn-.20f);
        for(int k=0;k<5;k++)
        {
            var s=new V2Siatka();int n=G1Bogata?90:48;float f=k*.55f,am=.95f-.13f*k;
            for(int i=0;i<=n;i++){float x=Mathf.Lerp(-19f,19f,(float)i/n),ob=V2S((19f-Mathf.Abs(x))/6f),yy=G1HallTop+1.75f+am*ob*Mathf.Sin(x*.33f+f)*(.75f+.25f*Mathf.Sin(x*.11f-f)),g=.035f+.012f*k;s.Pas(new Vector3(x,yy-g,zf+.02f+.012f*k),new Vector3(x,yy+g,zf+.02f+.012f*k),Vector3.forward,i==0);}
            s.Do(k==2||k==4?gRedLit:led);
        }
    }
    // ---- fala światła na elewacji: co kilka lameli świecąca krawędź, wysokości układają się w falę dookoła budynku
    static void V2FalaSwiatla(float top)
    {
        float kr=G1Bogata?2.0f:3.0f;
        for(int sd=0;sd<4;sd++)
        {
            float K_=V2Kon(sd);int n=Mathf.RoundToInt(2f*K_/kr);var s=new V2Siatka();var c=new V2Siatka();
            for(int i=0;i<n;i++)
            {
                float u=-K_+(i+.5f)*2f*K_/n;if(sd==0&&Mathf.Abs(u)<27f)continue;float g=V2Gora(sd,u)-.5f,y0=V2WstY(sd,u)+V2Rh+.45f+(sd==0?1.0f+1.3f*V2Wznios(u):.9f)+.35f;
                float w=.5f+.5f*Mathf.Sin(u*.17f+sd*1.4f)*Mathf.Cos(u*.05f+sd),h=.7f+7.2f*w*w;float y1=Mathf.Min(g,y0+h);if(y1-y0<.5f)continue;
                bool zle=false;for(float y=y0;y<=y1;y+=1f)if(V2Okno(sd,u,y)>.05f)zle=true;if(zle)continue;
                int m_=Mathf.Max(1,Mathf.RoundToInt((y1-y0)/1.3f));var na=V2SkN(sd,u);bool cz=i%7==3;
                for(int k=0;k<=m_;k++){float y=Mathf.Lerp(y0,y1,(float)k/m_),d=.10f+V2Gleb(sd,u,y);(cz?c:s).Pas(V2Sk(sd,u-.045f,y,d),V2Sk(sd,u+.045f,y,d),na,k==0);}
            }
            s.Do(led);c.Do(gRedLit);
        }
    }

    // ---- kino: kosmos nad holem, ściana kas ze światłem, bramki świetlne w korytarzu
    static void V2KinoNowe()
    {
        // ten sam styl co w atrium: biały strop z otworem w kształcie chmury, w środku kosmos z planetami
        float y=G1F0,yc=G1Roof-1.35f,kx0=KX0,kx1=G1CinemaX1-.15f,kz0=KLobbyZ+.16f,kz1=G1HD-.27f;
        FlipHoles(vBiel,kx0,kx1,kz0,kz1,yc,new List<(float x0,float x1,float z0,float z1)>{(kx0+1.1f,kx1-1.1f,kz0+1.1f,kz1-1.1f)});V2Chmura('k',kx0+1.1f,kx1-1.1f,kz0+1.1f,kz1-1.1f,yc,0);
        for(float x=kx0+1.2f;x<kx1-1f;x+=2.2f)foreach(float z in new[]{kz0+.6f,kz1-.6f})m.Cylinder(ledWarm,new Vector3(x,yc-.002f,z),.06f,.008f,12,Quaternion.Euler(180,0,0),true,false);
        // ściana kas i baru: czerwone i białe kreski nad ekranami
        for(int i=0;i<56;i++){float x=-84.2f+i*.66f;if(x>-69f&&x<-64f)continue;float h=.35f+2.1f*Mathf.Pow(.5f+.5f*Mathf.Sin(x*.42f)*Mathf.Cos(x*.13f),2f);B(i%5==2?led:gRedLit,x-.03f,x+.03f,8.75f-h,8.75f,KLobbyZ+.195f,KLobbyZ+.215f);}
        // ściana od strony pasażu: grafit i płynące linie światła nad plakatami
        float xs=G1CinemaX1-.15f;B(vGrafit,xs-.02f,xs,y+.10f,G1Roof-.95f,G1NorthMallZ1+.02f,G1HD-.30f);
        for(int k=0;k<6;k++)
        {
            var s=new V2Siatka();int n=G1Bogata?44:24;for(int i=0;i<=n;i++){float z=Mathf.Lerp(G1NorthMallZ1+.3f,G1HD-.6f,(float)i/n),yy=6.9f+.52f*k+(.55f+.10f*k)*Mathf.Sin(z*.48f+k*.42f);s.Pas(new Vector3(xs-.024f,yy-.03f,z),new Vector3(xs-.024f,yy+.03f,z),Vector3.left,i==0);}
            s.Do(k%3==1?led:gRedLit);
        }
        // linie światła w posadzce wzdłuż dywanu
        foreach(float x in new[]{-71.45f,-65.75f})Flat(Inlay(led),x-.03f,x+.03f,KLobbyZ+1.2f,G1HD-4.2f,y+.012f);
        // korytarz: świetlne bramki między drzwiami do sal
        float yk=y+3.7f;var drzwi=new List<float>();for(int h=0;h<8;h++){KHall(h,out _,out _,out float zc,out _);drzwi.Add(zc+3f);}
        int nr=0;for(float z=-49.6f;z<24f;z+=2.45f)
        {
            bool zaj=false;foreach(float d in drzwi)if(z>d-1.15f&&z<d+3.05f)zaj=true;if(zaj)continue;
            var mat=nr++%2==0?gRedLit:led;foreach(var (xa,xb) in new[]{(KCorr0,KCorr0+.07f),(KCorr1-.07f,KCorr1)}){RB(gCinemaDark,xa,xb,y+.13f,yk-.01f,z-.13f,z+.13f,.02f,false,1);}
            RB(gCinemaDark,KCorr0+.07f,KCorr1-.07f,yk-.08f,yk-.004f,z-.13f,z+.13f,.02f,false,1);
            B(mat,KCorr0+.07f,KCorr0+.082f,y+.20f,yk-.09f,z-.035f,z+.035f);B(mat,KCorr1-.082f,KCorr1-.07f,y+.20f,yk-.09f,z-.035f,z+.035f);B(mat,KCorr0+.09f,KCorr1-.09f,yk-.092f,yk-.08f,z-.035f,z+.035f);
        }
    }
    // sala kinowa: dwie falujące linie światła wzdłuż ścian bocznych, idą w górę razem z rzędami
    static void V2SalaKina(float xa,float xb,float zc,float zd,float y,bool west)
    {
        foreach(float s in new[]{-1f,1f})
        {
            float xw=s<0?xa:xb;var nn=new Vector3(-s,0,0);bool scianaDrzwi=(s>0)==west;
            for(int l=0;l<3;l++)
            {
                var g=new V2Siatka();int n=G1Bogata?34:18;bool nowy=true;
                for(int i=0;i<=n;i++)
                {
                    float z=Mathf.Lerp(zc+1.3f,zd-.4f,(float)i/n),st=y+Mathf.Clamp((z-zc-KFront)/KRowD,0f,KRows)*KRise,yy=Mathf.Lerp(y+3.6f,st+3.2f,V2S((z-zc-3f)/9f))+.62f*l+.38f*Mathf.Sin(z*.55f+l*.8f+(s>0?1.2f:0f));
                    if(scianaDrzwi&&z>zc+1.9f&&z<zc+4.1f&&yy<y+3.1f){nowy=true;continue;}
                    if(yy>KHallTop-.75f)yy=KHallTop-.75f;g.Pas(new Vector3(xw-s*.052f,yy-.022f,z),new Vector3(xw-s*.052f,yy+.022f,z),nn,nowy);nowy=false;
                }
                g.Do(l==1?ledWarm:gRedLit);
            }
        }
    }
}
