using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(220)]
public sealed class BraxObozWahadlo : MonoBehaviour, IBraxInterakcja
{
    static readonly List<BraxObozWahadlo> Gruszki = new List<BraxObozWahadlo>();
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public enum Tryb { Uniki, Szybka, Refleks }
    public Tryb tryb;
    public float dlugosc;
    public Transform gumaGora, gumaDol;
    public float gumaGoraDlugosc, gumaDolDlugosc;
    Vector3 punktSpoczynku, predkoscGumy;
    int trafienia;
    const int CelUnikow = 12;
    const float MinimumRozbujania=.52f, KatDocelowy=48f;
    float minimumStanowiska=MinimumRozbujania;
    public float ProgRozbujania=>minimumStanowiska;
    public CapsuleCollider kolizjaGruszki;
    public static bool Trwa => aktywnaSeria;
    public static BraxObozWahadlo Wybrana => aktywnaSeria;
    string klipCiosu;
    int indeksKlipu;
    static readonly string[] KlipyRozbujania={"DOUBLE_PUNCH","JAB","STRAIGHT_PUNCH","LIGHT_PUNCH","HEAVY_PUNCH"};
    Transform piesc;
    Vector3 poprzedniaPiesc, poprzedniSrodekCiosu, kierunekStanowiska;
    bool czekaNaKontakt, pierwszeRozbujanie, unikNacisniety, bladRozbujania;
    float czasSerii, czasCiosu;
    int poczatekTrafienia, koniecTrafienia;
    public float Rozbujanie
    {
        get
        {
            // Energy-equivalent amplitude, not instantaneous speed (zero at a normal turning point).
            float omega=Mathf.Sqrt(9.81f/Mathf.Max(.1f,dlugosc));
            return Mathf.Clamp01(Mathf.Sqrt(kat*kat+predkosc*predkosc/(omega*omega))/KatDocelowy);
        }
    }
    float DystansPoziomy(Vector3 p)
    { Vector3 d=p-punktSpoczynku;d.y=0f;return d.sqrMagnitude; }
    public string Kontekst(Vector3 p)
    {
        if(tryb!=Tryb.Uniki || Trwa || !kolizjaGruszki || !gracz || !gracz.ready || gracz.Paused ||
            gracz.seat || gracz.vessel || gracz.autoGracza || !brax || !brax.Gotowy || brax.Przejete ||
            brax.BezPrzesuniecia || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || (BraxObozArena.AnyActive||BraxObozWalka.Trwa))return "";
        float d=DystansPoziomy(p);
        if(d>1.55f*1.55f*BraxObozZawodnik.K*BraxObozZawodnik.K)return "";
        foreach(var inna in Gruszki)
            if(inna && inna!=this && inna.tryb==Tryb.Uniki && inna.kolizjaGruszki &&
                inna.DystansPoziomy(p)<d-.0001f)return "";
        return "TRENUJ · GRUSZKA "+(numerStanowiska+1);
    }
    public int numerStanowiska;
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        if(!BraxStatystyki.MaEnergie()){BraxSport.Pokaz("ZA MAŁO ENERGII",2f);return true;}
        if(!ZnajdzRuchy()){BraxSport.Pokaz("BRAK KLIPU CIOSU LUB UNIKU",3f);return true;}
        // All three are arranged along Z. Approach from either X side,
        // so swinging bags do not enter adjacent stations.
        kierunekStanowiska=p.x<=punktSpoczynku.x?Vector3.right:Vector3.left;
        Vector3 miejsce=punktSpoczynku-kierunekStanowiska*(.55f*BraxObozZawodnik.K);
        Vector3 ray=miejsce+Vector3.up*.15f;
        if(!Physics.Raycast(ray,Vector3.down,out var floor,5f,~(1<<8),QueryTriggerInteraction.Ignore))return false;
        miejsce.y=floor.point.y+.025f;
        // Ignore the selected hanging bag when finding the floor: ray is offset.
        kat=predkosc=0f;os=Vector3.Cross(kierunekStanowiska,Vector3.up);
        transform.localRotation=spoczynek;
        Physics.SyncTransforms();
        gracz.TravelTo(miejsce,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
        brax.BezPrzesuniecia=true;brax.DoGardy();
        bool skalibrowana=KalibrujStanowisko(miejsce);
        while(!skalibrowana && ZnajdzRuchy(indeksKlipu+1))
        {
            gracz.TravelTo(miejsce,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
            skalibrowana=KalibrujStanowisko(miejsce);
        }
        if(!skalibrowana)
        {
            brax.BezPrzesuniecia=false;brax.WrocDoSwobodnegoRuchu();gracz.TravelTo(p);
            BraxSport.Pokaz("GRUSZKA · BŁĄD KALIBRACJI ZASIĘGU",3f);return true;
        }
        ZacznijSerie();aktywnaKamera=true;
        Debug.Log("BRAXHORN_OBOZ_GRUSZKA start "+numerStanowiska+" clip="+klipCiosu+" collider="+kolizjaGruszki.enabled);
        return true;
    }
    bool KalibrujStanowisko(Vector3 miejsce)
    {
        float K=BraxObozZawodnik.K;
        Vector3 cel=SrodekGruszki();
        if(!brax.ProbkaGruszki(klipCiosu,poczatekTrafienia))return false;
        Vector3 diff=Vector3.ProjectOnPlane(cel-piesc.position,Vector3.up);
        Vector3 bok=Vector3.Cross(Vector3.up,kierunekStanowiska);
        float odleglosc=Mathf.Clamp(.55f*K-Vector3.Dot(diff,kierunekStanowiska),.34f*K,.85f*K);
        Vector3 nowa=miejsce+kierunekStanowiska*(.55f*K-odleglosc)+bok*Mathf.Clamp(Vector3.Dot(diff,bok),-.12f*K,.12f*K);
        gracz.TravelTo(nowa,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
        brax.ProbkaGruszki(klipCiosu,poczatekTrafienia);
        float luka=Vector3.Distance(kolizjaGruszki.ClosestPoint(piesc.position),piesc.position);
        brax.DoGardy();brax.ProbkaGruszki("IDLE",0);
        Vector3 neutralna=glowa.position+Vector3.up*.06f*K;
        float potrzebny=-1f;
        Vector3 v=cel-transform.position;
        for(int i=1;i<=48;i++)
        {
            Vector3 punkt=transform.position+Quaternion.AngleAxis(-i,os)*v;
            if(Vector3.Distance(punkt,neutralna)<=.19f*K)
            {potrzebny=i;break;}
        }
        minimumStanowiska=Mathf.Clamp(Mathf.Max(MinimumRozbujania,(potrzebny+2f)/KatDocelowy),MinimumRozbujania,.88f);
        Debug.Log("BRAXHORN_OBOZ_GRUSZKA kalibracja "+numerStanowiska+" luka_piesci_m="+luka/K+" kat_glowy="+potrzebny+" prog="+minimumStanowiska);
        return luka<=.12f*K && potrzebny>0f && potrzebny<42f;
    }

    bool ZnajdzRuchy(int od=0)
    {
        if(!brax.Konfiguracja.Has("LEAN"))return false;
        foreach(var kosc in brax.poza.GetComponentsInChildren<Transform>(true))
        {
            if(kosc.name=="mixamorigHead")glowa=kosc;
            if(kosc.name=="mixamorigLeftHand")lewa=kosc;
            if(kosc.name=="mixamorigRightHand")prawa=kosc;
        }
        if(!glowa||!lewa||!prawa)return false;
        for(int i=od;i<KlipyRozbujania.Length;i++)
        {
            string id=KlipyRozbujania[i];
            if(!brax.Konfiguracja.Has(id))continue;
            var a=brax.Konfiguracja[id];
            if(!a.Attack||a.Hits.Count==0)continue;
            string bone=a.Hits[a.FirstHit].Bone;
            if(bone!="LeftHand"&&bone!="RightHand")continue;
            bool jedna=true;
            foreach(var hit in a.Hits.Values)if(hit.Bone!=bone||hit.Group!=a.Hits[a.FirstHit].Group)jedna=false;
            if(!jedna)continue;
            indeksKlipu=i;klipCiosu=id;poczatekTrafienia=a.FirstHit;koniecTrafienia=a.LastHit;
            piesc=bone=="LeftHand"?lewa:prawa;
            foreach(var kosc in brax.poza.GetComponentsInChildren<Transform>(true))
                if(kosc.name=="mixamorig"+bone+"Middle1") {piesc=kosc;break;}
            return true;
        }
        return false;
    }
    bool GotowyDoAkcji=>aktywnaSeria==this && !czekaNaKontakt && !brax.Akcja.Equals("LEAN") &&
        !brax.Akcja.Equals(klipCiosu) && !brax.Akcja.StartsWith("HIT_");
    public bool Uderz()
    {
        if(!GotowyDoAkcji||!brax.ZagrajTeraz(klipCiosu))return false;
        czekaNaKontakt=true;czasCiosu=Time.time;poprzedniaPiesc=piesc.position;poprzedniSrodekCiosu=SrodekGruszki();
        return true;
    }
    public bool Unik()
    {
        if(!GotowyDoAkcji || !pierwszeRozbujanie || !brax.ZagrajTeraz("LEAN"))return false;
        unikNacisniety=true;return true;
    }
    Vector3 SrodekGruszki()=>kolizjaGruszki?transform.TransformPoint(kolizjaGruszki.center):transform.position-transform.up*dlugosc;
    void RozliczUderzenie()
    {
        if(!czekaNaKontakt)return;
        Vector3 s=SrodekGruszki(),f=piesc.position;
        float K=BraxObozZawodnik.K;
        // Swept relative fist/bag trajectory across a rendered frame. The
        // authored hit window is necessary but never enough to grant impulse.
        bool klatka=brax.Akcja==klipCiosu && brax.Klatka>=poczatekTrafienia-1 && brax.Klatka<=koniecTrafienia+2;
        bool kontakt=Vector3.Distance(kolizjaGruszki.ClosestPoint(f),f)<=.07f*K ||
            OdlegloscOdcinka(poprzedniaPiesc-poprzedniSrodekCiosu,f-s,Vector3.zero)<=.14f*K;
        poprzedniaPiesc=f;poprzedniSrodekCiosu=s;
        if(klatka&&kontakt)
        {
            float omega=Mathf.Sqrt(9.81f/Mathf.Max(.1f,dlugosc));
            predkosc=Mathf.Clamp(Mathf.Max(0f,predkosc)+KatDocelowy*omega,0f,KatDocelowy*omega);
            rozbujania++;pierwszeRozbujanie=true;bladRozbujania=false;ostatniImpuls=Time.time;
            przejscie=poprzedniaProba=false;czekaNaKontakt=false;
            BraxSport.Pokaz("TRAFIENIE · ROZBUJANA",1f);return;
        }
        if(brax.Akcja!=klipCiosu||Time.time-czasCiosu>2f)
        {czekaNaKontakt=false;BraxSport.Pokaz("PUDŁO · POCZEKAJ NA GRUSZKĘ",1f);}
    }
    static BraxObozWahadlo aktywnaSeria;
    int uniki, bledy, seria, najlepsza, rozbujania;
    bool przejscie, trafionyWPrzejsciu, skonczone;
    Vector3 korzenSerii, glowaNeutralna, poprzedniSrodek, poprzedniaGlowa;
    bool poprzedniaProba;
    float ostatniImpuls;
    Transform glowa, lewa, prawa;
    Quaternion spoczynek;
    bool dotyka, cios;
    float kat, predkosc;
    Vector3 os, kierunekCiosu;

    void Cios(Vector3 skad, Vector3 kierunek, bool kop)
    {
        if (tryb==Tryb.Uniki || Trwa || kop || !gracz || !brax || brax.Przejete || BraxMinigra.Trwa) return;
        if ((skad - gracz.transform.position).sqrMagnitude > .01f ||
            (skad - transform.position + Vector3.up * dlugosc).sqrMagnitude > 3f * 3f) return;
        cios = true;
        kierunekCiosu = Vector3.ProjectOnPlane(kierunek, Vector3.up).normalized;
    }

    public static bool Blisko(Vector3 p)
    {
        foreach (var gruszka in Gruszki)
        {
            if (!gruszka || gruszka.tryb != Tryb.Uniki) continue;
            Vector3 odstep = p - gruszka.transform.position;
            odstep.y = 0f;
            if (odstep.sqrMagnitude < 2.4f * 2.4f) return true;
        }
        return false;
    }

    // Only activate the dedicated camera during a deliberate bag interaction,
    // never merely because the player walks past the station.
    public static bool KameraCwiczenia(BraxGymPlayer player, out Vector3 target, out Vector3 side)
    {
        target = side = Vector3.zero;
        if (!player || player.ruchy == null || player.ruchy.Przejete || BraxMinigra.Trwa) return false;
        foreach (var bag in Gruszki)
        {
            if (!bag || bag.gracz != player || !bag.aktywnaKamera || (bag.tryb==Tryb.Uniki && aktywnaSeria!=bag)) continue;
            var p = player.transform.position;
            var delta = bag.punktSpoczynku - p; delta.y = 0f;
            if (delta.sqrMagnitude > 2.6f * 2.6f || delta.sqrMagnitude < .01f)
            { bag.ZakonczSerie(); continue; }
            target = (p + bag.punktSpoczynku - Vector3.up * bag.dlugosc) * .5f + Vector3.up * .55f;
            side = Quaternion.AngleAxis(40f, Vector3.up) * -delta.normalized;
            return true;
        }
        return false;
    }

    bool aktywnaKamera;
    void ZacznijSerie()
    {
        if (aktywnaSeria && aktywnaSeria != this) aktywnaSeria.ZakonczSerie();
        aktywnaSeria = this;
        uniki = bledy = seria = najlepsza = rozbujania = 0;
        przejscie = trafionyWPrzejsciu = skonczone = poprzedniaProba = false;
        korzenSerii = gracz.transform.position;
        // The actual standing head region, sampled from the character/controller.
        glowaNeutralna = glowa.position + Vector3.up * (.06f*BraxObozZawodnik.K);
        czekaNaKontakt=pierwszeRozbujanie=unikNacisniety=bladRozbujania=dotyka=false;czasSerii=0f;
    }

    void ZakonczSerie()
    {
        aktywnaKamera = false; przejscie = poprzedniaProba = false;
        if (aktywnaSeria == this)
        {
            aktywnaSeria = null;czekaNaKontakt=false;
            if(brax){brax.BezPrzesuniecia=false;brax.WrocDoSwobodnegoRuchu();}
        }
    }

    // Swept distance in world coordinates; does not award points for button taps.
    static float OdlegloscOdcinka(Vector3 a, Vector3 b, Vector3 p)
    {
        var ab = b-a;
        float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p-a,ab)/ab.sqrMagnitude);
        return Vector3.Distance(a+ab*t,p);
    }

    void RozliczUnik(Vector3 srodek, Vector3 glowaSrodek, float zasieg)
    {
        if (aktywnaSeria != this || skonczone || !pierwszeRozbujanie || bladRozbujania) return;
        var odstep = gracz.transform.position-korzenSerii; odstep.y=0f;
        // Stay in the drill, rather than earning dodges by walking away.
        if (odstep.sqrMagnitude > .8f*.8f) { ZakonczSerie(); return; }
        if (!poprzedniaProba)
        {
            poprzedniSrodek=srodek; poprzedniaGlowa=glowaSrodek; poprzedniaProba=true; return;
        }
        float neutralna = OdlegloscOdcinka(poprzedniSrodek,srodek,glowaNeutralna);
        float rzeczywista = OdlegloscOdcinka(poprzedniSrodek-poprzedniaGlowa,srodek-glowaSrodek,Vector3.zero);
        poprzedniSrodek=srodek; poprzedniaGlowa=glowaSrodek;
        bool ruch = Rozbujanie>=ProgRozbujania && Mathf.Abs(predkosc)>4f;
        // One threat window per actual passage, with hysteresis at the boundary.
        if (!przejscie && ruch && neutralna <= zasieg)
        { przejscie=true; trafionyWPrzejsciu=false; }
        if (przejscie)
        {
            if (rzeczywista <= zasieg) trafionyWPrzejsciu=true;
            if (Vector3.Distance(srodek,glowaNeutralna)>zasieg+.10f || !ruch)
            {
                przejscie=false;
                if (trafionyWPrzejsciu) { bledy++; seria=0; }
                else if (ruch && unikNacisniety)
                {
                    uniki++; seria++; najlepsza=Mathf.Max(najlepsza,seria);
                    BraxSport.Pokaz("UNIK "+uniki+"/"+CelUnikow+" · SERIA "+seria,1.2f);
                }
                unikNacisniety=false;
                if (uniki >= CelUnikow)
                {
                    skonczone=true;
                    BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
                    BraxStatystyki.Dodaj(BraxStatystyki.Stat.Technika,6f);
                    BraxStatystyki.Dodaj(BraxStatystyki.Stat.Odpornosc,3f);
                    BraxSport.Pokaz("TRENING UKOŃCZONY · UNIKI "+uniki+" · BŁĘDY "+bledy+" · "+czasSerii.ToString("0.0")+" s",4f);
                    ZakonczSerie();
                }
            }
        }
    }

    void OnGUI()
    {
        if (aktywnaSeria != this || !gracz || gracz.Paused || skonczone) return;
        var r = BraxGui.BezpiecznyProstokat();
        float h = Mathf.Min(Screen.height,Screen.width);
        BraxGui.Napis(new Rect(r.xMin+h*.03f,r.yMin+h*.06f,r.width*.65f,h*.07f),
            "UNIKI "+uniki+"/"+CelUnikow+" · BŁĘDY "+bledy+" · SERIA "+seria+" · ROZBUJANIA "+rozbujania,
            BraxGui.Styl(Mathf.RoundToInt(h*.032f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
        var pasek=new Rect(r.xMin+h*.04f,r.yMin+h*.15f,h*.8f,h*.055f);
        BraxGui.Pigulka(pasek,BraxGui.Ciemny);
        BraxGui.Prostokat(new Rect(pasek.x,pasek.y,pasek.width*Rozbujanie,pasek.height),
            Rozbujanie<ProgRozbujania?new Color(.72f,.15f,.12f):new Color(.25f,.75f,.35f));
        BraxGui.Prostokat(new Rect(pasek.x+pasek.width*ProgRozbujania-h*.004f,pasek.y-h*.012f,h*.008f,pasek.height+h*.024f),new Color(1f,.18f,.15f));
        BraxGui.Napis(new Rect(pasek.x,pasek.yMax,h*.95f,h*.055f),
            !pierwszeRozbujanie?"UDERZ, ABY ROZBUJAĆ":Rozbujanie<Mathf.Min(1f,ProgRozbujania+.16f)?"ROZBUJAJ PRZED CZERWONĄ LINIĄ":"UTRZYMUJ RUCH · "+czasSerii.ToString("0.0")+" s",
            BraxGui.Styl(Mathf.RoundToInt(h*.026f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
        if(Przycisk(new Rect(r.xMax-h*.27f,r.yMin+h*.03f,h*.24f,h*.08f),"ZAKOŃCZ",h)){ZakonczSerie();return;}
        bool old=GUI.enabled;
        GUI.enabled=old&&GotowyDoAkcji;
        if(Przycisk(new Rect(r.xMin+h*.04f,r.yMax-h*.18f,h*.36f,h*.13f),"UDERZ",h))Uderz();
        GUI.enabled=old&&GotowyDoAkcji&&pierwszeRozbujanie&&!bladRozbujania;
        if(Przycisk(new Rect(r.xMax-h*.40f,r.yMax-h*.18f,h*.36f,h*.13f),"UNIK",h))Unik();
        GUI.enabled=old;
    }
    static bool Przycisk(Rect r,string napis,float h)
    {
        BraxGui.Pigulka(r,BraxGui.Ciemny);
        BraxGui.Napis(r,napis,BraxGui.Styl(Mathf.RoundToInt(h*.04f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        return BraxDotyk.Klik(r);
    }

    void OnEnable()
    {
        spoczynek = transform.localRotation;
        punktSpoczynku = transform.position;
        Gruszki.Add(this);
        BraxInterakcje.Dodaj(this);
        BraxGymPlayer.OnCios += Cios;
    }

    void OnDisable()
    {
        BraxGymPlayer.OnCios -= Cios;
        Gruszki.Remove(this);
        BraxInterakcje.Usun(this);
        ZakonczSerie();
        transform.localRotation = spoczynek;
        dotyka = cios = aktywnaKamera = false;
        kat = predkosc = 0f;
        predkoscGumy = Vector3.zero;
        if (tryb == Tryb.Refleks)
        {
            transform.position = punktSpoczynku;
            UstawGumy();
        }
    }

    void LateUpdate()
    {
        if (!gracz || !brax || !brax.Gotowy || brax.Przejete || BraxMinigra.Trwa)
        { ZakonczSerie(); return; }
        if (gracz.Paused) return;
        if(tryb==Tryb.Uniki){AktualizujStanowisko();return;}

        if (!glowa)
        {
            foreach (var kosc in brax.poza.GetComponentsInChildren<Transform>(true))
            {
                if (kosc.name == "mixamorigHead") glowa = kosc;
                if (kosc.name == "mixamorigLeftHand") lewa = kosc;
                if (kosc.name == "mixamorigRightHand") prawa = kosc;
            }
            if (!glowa || !lewa || !prawa) { enabled = false; return; }
        }

        Vector3 srodek = transform.position - transform.up * dlugosc;
        if (cios)
        {
            cios = false;
            float zasiegDloni = .21f * BraxObozZawodnik.K;
            if (kierunekCiosu.sqrMagnitude > .5f &&
                Mathf.Min((lewa.position - srodek).sqrMagnitude, (prawa.position - srodek).sqrMagnitude)
                <= zasiegDloni * zasiegDloni)
            {
                if (tryb == Tryb.Uniki)
                {
                    if (aktywnaSeria != this)
                    {
                        if (!BraxStatystyki.MaEnergie()) { BraxSport.Pokaz("ZA MAŁO ENERGII",2f); return; }
                        ZacznijSerie();
                    }
                    rozbujania++; ostatniImpuls=Time.time;
                    // Do not count the outgoing punch as an incoming dodge.
                    przejscie = poprzedniaProba = false;
                }
                aktywnaKamera = true;
                if (tryb == Tryb.Refleks)
                    predkoscGumy = Vector3.ClampMagnitude(predkoscGumy + kierunekCiosu * 3.2f, 4.5f);
                else
                {
                    Vector3 nowaOs = Vector3.Cross(kierunekCiosu, Vector3.up);
                    float impuls = tryb == Tryb.Szybka ? 320f : 145f;
                    if (Mathf.Abs(kat) < 1f && Mathf.Abs(predkosc) < 2f) os = nowaOs;
                    predkosc = Mathf.Clamp(predkosc + impuls * Vector3.Dot(nowaOs, os), -impuls, impuls);
                }
                if (tryb != Tryb.Uniki)
                    BraxSport.Pokaz("GRUSZKA · TRAFIENIA " + ++trafienia, 1.2f);
            }
        }

        float dt = Mathf.Min(Time.deltaTime, .035f);
        if (tryb == Tryb.Refleks)
        {
            Vector3 odchylenie = transform.position - punktSpoczynku;
            predkoscGumy -= (90f * odchylenie + 4.5f * predkoscGumy) * dt;
            transform.position = punktSpoczynku + Vector3.ClampMagnitude(odchylenie + predkoscGumy * dt, .48f);
            UstawGumy();
            return;
        }

        predkosc -= (9.81f / dlugosc * Mathf.Sin(kat * Mathf.Deg2Rad) * Mathf.Rad2Deg + 1.1f * predkosc) * dt;
        kat += predkosc * dt;
        if (tryb == Tryb.Szybka && Mathf.Abs(kat) > 76f)
        {
            kat = Mathf.Sign(kat) * 76f;
            predkosc *= -.76f;
        }
        if (Mathf.Abs(kat) < .1f && Mathf.Abs(predkosc) < .25f) kat = predkosc = 0f;
        if (tryb == Tryb.Uniki && aktywnaKamera && Mathf.Abs(kat) < 4f && Mathf.Abs(predkosc) < 12f)
            BraxSport.Pokaz("UDERZ GRUSZKĘ, ABY JĄ ROZBUJAĆ", .2f);
        Quaternion baza = transform.parent ? transform.parent.rotation * spoczynek : spoczynek;
        transform.rotation = kat == 0f ? baza : Quaternion.AngleAxis(kat, os) * baza;

        if (tryb != Tryb.Uniki) return;
        srodek = transform.position - transform.up * dlugosc;
        Vector3 glowaSrodek = glowa.position + Vector3.up * (.08f * BraxObozZawodnik.K);
        float zasieg = .23f * BraxObozZawodnik.K;
        bool kontakt = Mathf.Abs(predkosc) > 4f && (srodek - glowaSrodek).sqrMagnitude <= zasieg * zasieg;
        if (kontakt && !dotyka)
        {
            if (aktywnaSeria == this && przejscie) trafionyWPrzejsciu = true;
            brax.Reakcja("HeadHit");
            BraxSport.Pokaz("TRAFIENIE GRUSZKĄ", 1f);
        }
        dotyka = kontakt;
        if (Time.time - ostatniImpuls > .35f) RozliczUnik(srodek,glowaSrodek,zasieg);
    }

    void AktualizujStanowisko()
    {
        // Integrate every hanging bag, including the unselected two. Their
        // colliders are never disabled during or outside the exercise.
        float dt=Mathf.Min(Time.deltaTime,.1f);
        if(dlugosc<=.01f)return;
        int kroki=Mathf.Max(1,Mathf.CeilToInt(dt/.008f));
        float step=dt/kroki;
        for(int i=0;i<kroki;i++)
        {
            predkosc-=(9.81f/dlugosc*Mathf.Sin(kat*Mathf.Deg2Rad)*Mathf.Rad2Deg+.34f*predkosc)*step;
            kat+=predkosc*step;
            if(Mathf.Abs(kat)>52f){kat=Mathf.Sign(kat)*52f;predkosc*=-.65f;}
        }
        if(Mathf.Abs(kat)<.08f&&Mathf.Abs(predkosc)<.25f)kat=predkosc=0f;
        Quaternion baza=transform.parent?transform.parent.rotation*spoczynek:spoczynek;
        transform.rotation=kat==0f?baza:Quaternion.AngleAxis(kat,os)*baza;
        if(aktywnaSeria!=this)return;
        Physics.SyncTransforms();
        czasSerii+=Time.deltaTime;
        RozliczUderzenie();
        if(pierwszeRozbujanie && !bladRozbujania && Rozbujanie<ProgRozbujania)
        {
            // Losing momentum breaks this series; a new real strike is needed.
            bladRozbujania=true;bledy++;uniki=seria=0;przejscie=poprzedniaProba=false;
            BraxSport.Pokaz("ZA WOLNO · ROZBUJAJ OD NOWA",2f);
        }
        Vector3 srodek=SrodekGruszki(),glowaSrodek=glowa.position+Vector3.up*(.06f*BraxObozZawodnik.K);
        float zasieg=.19f*BraxObozZawodnik.K;
        bool kontakt=pierwszeRozbujanie && Mathf.Abs(predkosc)>4f &&
            (Vector3.Distance(kolizjaGruszki.ClosestPoint(glowaSrodek),glowaSrodek)<=.105f*BraxObozZawodnik.K ||
             (poprzedniaProba && OdlegloscOdcinka(poprzedniSrodek-poprzedniaGlowa,srodek-glowaSrodek,Vector3.zero)<=zasieg));
        if(kontakt && !dotyka)
        {
            if(przejscie)trafionyWPrzejsciu=true;
            brax.Reakcja("HeadHit");unikNacisniety=false;
            BraxSport.Pokaz("TRAFIENIE GRUSZKĄ",1f);
        }
        dotyka=kontakt;
        if(Time.time-ostatniImpuls>.25f)RozliczUnik(srodek,glowaSrodek,zasieg);
        if(brax.Akcja!="LEAN"&&!przejscie)unikNacisniety=false;
    }

    void UstawGumy()
    {
        UstawGume(gumaGora, gumaGoraDlugosc, transform.position + Vector3.up * (.15f * BraxObozZawodnik.K), -1f);
        UstawGume(gumaDol, gumaDolDlugosc, transform.position - Vector3.up * (.16f * BraxObozZawodnik.K), 1f);
    }

    static void UstawGume(Transform guma, float dlugosc, Vector3 doPunktu, float zwrot)
    {
        if (!guma || dlugosc <= 0f) return;
        Vector3 odcinek = doPunktu - guma.position;
        guma.rotation = Quaternion.FromToRotation(Vector3.up * zwrot, odcinek);
        guma.localScale = new Vector3(1f, odcinek.magnitude / dlugosc, 1f);
    }
}
