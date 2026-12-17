using UnityEngine;

public sealed partial class BraxObozPosilek
{
    static readonly Color atrament=new Color(.047f,.069f,.072f,.98f);
    static readonly Color papier=new Color(.985f,.96f,.88f);
    static readonly Color bursztyn=new Color(.985f,.71f,.37f);
    static readonly Color karta=new Color(.094f,.126f,.134f);
    static Rect Pole(bool duze)
    {
        var r=BraxGui.BezpiecznyProstokat();
        float h=Mathf.Min(r.height,r.width);
        float w=Mathf.Min(r.width*.94f,h*(duze?1.34f:.78f));
        return duze ? new Rect(r.center.x-w*.5f,r.center.y-h*.4f,w,h*.8f)
            : new Rect(r.center.x-w*.5f,r.yMax-h*.17f,w,h*.105f);
    }
    public static bool Zajmuje(Vector2 p)=>aktywny && !aktywny.PosilekDniaTrwa && BraxDotyk.W(p,Pole(aktywny.menu));
    static Rect W(Rect r,float x,float y,float w,float h)=>
        new Rect(r.x+r.width*x,r.y+r.height*y,r.width*w,r.height*h);
    static void Tekst(Rect r,string t,float stopien,Color c,bool lewo=false)
    {
        var styl=BraxGui.Styl(Mathf.RoundToInt(stopien),true,lewo?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter,true);
        BraxGui.Napis(r,t,styl,c,false);
    }
    static bool Guzik(Rect r,string t,float px,bool jasny=false)
    {
        BraxGui.Zaokraglony(r,.18f*r.height,jasny?bursztyn:karta);
        Tekst(r,t,px,jasny?atrament:papier);
        return BraxDotyk.Klik(r);
    }
    static bool IkonaPosilku(Rect pole,Texture2D obraz)
    {
        float bok=Mathf.Min(pole.width,pole.height);
        var r=new Rect(pole.center.x-bok*.66f,pole.center.y-bok*.5f,bok*1.32f,bok);
        BraxGui.Pigulka(r,karta);
        GUI.DrawTexture(W(r,.12f,.06f,.76f,.88f),obraz?obraz:BraxIkony.Dlon,ScaleMode.ScaleToFit,true);
        return BraxDotyk.Klik(r);
    }
    bool napojeWidok;
    int dotyk=-1;
    float poczatek,przed,scroll,predkosc;
    bool przesuwam;
    void WyzerujKarte()
    {
        osoba=0;napojeWidok=false;scroll=0;dotyk=-1;przesuwam=false;predkosc=0;
    }
    void Przewin()
    {
        predkosc=0;dotyk=-1;przesuwam=false;
        int poz=napojeWidok?napoj[osoba]:danie[osoba];
        int ile=napojeWidok?napoje.Length:dania.Length;
        scroll=Mathf.Clamp(poz-.5f,0,Mathf.Max(0,ile-2.13f));
    }
    void Lista(Rect okno,Produkt[] lista,ref int nr,float h)
    {
        const float widoczne=2.13f;
        float krok=okno.height/widoczne,max=Mathf.Max(0,lista.Length-widoczne);
        var e=Event.current;var palec=e.mousePosition;
        bool w=okno.Contains(palec);
        if(w && e.type==EventType.ScrollWheel)
        {
            scroll=Mathf.Clamp(scroll+e.delta.y*.29f,0,max);predkosc=0;e.Use();
        }
        else if(w && e.type==EventType.MouseDown && e.button==0)
        {
            poczatek=palec.y;przed=scroll;przesuwam=false;predkosc=0;
            dotyk=Mathf.FloorToInt(scroll+(palec.y-okno.y)/krok);
            e.Use();
        }
        else if(dotyk>=0 && e.type==EventType.MouseDrag)
        {
            float dy=poczatek-palec.y;
            przesuwam|=Mathf.Abs(dy)>h*.014f;
            if(przesuwam)
            {
                float nowe=Mathf.Clamp(przed+dy/krok,0,max);
                predkosc=Mathf.Clamp((nowe-scroll)/Mathf.Max(.01f,Time.unscaledDeltaTime),-6f,6f);
                scroll=nowe;
            }
            e.Use();
        }
        else if(dotyk>=0 && e.type==EventType.MouseUp)
        {
            int koniec=Mathf.FloorToInt(scroll+(palec.y-okno.y)/krok);
            if(!przesuwam && w && dotyk==koniec && koniec<lista.Length)nr=koniec;
            dotyk=-1;e.Use();
        }
        if(e.type==EventType.Repaint && dotyk<0)
        {
            float dt=Mathf.Min(.062f,Time.unscaledDeltaTime);
            scroll=Mathf.Clamp(scroll+predkosc*dt,0,max);
            predkosc*=Mathf.Exp(-10f*dt);
        }
        GUI.BeginGroup(okno);
        for(int i=0;i<lista.Length;i++)
        {
            var r=new Rect(0,(i-scroll)*krok,okno.width*.975f,krok*.937f);
            if(r.yMin>=okno.height||r.yMax<=0)continue;
            var p=lista[i];bool wybrany=nr==i;
            BraxGui.Zaokraglony(r,h*.017f,wybrany?new Color(.23f,.197f,.139f):karta);
            if(wybrany)BraxGui.Pigulka(W(r,.006f,.18f,.006f,.64f),bursztyn);
            if(p.miniatura)GUI.DrawTexture(W(r,.018f,.01f,.235f,.98f),p.miniatura,ScaleMode.ScaleToFit,true);
            Tekst(W(r,.269f,.093f,.59f,.418f),p.nazwa,h*.038f,papier,true);
            Tekst(W(r,.269f,.525f,.61f,.343f),p.opis,h*.025f,wybrany?bursztyn:BraxGui.Szary,true);
            var znaczek=new Rect(r.xMax-.10f*r.width,r.center.y-h*.029f,h*.058f,h*.058f);
            BraxGui.Pigulka(znaczek,wybrany?bursztyn:atrament);
            Tekst(znaczek,wybrany?"✓":"+",h*.034f,wybrany?atrament:papier);
        }
        GUI.EndGroup();
        if(max>0)
        {
            var szyna=W(okno,.989f,0,.006f,1);
            BraxGui.Pigulka(szyna,karta);
            BraxGui.Pigulka(W(szyna,0,scroll/lista.Length,1,widoczne/lista.Length),bursztyn);
        }
    }
    bool WejsciePosilkuGotowe()
    {
        if(aktywny!=this||numer<0||miejsca==null||numer>=miejsca.Length||!gracz||!gracz.ready||gracz.Paused||
            gracz.seat!=miejsca[numer]||brax==null||!brax.zestaw||!brax.podano||brax.Zajety)return false;
        return !PosilekDniaTrwa&&!menu&&brax.Gotowy>=1f;
    }
    // Manual controls belong only to a separate, unscheduled visit.
    public bool SprobujZjesc()
    {
        if(!WejsciePosilkuGotowe()||brax.zjedzone)return false;
        brax.Jedz();return true;
    }
    public bool SprobujWypic()
    {
        if(!WejsciePosilkuGotowe()||brax.wypite)return false;
        brax.Pij();return true;
    }
    void OnGUI()
    {
        if(numer<0||miejsca==null||numer>=miejsca.Length||!gracz||!gracz.ready||gracz.Paused||
            gracz.seat!=miejsca[numer]||brax==null)return;
        if(PosilekDniaTrwa||brax.Gotowy<1)return;
        var r=Pole(menu);
        float h=r.height;
        if(!obsluga||dania==null||napoje==null||dania.Length==0||napoje.Length==0)return;
        for(int i=0;i<danie.Length;i++)
        {danie[i]=Mathf.Clamp(danie[i],0,dania.Length-1);napoj[i]=Mathf.Clamp(napoj[i],0,napoje.Length-1);}
        if(menu)
        {
            BraxGui.Zaokraglony(r,h*.046f,atrament);
            Tekst(W(r,.039f,.015f,.54f,.092f),"BRAXHORN    /    KARTA",h*.035f,bursztyn,true);
            const string imieGracza="BRAX";
            if(Guzik(W(r,.552f,.022f,.173f,.086f),imieGracza,h*.03f,osoba==0)){osoba=0;Przewin();}
            if(nyxa && Guzik(W(r,.735f,.022f,.166f,.086f),razem?"NYXA":"+ NYXA",h*.029f,osoba==1))
            {
                osoba=1;razem=true;
                Przewin();
            }
            if(Guzik(W(r,.911f,.022f,.07f,.086f),"×",h*.044f)){menu=false;return;}
            if(Guzik(W(r,.032f,.137f,.462f,.091f),"DANIA   ·   "+dania.Length,h*.032f,!napojeWidok))
            {napojeWidok=false;Przewin();}
            if(Guzik(W(r,.507f,.137f,.455f,.091f),"NAPOJE   ·   "+napoje.Length,h*.032f,napojeWidok))
            {napojeWidok=true;Przewin();}
            var lista=W(r,.032f,.257f,.94f,.465f);
            if(napojeWidok)Lista(lista,napoje,ref napoj[osoba],h);
            else Lista(lista,dania,ref danie[osoba],h);
            for(int i=0;i<(razem?2:1);i++)
            {
                var zestaw=(i==0?"Brax":"Nyxa")+"    /    "+dania[danie[i]].nazwa+"   +   "+napoje[napoj[i]].nazwa;
                Tekst(W(r,.04f,.737f+i*.055f,.93f,.052f),zestaw,h*.0275f,osoba==i?papier:BraxGui.Szary,true);
            }
            if(razem && Guzik(W(r,.035f,.864f,.32f,.105f),"BEZ NYXY",h*.026f))
            {razem=false;osoba=0;Przewin();}
            if(!razem)Tekst(W(r,.035f,.864f,.30f,.105f),"MIEJSCE "+(numer+1).ToString("00"),h*.029f,BraxGui.Szary,true);
            var zamow=W(r,.375f,.862f,.59f,.11f);
            if(obsluga.Wolna)
            {
                if(Guzik(zamow,razem?"ZAMÓW DLA DWOJGA":"ZAMÓW DO STOŁU",h*.033f,true))
                    Przyjmij();
            }
            else Tekst(zamow,"OBSŁUGA WRACA",h*.03f,papier);
            return;
        }
        if(!brax.zestaw){if(IkonaPosilku(r,BraxIkony.Menu))menu=true;return;}
        if(!brax.podano||brax.Zajety)return;
        if(!brax.zjedzone && IkonaPosilku(W(r,0,0,.485f,1),dania[danie[0]].miniatura))SprobujZjesc();
        if(!brax.wypite && IkonaPosilku(W(r,.515f,0,.485f,1),napoje[napoj[0]].miniatura))SprobujWypic();
        if(brax.zjedzone && brax.wypite && obsluga.Wolna && (drugi==null || drugi.wypite))
            if(IkonaPosilku(r,BraxIkony.Pierscien))Wyczysc();
    }
}
