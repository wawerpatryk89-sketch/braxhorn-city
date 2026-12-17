using System.Collections.Generic;
using UnityEngine;
using R = BraxChampionsRekwizyt;
using T = BraxChampionsTorKladow;
using W = BraxWnetrzaKit;

/// <summary>BRAXHORN QUAD PARK - the paddock's building after the owner's site concept (the board of 30.11.2026 05:20
/// "BRAXHORN QUAD PARK / SITE CONCEPT": "Masz projekty ... plan mniej więcej, jak coś nie gra to zmień, tylko na lepsze"),
/// finished after his word of 06:37-06:39: "Gdzie jest premium? Gdzie jest wszystko wykończone teksturą? Wszystko, każda
/// jedna ściana ... Zero sztucznych rzeczy." Every surface carries a photoscanned material, the furniture, the plants and
/// the boulders are real Poly Haven models (BraxChampionsRekwizyt), nothing is a plain colour but the glass.
/// One long building along the car park's west side, its front to the car park (east), its south end to the start
/// straight, in the board's order from the track end:
///   - THE MAIN HALL (office): 24 x 13 m, glass from the floor to a graphite fascia with BRAXHORN and the mountain mark,
///     the entrance on the car park's middle aisle under a canopy with a timber soffit and four downlights; inside the
///     stone reception before a timber-slat brand wall, a leather lounge on a wool rug, armchairs facing the track, a
///     meeting table, teak panelling on the walls, a timber ceiling with pendant lamps, plants. On its roof THE VIP
///     TERRACE: timber decking, a glass balustrade 1.1 m with a teak handrail, a pergola on slim columns over its north
///     half, lounges, a parasol, bar tables along the glass over the track.
///   - THE TIMBER TOWER: vertical teak slats, taller than the rest; through it the open stairs up to the terrace
///     (26 x 16.2 cm, 30 cm treads).
///   - THE RENTAL: a glass showroom - teak panelling, the counter with its screens, a lounge corner -
///     two of the quads standing in its open front, ready to roll out.
///   - THE GARAGE: four bays, their shutters rolled up, a quad in each on a rubber floor, steel-and-oak shelving, a
///     workbench with a tool chest, wall lamps on the piers, steel bollards.
/// Before the front: granite paving, planted beds (grass tufts, ferns, mossy boulders) along the car park, a parasol with
/// bistro sets by the entrance; boulders and grasses either side of the gate.
/// The six quads of the fleet stand in the garage (1-4) and the rental's front (5, 6), facing out to the paddock - no
/// podiums (owner 30.11 01:15), floors flush with the asphalt (no step for the wheels or the feet).
/// Charcoal ribbed steel cladding (Poly Haven Corrugated Iron 02), graphite facade panels (Concrete Tile Facade), teak,
/// Hinoki decking, granite, marble, a ballast roof. Real sizes x K. Nothing glows (the owner's rule): warm point lights.</summary>
public static class BraxChampionsKlubKladow
{
    static float K => BraxClaudeOsiedle.K;
    // the building: back (west) and front (east); the paving before the front to the car park's islands
    public const float BX0 = -76f, BX1 = -63f, PlacX1 = -58.3f, PlacZ0 = 936.6f, PlacZ1 = 1001.4f;
    // the main hall with the VIP terrace on its roof (TH: the terrace's deck over the paddock)
    public const float HZ0 = 938f, HZ1 = 962f, TH = 4.2f, Szklo = 3.1f, Balustrada = 1.1f;
    public const float DrzwiZ = 945f, DrzwiW = 2.4f, DrzwiH = 2.6f;                  // the entrance: on the car park's aisle (z 942..948)
    // the timber tower with the stairs to the terrace: 26 risers, 25 treads of 30 cm rising to the west
    public const float WZ0 = 962f, WZ1 = 964.4f, WH = 7f, Stopien = .161538f, Bieg = .3f, SchodyX1 = -64.5f;
    public const int Stopni = 26;
    // the rental (six 2.6 m bays, the two middle ones open) and the garage (four 4.5 m bays)
    public const float RZ0 = 964.4f, RZ1 = 980f, RH = 3.8f, RModul = 2.6f, RX0 = -75f;
    public const float GZ0 = 982f, GZ1 = 1000f, GH = 4.2f, GModul = 4.5f, BramaW = 3.4f, BramaH = 3f, GX0 = -75f;
    public const float Posadzka = .04f;                                             // the floors over the asphalt: no step
    // the planted beds along the paving's car park edge (1.9 m wide, a 2.8 m walk left before the front)
    public const float RabataX0 = -60.3f, RabataX1 = -58.4f;

    static Material granit, deski, teak, marmur, guma, szklo, szkloKlubu, elewacja, panel, terrazzo, roleta, dywan, zwir, skora, bialy, chodnik;
    static void Materialy()
    {
        granit = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_granit", "granite_tile_04", 2f, new Color(1.02f, 1f, .98f));
        deski = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_deski", "hinoki_planks", 1.89f, Color.white);
        teak = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_teak", "teak_veneer", 1f, Color.white);
        marmur = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_marmur", "marble_01", 1.5f, Color.white);
        guma = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_guma", "rubber_tiles", 1f, new Color(1.32f, 1.32f, 1.34f));   // the garage's rubber floor (audit 30.11: at .55 the tiles were a black plane)
        szklo = BraxChampionsHarbour.Surface("tor_kladow_klub_szklo", new Color(.72f, .80f, .84f, .22f), .04f, 0f, null, true);
        szkloKlubu = BraxChampionsHarbour.Surface("tor_kladow_klub_szklo_okna", new Color(.45f, .52f, .56f, .24f), .03f, .2f, null, true);   // clear glazing: the inside shows
        // the cladding: charcoal ribbed steel sheet (the scan is a grey-green zinc, 89/88/81: brought to a neutral charcoal),
        // its ribs standing; the fascias and the roofs' edges graphite facade panels with their joints
        elewacja = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_elewacja", "corrugated_iron_02", 2.7f, new Color(.72f, .725f, .78f));
        panel = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_panel", "concrete_tile_facade", 2.09f, new Color(1.12f, 1.12f, 1.12f));
        terrazzo = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_posadzka", "granite_tile_04", 2f, new Color(.66f, .66f, .68f));   // graphite granite slabs (the board's floors)
        roleta = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_roleta", "painted_metal_shutter", 2f, new Color(.36f, .36f, .38f));   // the garage's shutters, graphite
        dywan = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_dywan", "poly_wool_herringbone", .5f, new Color(.78f, .76f, .72f));   // the lounge's wool rug
        chodnik = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_chodnik", "poly_wool_herringbone", .5f, new Color(.3f, .3f, .32f));   // the graphite runner from the door
        zwir = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_dach", "gravel_embedded_concrete_02", 2f, new Color(.62f, .62f, .64f));   // the flat roofs' ballast
        skora = BraxChampionsFoundation.LibraryLeather("tor_kladow_klub_skora", Color.white);                              // black leather (visors, sleeves)
        bialy = BraxChampionsFoundation.LibraryMetal("tor_kladow_klub_litery", new Color(.93f, .93f, .91f));               // the letters: white powder-coated aluminium
    }

    public static int Klady, Siedzisk, Roslin, Glazow;
    static readonly Vector3[] miejsca = new Vector3[BraxChampionsKlady.Flota.Length];
    static Transform korzen;
    static BraxKatalog.Ctx kat;

    /// <summary>The paving, the main hall with the terrace, the timber tower with the stairs, the rental, the garage, the planted
    /// beds and the gate; the six quads.</summary>
    public static void Zbuduj(Transform g, BraxChampionsMeshBatch b, float y, BraxChampionsTorCzas czas, AudioClip wolne, AudioClip jazda)
    {
        Materialy();
        korzen = g; Siedzisk = 0; miejscaSiedzace.Clear(); pulpity.Clear(); Roslin = 0; Glazow = 0; R.Zeruj();
        kat = new BraxKatalog.Ctx { m = b, root = g, cols = g, unit = K, water = null, inst = g, seat = (pp, ff, ll) => { } };
        BraxChampionsLasKladow.Dodatkowe.Clear();
        BraxChampionsLasKladow.Dodatkowe.AddRange(T.DrzewaParkingu);                // the car park's islands' trees
        // the granite paving before the front: flush (3 cm over the asphalt - nothing coplanar, no step)
        b.BoxMinMax(granit, BX1, PlacX1, y - .08f, y + .03f, PlacZ0, PlacZ1);
        Hala(b, y);
        Taras(b, y + TH);
        Wieza(b, y);
        Wypozyczalnia(b, y);
        Garaz(b, y);
        Zielen(b, y + .03f);
        // the back (west) and the north walls (audit 30.11: blank dark planes): a granite plinth, bays of teak slats
        b.BoxMinMax(granit, BX0 - .04f, BX0, y, y + .35f, HZ0, WZ1); b.BoxMinMax(granit, RX0 - .04f, RX0, y, y + .35f, WZ1, RZ1);
        b.BoxMinMax(granit, GX0 - .04f, GX0, y, y + .35f, GZ0, GZ1); b.BoxMinMax(granit, GX0, BX1, y, y + .35f, GZ1, GZ1 + .04f);
        foreach (var (z0, z1) in new[] { (941f, 945f), (950.5f, 954.5f), (957f, 960.5f) }) Lamele(b, true, BX0, -1f, z0, z1, y + .35f, y + TH - .5f);
        foreach (var (z0, z1) in new[] { (967.5f, 971.5f), (974.5f, 978f) }) Lamele(b, true, RX0, -1f, z0, z1, y + .35f, y + RH - .45f);
        foreach (var (z0, z1) in new[] { (985f, 989f), (993f, 997f) }) Lamele(b, true, GX0, -1f, z0, z1, y + .35f, y + GH - .45f);
        Lamele(b, false, GZ1, 1f, GX0 + 2.5f, GX0 + 6.5f, y + .35f, y + GH - .45f);
        Brama(b);
        Szkolenie(g,b,y);
        // the quads: 1-4 in the garage, 5 and 6 in the rental's open front, all facing the paddock (east)
        // Six bays north of the visitor parking, two banks with an open aisle.
        // The booth and garage driveways run east to west and stay clear.
        for (int j=0; j<6; j++)
        {
            float bx = -55f + 3.15f * j + (j >= 3 ? 2.8f : 0f), bz=979.5f;
            miejsca[j+6]=new Vector3(bx,T.PaddockY+.012f,bz);
            foreach(float side in new[]{-1f,1f})
                b.Box(T.biel,new Vector3(bx+side*1.42f,T.PaddockY+.009f,bz),new Vector3(.07f,.008f,3.7f));
            b.Box(j<3 ? T.zloto : T.biel,new Vector3(bx,T.PaddockY+.009f,bz+1.815f),new Vector3(2.77f,.008f,.07f));
        }
        Klady = 0;
        for (int i = 0; i < BraxChampionsKlady.Flota.Length && i < miejsca.Length; i++)
        {
            var f = BraxChampionsKlady.Flota[i];
            try
            {
                var go = BraxChampionsKlady.Postaw(g, f.model, f.kolor, f.napis, miejsca[i] * K, i < 6 ? 90f : 180f, czas, wolne, jazda);
                if (go) Klady++;
            }
            catch (System.Exception e) { BraxBuildQuality.Warn("DO POPRAWKI TOR_KLADOW_KLAD " + f.napis + ": " + e.Message); }
        }
        var punkt = new GameObject("QUAD PARK | obsługa stanowisk");
        punkt.transform.SetParent(g,false);
        var biuro = punkt.AddComponent<BraxChampionsQuadTerminal>();
        biuro.stanowiska = pulpity.ToArray();
        biuro.krzesla = miejscaSiedzace.ToArray();
        biuro.skala = K;
        biuro.obiekt = g;
        Siedzisk = miejscaSiedzace.Count;
        Debug.Log("MISTRZOWIE_QUAD_PARK klady=" + Klady + " siedzisk=" + Siedzisk + " modeli=" + R.Postawione + " brak=" + R.Brak + " roslin=" + Roslin + " glazow=" + Glazow);
    }

    // ---------------------------------------------------------------- helpers
    static void Mur(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        b.BoxMinMax(m, x0, x1, y0, y1, z0, z1);
        W.KolizjaMM(x0 * K, x1 * K, y0 * K, y1 * K, z0 * K, z1 * K);
    }

    static readonly List<BraxSeat> miejscaSiedzace = new List<BraxSeat>();
    static readonly List<Vector3> pulpity = new List<Vector3>();
    static void Szkolenie(Transform g,BraxChampionsMeshBatch b,float y)
    {
        var ster=new GameObject("Quad Park | próba techniczna i obsługa").AddComponent<BraxChampionsQuadPark>();
        ster.transform.SetParent(g,false); ster.obiekt=g; ster.skala=K; ster.poziom=y; ster.woda=T.woda;
        var tor=new[] { new Vector3(-111,0,992.5f),new Vector3(-118,0,994),new Vector3(-125,0,991.25f),
            new Vector3(-132,0,993.5f),new Vector3(-139,0,992),new Vector3(-143,0,987),
            new Vector3(-138,0,981),new Vector3(-131,0,980.4f),new Vector3(-124,0,983) };
        ster.bramki=tor;
        void Pas(float x,float z,float a,float d,Material m,float szer=.12f,float h=.047f)
        {
            Vector3 p=new Vector3(x,y+h,z),q=new Vector3(a,y+h,d),v=Vector3.Cross(Vector3.up,(q-p).normalized)*(.5f*szer);
            b.Quad(m,p-v,q-v,q+v,p+v);
        }
        void Strzalka(float x,float z,float dx,float dz,Material m)
        {
            Pas(x-dx,z-dz,x+dx,z+dz,m,.22f,.058f);
            for(int j=-1;j<=1;j+=2)Pas(x+dx,z+dz,x+.18f*dx+j*.67f*dz,z+.18f*dz-j*.67f*dx,m,.23f,.058f);
        }
        void Stozek(float x,float z,bool start)
        {
            var m=start?T.niebieski:T.pomarancz;
            b.BoxMinMax(guma,x-.21f,x+.21f,y+.015f,y+.066f,z-.21f,z+.21f);
            for(int j=0;j<5;j++)
                b.Cylinder(j%2==0?m:T.biel,new Vector3(x,y+.066f+.104f*j,z),.168f-.027f*j,.104f,16,Quaternion.identity,true,false,.141f-.027f*j);
        }
        Pas(-147,976,-107,976,T.biel); Pas(-147,998,-107,998,T.biel); Pas(-147,976,-147,998,T.biel);
        for(int i=0;i<tor.Length;i++)
        {
            var p=tor[i]; float dx=i==5?1.92f:0f,dz=i==5?0f:1.92f;
            foreach(float j in new[]{-1f,1f})Stozek(p.x+j*dx,p.z+j*dz,i==0);
            Pas(p.x-dx,p.z-dz,p.x+dx,p.z+dz,i==0?T.niebieski:T.biel,i==0?.44f:.095f);
            if(i>0)
            {
                var dir=(p-tor[i-1]).normalized;var mid=(p+tor[i-1])*.5f;
                Strzalka(mid.x,mid.z,dir.x*.83f,dir.z*.83f,T.zloto);
            }
        }
        for(int j=0;j<20;j++) {
            float a=j*Mathf.PI/20f,c=(j+1)*Mathf.PI/20f;
            Pas(-137-8.9f*Mathf.Sin(a),987+8.9f*Mathf.Cos(a),-137-8.9f*Mathf.Sin(c),987+8.9f*Mathf.Cos(c),j%2==0?T.biel:T.czerwien,.48f);
        }
        Strzalka(-108.7f,992.5f,-.8f,0,T.niebieski);
        for(int i=0;i<2;i++)for(int j=0;j<12;j++)
            Pas(-117+i*.42f,979+j*.46f,-117+i*.42f,979.46f+j*.46f,(i+j)%2==0?T.czern:T.biel,.42f);
        Pas(-116.5f,979,-110.5f,979,T.czerwien,.28f); Pas(-116.5f,984.5f,-110.5f,984.5f,T.czerwien,.28f);
        Pas(-110.5f,979,-110.5f,984.5f,T.czerwien,.3f);
        foreach(float x in new[]{-113f,-114f,-115f})Pas(x,980.2f,x,983.3f,T.biel,.29f);
        foreach(float x in new[]{-98.6f,-93f,-87.4f})foreach(float z in new[]{980.55f,985,989.45f})
        {
            Mur(b,T.stal,x-.14f,x+.14f,y,y+3.59f,z-.14f,z+.14f);
            b.BoxMinMax(T.czern,x-.22f,x+.22f,y,y+.56f,z-.22f,z+.22f);
            for(int i=0;i<3;i++)b.BoxMinMax(T.zloto,x-.153f,x+.153f,y+.7f+.21f*i,y+.8f+.21f*i,z-.153f,z+.153f);
        }
        Mur(b,T.dachTrybuny,-99,-87,y+3.55f,y+3.8f,980,990);
        for(int i=0;i<23;i++) b.BoxMinMax(teak,-98.6f+.5f*i,-98.47f+.5f*i,y+3.41f,y+3.56f,980,990);
        foreach(float x in new[]{-96f,-90f})
        {
            Material kolor=x==-96?T.niebieski:T.pomarancz;
            foreach(float dz in new[]{-1f,1f})
            {
                float z=985+dz*4.91f;
                b.BoxMinMax(T.czern,x-3,x+3,y+2.84f,y+3.83f,z-.12f,z+.12f);
                b.BoxMinMax(kolor,x-2.97f,x+2.97f,y+2.84f,y+2.94f,z-.138f,z+.138f);
                BraxChampionsLetters3D.Text(b,T.biel,T.czern,x==-96?"MYJNIA":"SERWIS",new Vector3(x,y+3.37f,z+dz*.15f),dz<0?180:0,.43f,.034f,.19f,4.7f);
                float sx=x+dz*1.85f;
                Pas(sx,980,sx,990,kolor,.18f);
                b.BoxMinMax(T.biel,sx-.055f,sx+.055f,y+3.365f,y+3.415f,980.5f,989.5f);
                for(int i=0;i<4;i++) Pas(x-.65f,983.25f+i*1.1f,x+.65f,983.25f+i*1.1f,T.czern,.09f);
                b.BoxMinMax(T.czern,sx-.12f,sx+.12f,y+.02f,y+.04f,981.2f,988.8f);
                for(int i=0;i<53;i++)b.BoxMinMax(T.stal,sx-.108f,sx+.108f,y+.04f,y+.043f,981.3f+i*.14f,981.345f+i*.14f);
                if(x==-96)
                {
                    b.Cylinder(T.stal,new Vector3(sx,y,985),.066f,3.48f,14);
                    W.Kolizja(new Vector3(sx,y+1.72f,985)*K,new Vector3(.15f,3.44f,.15f)*K,Quaternion.identity);
                    for(int i=0;i<4;i++)b.Cylinder(T.niebieski,new Vector3(sx,y+.51f+i*.49f,985),.103f,.13f,12);
                }
            }
            W.Lampa("Quad Park | stanowisko",new Vector3(x,y+3.25f,985)*K,1.15f,6*K,Color.white);
        }
        for(int i=0;i<2;i++)
        {
            float x=-87.98f,z=982f+5f*i;
            Mur(b,T.czern,x-.39f,x+.39f,y,y+1.1f,z-.74f,z+.74f);
            b.BoxMinMax(T.stal,x-.41f,x+.41f,y+1.1f,y+1.17f,z-.76f,z+.76f);
            for(int j=0;j<5;j++) b.BoxMinMax(T.pomarancz,x-.428f,x-.39f,y+.15f+j*.18f,y+.29f+j*.18f,z-.7f,z+.7f);
        }
        foreach(float z in new[]{982f,988f}) { Donica(b,-100.2f,y,z,.65f); Donica(b,-85.9f,y,z,.65f); }
        foreach(float z in new[]{974.8f,986f,995f})Strzalka(-45.73f,z,0,1.22f,T.zloto);
        foreach(float x in new[]{-49f,-61f,-73f})Strzalka(x,1004,-1.35f,0,T.zloto);
        foreach(float z in new[]{999f,991f,978f,968f,958f})Strzalka(-79.5f,z,0,-1.26f,T.zloto);
        Strzalka(-81.7f,953,-.7f,-1.11f,T.zloto);Strzalka(-84.5f,945,0,-1.33f,T.zloto);
        for(int i=0;i<6;i++)Pas(-33.42f+i*1.14f,943.8f,-33.42f+i*1.14f,946.2f,T.biel,.49f);
        foreach(float z in new[]{943.65f,946.35f})Pas(-62.8f,z,-34.5f,z,T.biel,.14f);
        foreach(float x in new[]{-83.6f,-78.1f})b.Cylinder(T.stal,new Vector3(x,y,1006.5f),.061f,2.82f,12);
        Mur(b,T.czern,-84,-77.7f,y+1.78f,y+2.86f,1006.4f,1006.6f);
        BraxChampionsLetters3D.Text(b,T.biel,T.czern,"START",new Vector3(-80.85f,y+2.33f,1006.36f),180,.54f,.038f,.25f,4.9f);
    }


    static void Miejsce(Vector3 p, Vector3 f, string nazwa)
    {
        var s = W.Siedzisko(p * K, f, nazwa);
        if(s) miejscaSiedzace.Add(s);
    }

    static GameObject Model(string sciezka, string nazwa, float x, float y, float z, float yaw, bool kolizja = true, float skala = 1f, bool podSufit = false)
    {
        var p = new Vector3(x,y,z);
        var o = R.Postaw(korzen, sciezka, "TOR DO KŁADÓW | " + nazwa, p, yaw, kolizja, skala, podSufit);
        if (!o) return null;
        var r = Quaternion.Euler(0f,yaw,0f);
        var f = r * Vector3.forward;
        if (sciezka == R.Sofa)
        {
            foreach (float dx in new[] {-.48f,.48f})
                Miejsce(p + r*new Vector3(dx,.43f,.10f), f, "SOFA");
        }
        else if (sciezka == R.Krzeslo || sciezka == R.Fotel || sciezka == R.FotelKoniak || sciezka == R.Puf)
        {
            float h = sciezka == R.Krzeslo ? .46f : sciezka == R.Puf ? .40f : .42f;
            Miejsce(p + Vector3.up*h + f*.05f,f,sciezka==R.Krzeslo ? "KRZESŁO" : sciezka==R.Puf ? "PUF" : "FOTEL");
        }
        else if (sciezka == R.ZestawOgrodowy)
        {
            foreach(float strona in new[]{-1f,1f})
                Miejsce(p + r*new Vector3(.72f*strona,.45f,0f),r*Vector3.right*(-strona),"OGRÓDEK");
        }
        return o;
    }

    /// <summary>A glass wall along z at x (its outside to +x when front) from z0 to z1, y0..y1: black mullions every mod, a
    /// head rail; the bays whose middle lies in (o0, o1) left open (no glass, no collider) up to oh.</summary>
    static void SzkloZ(BraxChampionsMeshBatch b, float x, float z0, float z1, float y0, float y1, float mod, float o0 = 0f, float o1 = 0f, float oh = 0f)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / mod)); float m = (z1 - z0) / n;
        for (int i = 0; i <= n; i++)
        {
            float z = z0 + i * m;
            b.BoxMinMax(T.czern, x - .09f, x + .05f, y0, y1, z - .04f, z + .04f);
        }
        for (int i = 0; i < n; i++)
        {
            float a = z0 + i * m + .04f, e = z0 + (i + 1) * m - .04f, mid = (a + e) * .5f;
            bool otwarte = mid > o0 && mid < o1;
            if (otwarte)
            {
                b.BoxMinMax(T.czern, x - .09f, x + .05f, y0 + oh, y0 + oh + .08f, a, e);
                if (y1 - (y0 + oh + .08f) > .05f) b.BoxMinMax(szkloKlubu, x - .02f, x + .02f, y0 + oh + .08f, y1, a, e);
                W.KolizjaMM((x - .06f) * K, (x + .06f) * K, (y0 + oh) * K, y1 * K, a * K, e * K);
            }
            else
            {
                b.BoxMinMax(szkloKlubu, x - .02f, x + .02f, y0, y1, a, e);
                W.KolizjaMM((x - .06f) * K, (x + .06f) * K, y0 * K, y1 * K, a * K, e * K);
            }
        }
        b.BoxMinMax(T.czern, x - .1f, x + .06f, y1, y1 + .08f, z0 - .04f, z1 + .04f);
    }

    /// <summary>A glass wall along x at z (x0..x1), as SzkloZ.</summary>
    static void SzkloX(BraxChampionsMeshBatch b, float z, float x0, float x1, float y0, float y1, float mod)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / mod)); float m = (x1 - x0) / n;
        for (int i = 0; i <= n; i++) b.BoxMinMax(T.czern, x0 + i * m - .04f, x0 + i * m + .04f, y0, y1, z - .05f, z + .09f);
        for (int i = 0; i < n; i++) b.BoxMinMax(szkloKlubu, x0 + i * m + .04f, x0 + (i + 1) * m - .04f, y0, y1, z - .02f, z + .02f);
        b.BoxMinMax(T.czern, x0 - .04f, x1 + .04f, y1, y1 + .08f, z - .06f, z + .1f);
        W.KolizjaMM(x0 * K, x1 * K, y0 * K, y1 * K, (z - .06f) * K, (z + .06f) * K);
    }

    /// <summary>Teak panelling on a wall's inside: panels mod wide with 16 mm shadow gaps on a black backing, a black plinth.
    /// wzdluzZ: the wall runs along z at x = plane (s +1: it faces +x); else it runs along x at z = plane (s: it faces +-z);
    /// u0..u1 along the wall.</summary>
    static void Boazeria(BraxChampionsMeshBatch b, bool wzdluzZ, float plane, float s, float u0, float u1, float y0, float y1, float mod = 1.2f)
    {
        void Pl(Material m, float d0, float d1, float a, float e, float ya, float yb)
        {
            float p0 = plane + s * d0, p1 = plane + s * d1; if (p0 > p1) { float t = p0; p0 = p1; p1 = t; }
            if (wzdluzZ) b.BoxMinMax(m, p0, p1, ya, yb, a, e); else b.BoxMinMax(m, a, e, ya, yb, p0, p1);
        }
        Pl(T.czern, 0f, .012f, u0, u1, y0, y1);
        Pl(T.czern, .012f, .044f, u0, u1, y0, y0 + .1f);
        int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / mod)); float w = (u1 - u0) / n;
        for (int i = 0; i < n; i++) Pl(teak, .012f, .03f, u0 + i * w + .008f, u0 + (i + 1) * w - .008f, y0 + .1f, y1);
    }

    /// <summary>The BRAXHORN mountain mark (the board's logo: two peaks) on a wall, its middle at c, facing yaw (0: +z, 90: +x),
    /// w wide.</summary>
    internal static void Znak(BraxChampionsMeshBatch b, Material m, Vector3 c, float yaw, float w)
    {
        var q = Quaternion.Euler(0f, yaw, 0f); float s = w, t = .05f * w / .9f + .02f;
        var pts = new[] { new Vector2(-.5f, 0f), new Vector2(-.17f, .34f), new Vector2(.0f, .16f), new Vector2(.14f, .3f), new Vector2(.5f, 0f) };
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector2 a = pts[i] * s, e = pts[i + 1] * s, d = e - a; float len = d.magnitude + t * .6f, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var mid = (a + e) * .5f;
            b.Box(m, c + q * new Vector3(mid.x, mid.y, 0f), new Vector3(len, t, .03f), q * Quaternion.Euler(0f, 0f, ang));
        }
    }

    /// <summary>A graphite planter: bark mulch and three ferns in it; roslina 1 / 2: a potted plant (0.84 m / 1.35 m) sunk in
    /// it to its rim instead (inside, where it is seen from near).</summary>
    static int donic;
    static void Donica(BraxChampionsMeshBatch b, float px, float py, float pz, float h = .6f, bool wnetrze = false, int roslina = 0)
    {
        float r = wnetrze ? .32f : .45f;
        b.BoxMinMax(panel, px - r, px + r, py, py + h, pz - r, pz + r);
        b.BoxMinMax(T.sciolka, px - r + .04f, px + r - .04f, py + h - .05f, py + h - .03f, pz - r + .04f, pz + r - .04f);
        b.BoxMinMax(T.czern, px - r - .01f, px + r + .01f, py + h - .02f, py + h + .01f, pz - r - .01f, pz - r + .04f);          // the rim, four laths
        b.BoxMinMax(T.czern, px - r - .01f, px + r + .01f, py + h - .02f, py + h + .01f, pz + r - .04f, pz + r + .01f);
        b.BoxMinMax(T.czern, px - r - .01f, px - r + .04f, py + h - .02f, py + h + .01f, pz - r + .04f, pz + r - .04f);
        b.BoxMinMax(T.czern, px + r - .04f, px + r + .01f, py + h - .02f, py + h + .01f, pz - r + .04f, pz + r - .04f);
        W.Kolizja(new Vector3(px, py + h * .5f, pz) * K, new Vector3(2f * r, h, 2f * r) * K, Quaternion.identity);
        if (roslina > 0)
        {
            // the plant's own pot (0.34 / 0.53 m tall) stands inside the planter, its rim just under the planter's
            float pot = roslina == 2 ? .53f : .34f;
            if (Model(roslina == 2 ? R.Roslina : R.RoslinaNiska, "roślina w donicy", px, py + h - pot - .02f, pz, 47f * donic, false)) Roslin++;
        }
        else
        {
            float s = wnetrze ? .75f : 1.05f;
            if (Model(R.Paproc(donic), "paproć w donicy", px, py + h - .04f, pz, 61f * donic, false, s * 1.25f)) Roslin++;
            if (Model(R.Paproc(donic + 1), "paproć w donicy", px - r * .42f, py + h - .04f, pz + r * .36f, 23f * donic, false, s * .8f)) Roslin++;
            if (Model(R.Paproc(donic + 2), "paproć w donicy", px + r * .4f, py + h - .04f, pz - r * .38f, 151f * donic, false, s * .7f)) Roslin++;
        }
        donic++;
    }

    /// <summary>The workshop's steel-and-oak shelving (2.35 x 2.31 x 0.72 m) at p, its front turned by yaw, a tool chest and two
    /// jerrycans on its 0.66 m shelf (measured from the model) - real pieces only (owner 30.11 08:14: nothing made of blobs).</summary>
    static void Regal(Vector3 p, float yaw, string nazwa)
    {
        if (!Model(R.Regal, nazwa, p.x, p.y, p.z, yaw)) return;
        var q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 L(float x, float y, float z) => p + q * new Vector3(x, y, z);
        var a = L(-.5f, .66f, 0f); var c = L(.45f, .66f, .05f); var d = L(.9f, .66f, -.05f);
        Model(R.SkrzynkaNarzedzi, nazwa + ": skrzynka", a.x, a.y, a.z, yaw, false);
        Model(R.Kanister, nazwa + ": kanister", c.x, c.y, c.z, yaw + 90f, false);
        Model(R.Kanister, nazwa + ": kanister", d.x, d.y, d.z, yaw + 80f, false);
    }

    /// <summary>A bay of vertical teak slats on a wall's outside (the board's timber accents): 8 cm slats 16 cm apart on a black
    /// backing. wzdluzZ: the wall runs along z at x = plane (s: its outside to +-x); else along x at z = plane.</summary>
    static void Lamele(BraxChampionsMeshBatch b, bool wzdluzZ, float plane, float s, float u0, float u1, float y0, float y1)
    {
        void Pl(Material m, float d0, float d1, float a, float e)
        {
            float p0 = plane + s * d0, p1 = plane + s * d1; if (p0 > p1) { float t = p0; p0 = p1; p1 = t; }
            if (wzdluzZ) b.BoxMinMax(m, p0, p1, y0, y1, a, e); else b.BoxMinMax(m, a, e, y0, y1, p0, p1);
        }
        Pl(T.czern, 0f, .02f, u0, u1);
        for (float u = u0 + .04f; u + .08f <= u1 - .03f; u += .16f) Pl(teak, .02f, .09f, u, u + .08f);
    }

    // ---------------------------------------------------------------- the gate
    public const float BramaX = -12f, BramaSwiatlo = 9.4f, BramaWys = 5.2f;
    /// <summary>The gate portal over the road, 4 m inside the fence (the board's black portal): two clad pillars with teak slats
    /// on their faces, a beam with the mark, BRAXHORN and QUAD PARK on both sides; 8.4 m clear between the pillars (the 6 m
    /// road and its kerbs), 5.2 m under the beam. Either side of it, on the city's side, mossy boulders and grass tufts on
    /// the ground (the board's landscaping).</summary>
    static void Brama(BraxChampionsMeshBatch b)
    {
        float zc = T.DrogaZ, py = T.Droga(BramaX, zc, out _), half = BramaSwiatlo * .5f, sx = .7f, sw = 1.5f, bh = 1.5f;
        foreach (float sg in new[] { -1f, 1f })
        {
            float z0 = sg > 0 ? zc + half : zc - half - sw, z1 = z0 + sw, gy = Mathf.Min(T.Grunt(BramaX, z0), T.Grunt(BramaX, z1)) - .4f;
            Mur(b, panel, BramaX - sx, BramaX + sx, gy, py + BramaWys, z0, z1);
            foreach (float fx in new[] { BramaX - sx - .05f, BramaX + sx })                                            // the slats on both faces
                for (float z = z0 + .15f; z < z1 - .2f; z += .16f) b.BoxMinMax(teak, fx, fx + .05f, py + .3f, py + BramaWys - .1f, z, z + .08f);
            // the landscaping: a rock garden at each pillar's foot, on the ground between it and the fence - three mossy
            // boulders close together, ferns in their gaps, a young pine behind them
            float zs = sg > 0 ? z1 : z0;                                                                              // the pillar's outer face
            int k = sg > 0 ? 0 : 3;
            foreach (var (dx, dz, sk) in new[] { (.3f, 1.2f, 1f), (1.9f, 1.9f, .8f), (-1.4f, 1.5f, .7f) })
            {
                float gx = BramaX + dx, gz = zs + sg * dz;
                if (Model(R.Glaz(k), "głaz przy bramie", gx, T.Grunt(gx, gz) - .14f * sk, gz, 53f * k + 20f, true, sk)) Glazow++;
                k++;
            }
            foreach (var (dx, dz, sk) in new[] { (1.2f, .7f, 1.2f), (-.6f, .5f, 1f), (2.9f, 1.2f, 1.1f), (.9f, 2.6f, 1.3f), (-2.2f, 2.3f, 1f), (-.3f, 2.5f, .9f), (2.6f, 2.9f, 1.2f) })
            {
                float fx = BramaX + dx, fz = zs + sg * dz;
                if (Model(R.Paproc(k++), "paproć przy bramie", fx, T.Grunt(fx, fz) - .03f, fz, 67f * k, false, sk)) Roslin++;
            }
            float tx = BramaX - .4f, tz = zs + sg * 3.6f;
            BraxChampionsLasKladow.Dodatkowe.Add(new BraxChampionsLasKladow.Drzewo { x = tx, z = tz, y = T.Grunt(tx, tz), karta = sg > 0 ? 6 : 7, skala = 1.6f, obrot = 40f * sg, odcien = .1f });
        }
        b.BoxMinMax(panel, BramaX - sx - .08f, BramaX + sx + .08f, py + BramaWys, py + BramaWys + bh, zc - half - sw - .08f, zc + half + sw + .08f);
        foreach (var (fx, yaw) in new[] { (BramaX + sx + .09f, 90f), (BramaX - sx - .09f, -90f) })
        {
            Znak(b, T.zloto, new Vector3(fx, py + BramaWys + .98f, zc), yaw, 1.1f);
            BraxChampionsLetters3D.Text(b, bialy, T.czern, "BRAXHORN", new Vector3(fx, py + BramaWys + .46f, zc), yaw, .4f, .04f, .22f, 0f);
            BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "QUAD PARK", new Vector3(fx, py + BramaWys + .14f, zc), yaw, .2f, .03f, .4f, 0f);
        }
    }

    // ---------------------------------------------------------------- the main hall (office)
    static void Hala(BraxChampionsMeshBatch b, float y)
    {
        float yf = y + Posadzka, yd = y + TH, ys = yd - .45f, yg = y + Szklo;
        b.BoxMinMax(terrazzo, BX0 + .2f, BX1 - .02f, y - .05f, yf, HZ0 + .02f, HZ1 - .2f);                           // the floor
        b.BoxMinMax(deski, BX0 + .2f, BX1 - .05f, ys - .03f, ys, HZ0 + .05f, HZ1 - .2f);                             // the timber ceiling
        // the roof slab (the terrace's deck on it), its graphite edge
        Mur(b, panel, BX0, BX1, yd - .4f, yd - .05f, HZ0, HZ1);
        // the front (east): glass to 3.1 m, the entrance on the aisle's axis, the graphite fascia over it with the name
        float d0 = DrzwiZ - DrzwiW * .5f, d1 = DrzwiZ + DrzwiW * .5f;
        SzkloZ(b, BX1 - .06f, HZ0 + .3f, d0, yf, yg, 2.1f);
        SzkloZ(b, BX1 - .06f, d1, HZ1 - .3f, yf, yg, 2.1f);
        b.BoxMinMax(T.czern, BX1 - .15f, BX1 - .01f, y + DrzwiH, yg + .08f, d0, d1);                                // the door's head
        W.KolizjaMM((BX1 - .15f) * K, BX1 * K, (y + DrzwiH) * K, yg * K, d0 * K, d1 * K);
        b.BoxMinMax(szkloKlubu, BX1 - .14f, BX1 - .11f, yf, y + DrzwiH, d0 - 1.1f, d0 + .1f);                       // the leaves slid open
        b.BoxMinMax(szkloKlubu, BX1 - .14f, BX1 - .11f, yf, y + DrzwiH, d1 - .1f, d1 + 1.1f);
        foreach (float zc in new[] { HZ0, HZ1 - .3f }) Mur(b, elewacja, BX1 - .3f, BX1, y, yg + .08f, zc, zc + .3f);   // the front's end piers
        b.BoxMinMax(panel, BX1 - .3f, BX1, yg + .08f, yd - .4f, HZ0, HZ1);                                          // the fascia
        // (14:08 "jedna bryła ... żadnych przedziałek"): the fascia and the roof's edge are divided - a black steel coping
        // on the roof's edge over the car park and the track, a shadow line under the fascia, joints every 2.1 m (the
        // glazing's module) down the fascia and the slab's edge
        b.BoxMinMax(T.czern, BX1 - .02f, BX1 + .04f, yd - .07f, yd + .02f, HZ0 - .04f, HZ1);
        b.BoxMinMax(T.czern, BX0, BX1 + .04f, yd - .07f, yd + .02f, HZ0 - .04f, HZ0 + .02f);
        b.BoxMinMax(T.czern, BX1 - .02f, BX1 + .02f, yg + .08f, yg + .12f, HZ0, HZ1);
        for (float z = HZ0 + .3f; z < HZ1 - .2f; z += 2.1f) b.BoxMinMax(T.czern, BX1 - .01f, BX1 + .015f, yg + .12f, yd - .07f, z - .012f, z + .012f);
        for (float x = BX0 + .3f; x < BX1 - .2f; x += 2.1f) b.BoxMinMax(T.czern, x - .012f, x + .012f, yd - .4f, yd - .07f, HZ0 - .015f, HZ0 + .01f);
        BraxChampionsLetters3D.Text(b, bialy, T.czern, "BRAXHORN", new Vector3(BX1 + .01f, yg + .24f, DrzwiZ), 90f, .42f, .04f, .22f, 0f);
        Znak(b, T.zloto, new Vector3(BX1 + .02f, yg + .74f, DrzwiZ), 90f, .8f);
        // the entrance canopy: a graphite box 2.4 m out, its timber soffit with four downlights; two planters either side of the door
        b.BoxMinMax(panel, BX1, BX1 + 2.4f, y + 2.68f, y + 2.88f, d0 - 1.2f, d1 + 1.2f);
        b.BoxMinMax(deski, BX1 + .05f, BX1 + 2.35f, y + 2.65f, y + 2.68f, d0 - 1.15f, d1 + 1.15f);
        // what it hangs on (owner 30.11 14:24: "ten daszek, na czym wisi ten daszek?"): a black steel frame round its edge,
        // fixed to the facade's steel on a wall plate, and two steel tie rods from the roof's edge down to its front
        // third - each with a plate on the fascia and a lug on the canopy
        b.BoxMinMax(T.czern, BX1, BX1 + 2.43f, y + 2.66f, y + 2.90f, d0 - 1.23f, d0 - 1.2f);
        b.BoxMinMax(T.czern, BX1, BX1 + 2.43f, y + 2.66f, y + 2.90f, d1 + 1.2f, d1 + 1.23f);
        b.BoxMinMax(T.czern, BX1 + 2.4f, BX1 + 2.43f, y + 2.66f, y + 2.90f, d0 - 1.23f, d1 + 1.23f);
        b.BoxMinMax(T.czern, BX1 - .01f, BX1 + .03f, y + 2.6f, y + 2.96f, d0 - 1.3f, d1 + 1.3f);                    // the wall plate
        foreach (float rz in new[] { d0 - 1.08f, d1 + 1.08f })                                            // (either side of the name on the fascia)
        {
            var gora = new Vector3(BX1 + .05f, yd - .22f, rz); var dol = new Vector3(BX1 + 1.75f, y + 2.93f, rz);
            b.Tube(T.czern, gora, dol, .022f, 10);
            b.BoxMinMax(T.czern, BX1, BX1 + .03f, yd - .32f, yd - .12f, rz - .08f, rz + .08f);                       // the plate on the fascia
            b.BoxMinMax(T.czern, BX1 + .02f, BX1 + .09f, yd - .26f, yd - .18f, rz - .02f, rz + .02f);
            b.BoxMinMax(T.czern, BX1 + 1.69f, BX1 + 1.81f, y + 2.88f, y + 2.90f, rz - .06f, rz + .06f);              // the lug on the canopy
            b.BoxMinMax(T.czern, BX1 + 1.72f, BX1 + 1.78f, y + 2.90f, y + 2.97f, rz - .015f, rz + .015f);
        }
        foreach (float dz in new[] { d0 - .5f, d0 + .7f, d1 - .7f, d1 + .5f })
        {
            b.Cylinder(T.czern, new Vector3(BX1 + 1.2f, y + 2.59f, dz), .07f, .06f, 14);                                // a downlight's black ring
            b.Cylinder(marmur, new Vector3(BX1 + 1.2f, y + 2.575f, dz), .05f, .015f, 14);                               // its opal lens
        }
        Donica(b, BX1 + .9f, y + .03f, d0 - 1.9f); Donica(b, BX1 + .9f, y + .03f, d1 + 1.9f);
        // the south end (to the start straight): glass too; the back (west) and the north wall: ribbed steel
        SzkloX(b, HZ0 + .06f, BX0 + .3f, BX1 - .3f, yf, yg, 2.07f);
        b.BoxMinMax(panel, BX0 + .3f, BX1 - .3f, yg + .08f, yd - .4f, HZ0, HZ0 + .3f);
        Mur(b, elewacja, BX0, BX0 + .3f, y, yd - .4f, HZ0, HZ1);
        Mur(b, elewacja, BX0 + .3f, BX1 - .3f, y, yd - .4f, HZ1 - .3f, HZ1);
        // inside: teak panelling on the back and the north walls
        Boazeria(b, true, BX0 + .3f, 1f, HZ0 + .3f, HZ1 - .3f, yf, ys - .03f);
        Boazeria(b, false, HZ1 - .3f, -1f, BX0 + .35f, BX1 - .3f, yf, ys - .03f);
        // the reception: a marble desk on a recessed black plinth, a teak top, two monitors; the brand wall behind it (teak
        // slats on black, BRAXHORN in white, the mark in gold), a tall plant at each of its ends
        float rx = -70.2f;
        b.BoxMinMax(T.czern, rx - .26f, rx + .26f, yf, yf + .1f, DrzwiZ - 2.36f, DrzwiZ + 2.36f);
        Mur(b, marmur, rx - .3f, rx + .3f, yf + .1f, yf + 1f, DrzwiZ - 2.4f, DrzwiZ + 2.4f);
        b.BoxMinMax(teak, rx - .42f, rx + .38f, yf + 1f, yf + 1.05f, DrzwiZ - 2.5f, DrzwiZ + 2.5f);
        foreach (float mz in new[] { -1.2f, 1.2f })
        {
            BraxKatalog.Monitor(kat, new Vector3(rx - .08f, yf + 1.05f, DrzwiZ + mz), Vector3.right, mz < 0f ? 0 : 1, 24f);
            BraxKatalog.KeyboardMouse(kat, new Vector3(rx + .20f, yf + 1.05f, DrzwiZ + mz), Vector3.right);
            pulpity.Add(new Vector3(rx+1.20f,yf,DrzwiZ+mz)*K);
        }
        if (Model(R.RoslinaMala, "recepcja: roślina na ladzie", rx + .05f, yf + 1.05f, DrzwiZ + 2.15f, 0f, false)) Roslin++;
        float wx = -72.6f;
        Mur(b, T.czern, wx - .12f, wx, yf, ys - .03f, DrzwiZ - 3.6f, DrzwiZ + 3.6f);
        for (float z = DrzwiZ - 3.55f; z < DrzwiZ + 3.5f; z += .14f) b.BoxMinMax(teak, wx, wx + .04f, yf, ys - .03f, z, z + .07f);
        BraxChampionsLetters3D.Text(b, bialy, T.czern, "BRAXHORN", new Vector3(wx + .05f, yf + 1.9f, DrzwiZ), 90f, .34f, .03f, .2f, 0f);
        Znak(b, T.zloto, new Vector3(wx + .06f, yf + 2.35f, DrzwiZ), 90f, .8f);
        Donica(b, wx + .35f, yf, DrzwiZ - 4.1f, .75f, true, 2); Donica(b, wx + .35f, yf, DrzwiZ + 4.1f, .75f, true, 2);
        // the lounge (the hall's north part, by the front glass): two leather sofas facing each other, two leather armchairs,
        // a stone coffee table, on a wool rug; side tables with small plants
        float lz = 955.6f, lx = -67.2f, yr = yf + .012f;
        b.BoxMinMax(dywan, lx - 2.7f, lx + 2.7f, yf, yr, lz - 2.3f, lz + 2.3f);
        if (Model(R.Sofa, "hala: sofa", lx, yr, lz + 1.6f, 180f)) Siedzisk += 2;
        if (Model(R.Sofa, "hala: sofa", lx, yr, lz - 1.6f, 0f)) Siedzisk += 2;
        if (Model(R.Fotel, "hala: fotel", lx - 2.1f, yr, lz, 90f)) Siedzisk++;
        if (Model(R.Fotel, "hala: fotel", lx + 2.1f, yr, lz, -90f)) Siedzisk++;
        Model(R.Stolik, "hala: stolik kawowy", lx, yr, lz, 90f);
        foreach (float sz in new[] { -1.7f, 1.7f })
        {
            Model(R.StolikBoczny, "hala: stolik boczny", lx - 2.15f, yr, lz + sz, 0f);
            if (Model(R.RoslinaMala, "hala: roślina na stoliku", lx - 2.15f, yr + .55f, lz + sz, 30f * sz, false)) Roslin++;
        }
        // by the south glass: three cognac lounge chairs facing the track, side tables between them
        foreach (float cx in new[] { -68.4f, -66.7f, -65f }) if (Model(R.FotelKoniak, "hala: fotel z widokiem na tor", cx, yf, HZ0 + 2.6f, 180f)) Siedzisk++;
        foreach (float cx in new[] { -67.55f, -65.85f }) Model(R.StolikBoczny, "hala: stolik boczny", cx, yf, HZ0 + 2.2f, 0f);
        // the south-west corner: a sideboard under a 55" screen on the panelled back wall
        Model(R.Kredens, "hala: kredens", BX0 + .66f, yf, HZ0 + 2f, 90f);
        BraxKatalog.Tv(kat, new Vector3(BX0 + .335f, yf + 1.65f, HZ0 + 2f), Vector3.right, 55f, 2, false, "TOR DO KŁADÓW | hala: ekran");
        if (Model(R.RoslinaMala, "hala: roślina na kredensie", BX0 + .66f, yf + .68f, HZ0 + 1.1f, 0f, false)) Roslin++;
        // the north-west part: the meeting table (a teak top on two black steel blade legs), six leather chairs
        float tx = -73.3f, tz = 955.6f;
        b.BoxMinMax(teak, tx - .5f, tx + .5f, yf + .71f, yf + .76f, tz - 1.3f, tz + 1.3f);
        foreach (float sz in new[] { -1f, 1f }) b.BoxMinMax(T.czern, tx - .4f, tx + .4f, yf, yf + .71f, tz + sz - .02f, tz + sz + .02f);
        W.KolizjaMM((tx - .5f) * K, (tx + .5f) * K, yf * K, (yf + .76f) * K, (tz - 1.3f) * K, (tz + 1.3f) * K);
        foreach (float sz in new[] { -.85f, 0f, .85f })
        {
            if (Model(R.Krzeslo, "hala: krzesło przy stole", tx - .82f, yf, tz + sz, 90f, false)) Siedzisk++;
            if (Model(R.Krzeslo, "hala: krzesło przy stole", tx + .82f, yf, tz + sz, -90f, false)) Siedzisk++;
        }
        BraxKatalog.Laptop(kat, new Vector3(tx - .1f, yf + .76f, tz + .5f), Vector3.left, 2);
        pulpity.Add(new Vector3(tx-1.4f,yf,tz+.5f)*K);
        // a waiting sofa by the north wall; plants in graphite planters at the glass corners and the door
        if (Model(R.Sofa, "hala: sofa pod ścianą", -67.4f, yf, HZ1 - .95f, 180f)) Siedzisk += 2;
        Donica(b, -64f, yf, HZ1 - .85f, .5f, true, 1); Donica(b, -70.2f, yf, HZ1 - .85f, .5f, true);
        Donica(b, -63.75f, yf, HZ0 + .85f, .5f, true); Donica(b, -63.75f, yf, d0 - .8f, .5f, true, 1); Donica(b, -63.75f, yf, d1 + .8f, .5f, true, 1);
        // two drawer cabinets on the north wall's west part; a wool runner from the door to the desk
        foreach (float kx in new[] { -74.7f, -73.3f }) Model(R.Komoda, "hala: komoda", kx, yf, HZ1 - .62f, 180f);
        b.BoxMinMax(chodnik, rx + 1.1f, BX1 - 1.2f, yf, yf + .012f, DrzwiZ - 1.6f, DrzwiZ + 1.6f);
        // the pendant lamps (over the desk, the lounge and the table) and the warm points
        foreach (var (px, pz) in new[] { (rx, DrzwiZ - 1.2f), (rx, DrzwiZ + 1.2f), (lx, lz), (tx, tz - .65f), (tx, tz + .65f) })
            Model(R.LampaWiszaca, "hala: lampa wisząca", px, ys - .03f, pz, 0f, false, 1f, true);
        foreach (float z in new[] { lz, DrzwiZ, HZ0 + 2.5f }) W.Lampa("TOR DO KŁADÓW | hala: lampa", new Vector3(-68.5f, ys - 1f, z) * K, 1.3f, 11f * K, new Color(1f, .9f, .76f));
        W.Lampa("TOR DO KŁADÓW | hala: lampa nad stołem", new Vector3(tx, ys - .9f, tz) * K, 1f, 7f * K, new Color(1f, .88f, .7f));
        W.Lampa("TOR DO KŁADÓW | wejście: lampa pod daszkiem", new Vector3(BX1 + 1.2f, y + 2.4f, DrzwiZ) * K, 1.1f, 7f * K, new Color(1f, .88f, .7f));
    }

    // ---------------------------------------------------------------- the VIP terrace on the hall's roof
    static void Taras(BraxChampionsMeshBatch b, float yd)
    {
        float xm = (BX0 + BX1) * .5f;
        b.Box(deski, new Vector3(xm, yd - .025f, (HZ0 + HZ1) * .5f), new Vector3(BX1 - BX0 - .04f, .05f, HZ1 - HZ0 - .04f), Quaternion.identity, false);
        // the glass balustrade (owner 30.11 14:08, of the terrace's rail: "To jest jedna bryła wielka, nic więcej ... żadnych
        // przedziałek"): not one slab of glass - black steel posts every 1.3 m on a black shoe rail, a pane of glass
        // between each two posts (clear of the posts, the shoe and the handrail), the teak handrail on the posts; all
        // round but the stairs' landing (the north edge's west 4 m)
        float hr = yd + Balustrada;
        void Odcinek(float x0, float x1, float z0, float z1, bool wzdluzX)
        {
            float u0 = wzdluzX ? x0 : z0, u1 = wzdluzX ? x1 : z1, c = wzdluzX ? (z0 + z1) * .5f : (x0 + x1) * .5f;
            int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.3f)); float m = (u1 - u0) / n;
            void P(Material mat, float a, float e, float ya, float yb, float half)
            {
                if (wzdluzX) b.BoxMinMax(mat, a, e, ya, yb, c - half, c + half); else b.BoxMinMax(mat, c - half, c + half, ya, yb, a, e);
            }
            P(T.czern, u0, u1, yd, yd + .07f, .035f);                                                        // the shoe rail
            for (int i = 0; i <= n; i++)
            {
                float u = Mathf.Clamp(u0 + i * m, u0 + .025f, u1 - .025f);
                P(T.czern, u - .025f, u + .025f, yd + .07f, hr - .05f, .025f);                                 // a post
            }
            for (int i = 0; i < n; i++) P(szklo, u0 + i * m + .045f, u0 + (i + 1) * m - .045f, yd + .10f, hr - .09f, .008f);   // a pane
            P(teak, u0, u1, hr - .05f, hr, .04f);                                                            // the handrail
            W.Kolizja(new Vector3((x0 + x1) * .5f, yd + Balustrada * .5f, (z0 + z1) * .5f) * K, new Vector3(Mathf.Max(x1 - x0, .1f), Balustrada, Mathf.Max(z1 - z0, .1f)) * K, Quaternion.identity);
        }
        Odcinek(BX0, BX1, HZ0, HZ0 + .08f, true);                                        // over the track
        Odcinek(BX1 - .08f, BX1, HZ0 + .08f, HZ1 - .12f, false);                                // over the car park
        Odcinek(BX0, BX0 + .08f, HZ0 + .08f, HZ1, false);                                // the back
        // (the north edge: the timber tower's wall east of the stairs' landing, the landing itself open)
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "VIP", new Vector3(BX1 + .01f, yd - .33f, HZ1 - 2.2f), 90f, .2f, .02f, .2f, 0f);
        // the pergola over the north half: a flat graphite roof 2.9 m over the deck on six slim columns, its soffit timber
        float pz0 = HZ0 + 11f, pz1 = HZ1 - .6f, px0 = BX0 + .5f, px1 = BX1 - .5f, yp = yd + 2.9f;
        b.BoxMinMax(panel, px0 - .3f, px1 + .3f, yp, yp + .28f, pz0 - .3f, pz1 + .3f);
        b.BoxMinMax(zwir, px0 - .2f, px1 + .2f, yp + .28f, yp + .3f, pz0 - .2f, pz1 + .2f);
        b.BoxMinMax(deski, px0 - .2f, px1 + .2f, yp - .04f, yp, pz0 - .2f, pz1 + .2f);
        foreach (float cx in new[] { px0, px1 })
            foreach (float cz in new[] { pz0, (pz0 + pz1) * .5f, pz1 })
            {
                b.BoxMinMax(T.czern, cx - .08f, cx + .08f, yd, yp - .04f, cz - .08f, cz + .08f);
                W.Kolizja(new Vector3(cx, yd + 1.45f, cz) * K, new Vector3(.16f, 2.9f, .16f) * K, Quaternion.identity);
            }
        // under it: two lounges - a leather sofa to the track, two leather armchairs facing each other, a stone coffee table
        foreach (float z in new[] { pz0 + 2.6f, pz1 - 2.4f })
        {
            if (Model(R.Sofa, "taras VIP: sofa", xm, yd, z + 1.35f, 180f)) Siedzisk += 2;
            if (Model(R.Fotel, "taras VIP: fotel", xm - 1.95f, yd, z - .4f, 90f)) Siedzisk++;
            if (Model(R.Fotel, "taras VIP: fotel", xm + 1.95f, yd, z - .4f, -90f)) Siedzisk++;
            Model(R.Stolik, "taras VIP: stolik", xm, yd, z - .4f, 90f);
        }
        // the open south half: a lounge, bar tables with stools along the glass over the track
        {
            float z = HZ0 + 6.2f;
            if (Model(R.Sofa, "taras VIP: sofa", xm - 1f, yd, z + 1.35f, 180f)) Siedzisk += 2;
            if (Model(R.FotelKoniak, "taras VIP: fotel", xm - 2.9f, yd, z - .4f, 90f)) Siedzisk++;
            if (Model(R.FotelKoniak, "taras VIP: fotel", xm + .9f, yd, z - .4f, -90f)) Siedzisk++;
            Model(R.StolikOkragly, "taras VIP: stolik", xm - 1f, yd, z - .45f, 0f);
            if (Model(R.ZestawOgrodowy, "taras VIP: stolik z krzesłami", xm + 4.4f, yd, z + .4f, 90f)) Siedzisk += 2;
        }
        foreach (float x in new[] { -74f, -71f, -68f, -65f })
        {
            float z = HZ0 + .8f;
            b.Cylinder(T.czern, new Vector3(x, yd, z), .26f, .03f, 20);
            b.Cylinder(T.czern, new Vector3(x, yd + .03f, z), .045f, 1.0f, 10);
            b.BoxMinMax(marmur, x - .35f, x + .35f, yd + 1.03f, yd + 1.06f, z - .35f, z + .35f);
            W.Kolizja(new Vector3(x, yd + .53f, z) * K, new Vector3(.7f, 1.06f, .7f) * K, Quaternion.identity);
            foreach (float sx in new[] { -.42f, .42f }) { R.HokerSkorzany(korzen, b, "TOR DO KŁADÓW | taras VIP: hoker", new Vector3(x + sx, yd, z + .68f)); Miejsce(new Vector3(x + sx, yd + .78f, z + .68f), Vector3.back,"HOKER"); Siedzisk++; }
        }
        // planters with grasses and ferns at the corners over the car park and the track
        Donica(b, BX1 - .7f, yd, HZ0 + 2.6f, .7f); Donica(b, BX1 - .7f, yd, HZ0 + 9.6f, .7f); Donica(b, BX0 + .7f, yd, HZ0 + 2.6f, .7f); Donica(b, BX0 + .7f, yd, HZ0 + 9.6f, .7f);
        W.Lampa("TOR DO KŁADÓW | taras VIP: lampa pod pergolą", new Vector3(xm, yp - .4f, (pz0 + pz1) * .5f) * K, 1.1f, 9f * K, new Color(1f, .88f, .7f));
    }

    // ---------------------------------------------------------------- the timber tower with the stairs to the terrace
    static void Wieza(BraxChampionsMeshBatch b, float y)
    {
        float yd = y + TH, yw = y + WH;
        // its roof and its back wall; the front: teak slats from 2.7 m up (the way in under them), slat piers either side
        Mur(b, panel, BX0, BX1 + .15f, yw - .25f, yw, WZ0, WZ1);
        Mur(b, elewacja, BX0, BX0 + .3f, y, yw - .25f, WZ0, WZ1);
        b.BoxMinMax(T.czern, BX1 - .1f, BX1 + .05f, y + 2.7f, yw - .25f, WZ0, WZ1);
        for (float z = WZ0 + .04f; z < WZ1 - .05f; z += .16f) b.BoxMinMax(teak, BX1 + .05f, BX1 + .13f, y + 2.7f, yw - .25f, z, z + .08f);
        foreach (float zc in new[] { WZ0, WZ1 - .2f })
        {
            Mur(b, T.czern, BX1 - .1f, BX1 + .05f, y, y + 2.7f, zc, zc + .2f);
            b.BoxMinMax(teak, BX1 + .05f, BX1 + .13f, y, y + 2.7f, zc + .02f, zc + .09f); b.BoxMinMax(teak, BX1 + .05f, BX1 + .13f, y, y + 2.7f, zc + .11f, zc + .18f);
        }
        // the hall's wall beside the stairs carries on up as the tower's south side over the terrace; the rental's side to the north
        Mur(b, elewacja, BX0 + 4f, BX1, yd, yw - .25f, WZ0 - .12f, WZ0);
        Mur(b, elewacja, BX0, BX1, y + RH, yw - .25f, WZ1, WZ1 + .12f);
        Mur(b, elewacja, BX0, RX0, y + RH - .35f, y + RH, WZ1, WZ1 + .12f);
        // the stairs: teak treads on two black stringers, rising west from x -64.5 to the landing; the walk up a ramp collider
        float dl = (Stopni - 1) * Bieg, xt = SchodyX1 - dl, z0 = WZ0 + .2f, z1 = WZ1 - .2f;
        for (int k = 0; k < Stopni - 1; k++)
        {
            float top = y + (k + 1) * Stopien, x1 = SchodyX1 - k * Bieg, x0 = x1 - Bieg;
            b.BoxMinMax(teak, x0, x1 + .02f, top - .05f, top, z0 + .08f, z1 - .08f);
        }
        var dol = new Vector3(SchodyX1, y, 0f); var gora = new Vector3(xt, yd, 0f); var kier = (gora - dol).normalized; float dlug = (gora - dol).magnitude;
        var obr = Quaternion.LookRotation(kier, Vector3.up);
        foreach (float sz in new[] { z0 + .04f, z1 - .04f })
        {
            b.Box(T.czern, new Vector3((SchodyX1 + xt) * .5f, (y + yd) * .5f - .12f, sz), new Vector3(.08f, .3f, dlug), obr);
            b.Tube(T.stal, new Vector3(SchodyX1, y + .95f, sz), new Vector3(xt, yd + .95f, sz), .025f, 8);
        }
        var srodekRampy = new Vector3((SchodyX1 + xt) * .5f, (y + yd) * .5f, (z0 + z1) * .5f) - obr * Vector3.up * .05f;
        W.Kolizja(srodekRampy * K, new Vector3(z1 - z0, .1f, dlug) * K, obr);
        // the landing at the terrace's level (its slab), open to the terrace on its south side
        Mur(b, panel, BX0 + .3f, xt, yd - .4f, yd - .05f, WZ0, WZ1);
        b.BoxMinMax(deski, BX0 + .3f, xt, yd - .05f, yd, WZ0, WZ1);
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "TARAS VIP", new Vector3(BX1 + .14f, y + 3.1f, (WZ0 + WZ1) * .5f), 90f, .2f, .02f, .16f, WZ1 - WZ0 - .5f);
        W.Lampa("TOR DO KŁADÓW | wieża: lampa nad schodami", new Vector3(-68f, yw - .8f, (WZ0 + WZ1) * .5f) * K, 1f, 7f * K, new Color(1f, .88f, .7f));
    }

    // ---------------------------------------------------------------- the rental
    static void Wypozyczalnia(BraxChampionsMeshBatch b, float y)
    {
        float yf = y + Posadzka, yr = y + RH, ys = yr - .4f, yg = y + 2.9f;
        b.BoxMinMax(terrazzo, RX0 + .2f, BX1 - .02f, y - .05f, yf, RZ0 + .12f, RZ1 - .2f);
        b.BoxMinMax(deski, RX0 + .2f, BX1 - .05f, ys - .03f, ys, RZ0 + .12f, RZ1 - .2f);
        Mur(b, panel, RX0, BX1, yr - .35f, yr, RZ0, RZ1);                                                            // the roof's edge
        b.BoxMinMax(zwir, RX0 + .15f, BX1 - .15f, yr, yr + .02f, RZ0 + .15f, RZ1 - .15f);                            // its ballast
        // the front: six glass bays, the two middle ones open (the quads' way out); the graphite fascia with the name
        float o0 = RZ0 + 2 * RModul, o1 = RZ0 + 4 * RModul;
        SzkloZ(b, BX1 - .06f, RZ0 + .12f, RZ0 + 6 * RModul - .12f, yf, yg, (6 * RModul - .24f) / 6f, o0, o1, 2.75f);
        b.BoxMinMax(panel, BX1 - .3f, BX1, yg + .08f, yr - .35f, RZ0 + .12f, RZ1 - .3f);
        Mur(b, elewacja, BX0, BX1, y, yr - .35f, RZ0, RZ0 + .12f);                                                   // the south wall (the stairs' side)
        BraxChampionsLetters3D.Text(b, bialy, T.czern, "WYPOŻYCZALNIA KŁADÓW", new Vector3(BX1 + .01f, yg + .22f, (RZ0 + RZ1) * .5f), 90f, .3f, .03f, .2f, RZ1 - RZ0 - 2f);
        // the back and the north wall: ribbed steel outside, teak panelling inside (the south wall too)
        Mur(b, elewacja, RX0, RX0 + .3f, y, yr - .35f, RZ0 + .12f, RZ1);
        Mur(b, elewacja, RX0 + .3f, BX1, y, yr - .35f, RZ1 - .3f, RZ1);
        Boazeria(b, true, RX0 + .3f, 1f, RZ0 + .12f, RZ1 - .3f, yf, ys - .03f, 1.3f);
        Boazeria(b, false, RZ1 - .3f, -1f, RX0 + .35f, BX1 - .1f, yf, ys - .03f);
        Boazeria(b, false, RZ0 + .12f, 1f, RX0 + .35f, BX1 - .1f, yf, ys - .03f);
        // (owner 30.11 08:14, the helmets and the jackets made in code: "Ja nie chcę takich rzeczy" - gone; real models only)
        float jz = RZ1 - .8f;
        foreach (float px in new[] { -72.6f, -66.6f }) if (Model(R.Puf, "wypożyczalnia: puf", px, yf, RZ1 - 4.6f, 90f)) Siedzisk++;
        // the counter (south part): marble on a black plinth, a teak top; a monitor and a laptop; a screen on the wall behind it
        float cz = RZ0 + 1.9f;
        b.BoxMinMax(T.czern, -72.96f, -68.54f, yf, yf + .1f, cz - .26f, cz + .26f);
        Mur(b, marmur, -73f, -68.5f, yf + .1f, yf + 1f, cz - .3f, cz + .3f);
        b.BoxMinMax(teak, -73.1f, -68.4f, yf + 1f, yf + 1.05f, cz - .38f, cz + .42f);
        BraxKatalog.Monitor(kat, new Vector3(-71.6f, yf + 1.05f, cz - .12f), Vector3.forward, 1, 24f);
        BraxKatalog.KeyboardMouse(kat, new Vector3(-71.6f,yf+1.05f,cz+.19f),Vector3.forward);
        BraxKatalog.Laptop(kat, new Vector3(-69.6f, yf + 1.05f, cz - .05f), Vector3.forward, 0);
        BraxKatalog.Tv(kat, new Vector3(-70.75f, yf + 2.05f, RZ0 + .155f), Vector3.forward, 50f, 4, false, "TOR DO KŁADÓW | wypożyczalnia: ekran");
        pulpity.Add(new Vector3(-71.6f,yf,cz+1.25f)*K);
        pulpity.Add(new Vector3(-69.6f,yf,cz+1.25f)*K);
        // a drawer cabinet by the north wall's east end, plants in the glass corners
        Model(R.Komoda, "wypożyczalnia: komoda", BX1 - 1.2f, yf, RZ1 - .62f, 180f);
        Donica(b, BX1 - .6f, yf, RZ0 + .75f, .5f, true, 1); Donica(b, RX0 + .85f, yf, RZ0 + .75f, .6f, true);
        // a rug with the two poufs in the room's north part, a sideboard by the back wall, a sofa by the north wall
        b.BoxMinMax(dywan, -72.4f, -66.8f, yf, yf + .012f, RZ1 - 6.1f, RZ1 - 3.1f);
        Model(R.Stolik, "wypożyczalnia: stolik", -69.6f, yf + .012f, RZ1 - 4.6f, 90f);
        Model(R.Kredens, "wypożyczalnia: kredens", RX0 + .66f, yf, RZ0 + 7f, 90f);
        if (Model(R.Sofa, "wypożyczalnia: sofa", -69.6f, yf, jz - .15f, 180f)) Siedzisk += 2;
        // the two quads in the open front (5, 6), on rubber mats
        for (int i = 0; i < 2; i++)
        {
            float zq = o0 + RModul * (.5f + i), xq = BX1 - 2.6f;
            b.BoxMinMax(guma, xq - 1.4f, xq + 1.5f, yf, yf + .012f, zq - 1f, zq + 1f);
            miejsca[4 + i] = new Vector3(xq, yf + .012f, zq);
        }
        foreach (float z in new[] { RZ0 + 4f, RZ1 - 4.5f })
        {
            Model(R.LampaWiszaca, "wypożyczalnia: lampa wisząca", -69f, ys - .03f, z, 0f, false, 1f, true);
            W.Lampa("TOR DO KŁADÓW | wypożyczalnia: lampa", new Vector3(-69f, ys - 1f, z) * K, 1.3f, 10f * K, new Color(1f, .9f, .76f));
        }
    }

    // ---------------------------------------------------------------- the garage
    static void Garaz(BraxChampionsMeshBatch b, float y)
    {
        float yf = y + Posadzka, yr = y + GH;
        Mur(b, panel, GX0, BX1 + .25f, yr - .35f, yr, GZ0, GZ1);                                                     // the roof, 25 cm over the doors
        b.BoxMinMax(zwir, GX0 + .15f, BX1 + .1f, yr, yr + .02f, GZ0 + .15f, GZ1 - .15f);                             // its ballast
        Mur(b, elewacja, GX0, GX0 + .3f, y, yr - .35f, GZ0, GZ1);                                                    // the back
        foreach (float zc in new[] { GZ0, GZ1 - .3f }) Mur(b, elewacja, GX0 + .3f, BX1 - .3f, y, yr - .35f, zc, zc + .3f);   // the ends
        b.BoxMinMax(guma, GX0 + .3f, BX1 - .02f, y - .05f, yf, GZ0 + .3f, GZ1 - .3f);
        b.BoxMinMax(panel, BX1 - .3f, BX1, y + BramaH + .45f, yr - .35f, GZ0, GZ1);                                  // the band over the doors
        for (int i = 0; i < 4; i++)
        {
            float z0 = GZ0 + i * GModul, zc = z0 + GModul * .5f, d0 = zc - BramaW * .5f, d1 = zc + BramaW * .5f;
            // the piers either side of the door; the wall between the bays (full height)
            if (i == 0) Mur(b, elewacja, BX1 - .3f, BX1, y, y + BramaH + .45f, z0, d0);
            float nastepny = i < 3 ? zc + GModul - BramaW * .5f : GZ1;
            Mur(b, elewacja, BX1 - .3f, BX1, y, y + BramaH + .45f, d1, nastepny);
            if (i < 3) Mur(b, elewacja, GX0 + .3f, BX1 - .3f, y, yr - .35f, z0 + GModul - .08f, z0 + GModul + .08f);
            // the shutter rolled up: its box over the opening, the guide rails, 30 cm of the slatted curtain showing under the box
            b.BoxMinMax(roleta, BX1 - .32f, BX1 - .02f, y + BramaH, y + BramaH + .45f, d0, d1);
            W.KolizjaMM((BX1 - .32f) * K, BX1 * K, (y + BramaH) * K, (y + BramaH + .45f) * K, d0 * K, d1 * K);
            foreach (float zr in new[] { d0, d1 - .06f }) b.BoxMinMax(T.stal, BX1 - .12f, BX1 - .04f, yf, y + BramaH, zr, zr + .06f);
            b.BoxMinMax(roleta, BX1 - .1f, BX1 - .07f, y + BramaH - .3f, y + BramaH, d0 + .06f, d1 - .06f);
            b.BoxMinMax(T.czern, BX1 - .11f, BX1 - .06f, y + BramaH - .34f, y + BramaH - .3f, d0 + .06f, d1 - .06f);    // its bottom lath
            BraxChampionsLetters3D.Text(b, T.zloto, T.czern, (i + 1).ToString(), new Vector3(BX1 + .01f, y + BramaH + .62f, zc), 90f, .3f, .03f, .14f, 0f);
            W.Lampa("TOR DO KŁADÓW | garaż: lampa boksu " + (i + 1), new Vector3(BX1 - 4f, yr - .8f, zc) * K, 1.1f, 7f * K, new Color(1f, .88f, .7f));
            // inside: the bay's number high on the back wall; steel-and-oak shelving (bays 1, 3) or a workbench with a tool
            // chest and a jerrycan (bays 2, 4)
            BraxChampionsLetters3D.Text(b, T.zloto, T.czern, (i + 1).ToString(), new Vector3(GX0 + .31f, yf + 2.85f, zc), 90f, .5f, .03f, .14f, 0f);
            if (i % 2 == 0) Regal(new Vector3(GX0 + .68f, yf, zc), 90f, "garaż: regał boksu " + (i + 1));
            else
            {
                float wx = GX0 + .65f;
                b.BoxMinMax(teak, wx - .33f, wx + .33f, yf + .86f, yf + .92f, zc - 1.1f, zc + 1.1f);
                foreach (float sz in new[] { -1.02f, 1.02f }) b.BoxMinMax(T.stal, wx - .3f, wx + .3f, yf, yf + .86f, zc + sz - .025f, zc + sz + .025f);
                b.BoxMinMax(T.stal, wx - .3f, wx + .3f, yf + .22f, yf + .25f, zc - 1f, zc + 1f);
                W.KolizjaMM((wx - .33f) * K, (wx + .33f) * K, yf * K, (yf + .92f) * K, (zc - 1.1f) * K, (zc + 1.1f) * K);
                Model(R.SkrzynkaNarzedzi, "garaż: skrzynka narzędziowa", wx, yf + .92f, zc - .4f, 90f, false);
                Model(R.Kanister, "garaż: kanister", wx + .1f, yf, zc + 1.45f, 60f, false);
            }
            miejsca[i] = new Vector3(BX1 - 3.4f, yf, zc);
        }
        // on the piers between the doors: a black wall lamp (a hooded fitting, its light down the wall), a steel bollard before each
        for (int i = 0; i <= 4; i++)
        {
            float z = Mathf.Clamp(GZ0 + i * GModul, GZ0 + .3f, GZ1 - .3f), x = BX1 + .6f;
            b.BoxMinMax(T.czern, BX1, BX1 + .14f, y + 2.35f, y + 2.6f, z - .09f, z + .09f);
            b.BoxMinMax(marmur, BX1 + .03f, BX1 + .11f, y + 2.335f, y + 2.35f, z - .06f, z + .06f);                  // its opal lens, facing down
            b.Cylinder(T.stal, new Vector3(x, y, z), .07f, .95f, 12);
            b.Cylinder(T.pomarancz, new Vector3(x, y + .7f, z), .075f, .12f, 12);
            W.Kolizja(new Vector3(x, y + .48f, z) * K, new Vector3(.16f, .95f, .16f) * K, Quaternion.identity);
        }
        foreach (float z in new[] { GZ0 + GModul, GZ0 + 3 * GModul }) W.Lampa("TOR DO KŁADÓW | garaż: kinkiet na filarze", new Vector3(BX1 + .5f, y + 2.2f, z) * K, .9f, 6f * K, new Color(1f, .86f, .66f));
        BraxChampionsLetters3D.Text(b, bialy, T.czern, "GARAŻ", new Vector3(BX1 + .26f, yr - .28f, (GZ0 + GZ1) * .5f), 90f, .2f, .02f, .3f, 0f);
    }

    // ---------------------------------------------------------------- the planting and the entrance's parasol
    /// <summary>The planting of a bed (x0..x1, z0..z1, its mulch at ym): ferns in two staggered rows `krok` apart (0.9-1.4 of
    /// their size), a mossy boulder every sixth place, a young pine (the forest's own cards) after every boulder.</summary>
    static void Sadzenie(float x0, float x1, float z0, float z1, float ym, int ziarno, float krok = 1.05f)
    {
        bool wzdluzZ = z1 - z0 >= x1 - x0;
        float len = wzdluzZ ? z1 - z0 : x1 - x0, szer = wzdluzZ ? x1 - x0 : z1 - z0;
        int n = Mathf.Max(1, Mathf.FloorToInt((len - .6f) / krok));
        for (int i = 0; i <= n; i++)
        {
            float u = .5f + (len - 1f) * i / n, v = szer * (i % 2 == 0 ? .3f : .7f);
            float px = wzdluzZ ? x0 + v : x0 + u, pz = wzdluzZ ? z0 + u : z0 + v;
            int k = i + ziarno;
            if (k % 6 == 3 && len > 4f)
            {
                float gx = wzdluzZ ? (x0 + x1) * .5f : px, gz = wzdluzZ ? pz : (z0 + z1) * .5f;
                if (Model(R.Glaz(k / 6 + ziarno), "głaz na rabacie", gx, ym - .1f, gz, 71f * k, true, Mathf.Clamp((szer - .1f) / 2.1f, .5f, 1f))) Glazow++;
                continue;
            }
            if (k % 6 == 4 && len > 4f)
            {
                BraxChampionsLasKladow.Dodatkowe.Add(new BraxChampionsLasKladow.Drzewo { x = px, z = pz, y = ym, karta = k % 2 == 0 ? 6 : 7, skala = 1.25f, obrot = 37f * k, odcien = .1f });
                Roslin++;
                continue;
            }
            if (Model(R.Paproc(k), "paproć na rabacie", px, ym - .03f, pz, 47f * k, false, .9f + .25f * (k % 3))) Roslin++;
        }
    }

    /// <summary>A planted bed x0..x1, z0..z1 on the paving at y: a granite kerb 12 cm, bark mulch, the planting.</summary>
    static void Rabata(BraxChampionsMeshBatch b, float x0, float x1, float z0, float z1, float y, int ziarno)
    {
        b.BoxMinMax(T.kraweznik, x0, x1, y - .02f, y + .12f, z0, z1);
        b.BoxMinMax(T.sciolka, x0 + .1f, x1 - .1f, y + .12f, y + .135f, z0 + .1f, z1 - .1f);
        W.KolizjaMM(x0 * K, x1 * K, y * K, (y + .14f) * K, z0 * K, z1 * K);
        Sadzenie(x0 + .1f, x1 - .1f, z0 + .1f, z1 - .1f, y + .135f, ziarno);
    }

    static void Zielen(BraxChampionsMeshBatch b, float y)
    {
        // the beds along the paving's car park edge: between the entrance's axis and the rental's open bays, and on to the garage
        float o0 = RZ0 + 2 * RModul, o1 = RZ0 + 4 * RModul;
        Rabata(b, RabataX0, RabataX1, DrzwiZ + 3.4f, o0 - .6f, y, 0);
        Rabata(b, RabataX0, RabataX1, o1 + .6f, GZ0 - .4f, y, 2);
        // the gap between the rental and the garage: a boulder and grasses
        Rabata(b, BX1 - 6.5f, BX1 - .2f, RZ1 + .2f, GZ0 - .2f, y - .03f, 4);
        // by the entrance, south of its axis: two bistro sets on the paving (the board's seats outside)
        float pz = HZ0 + 1.7f, px = (BX1 + PlacX1) * .5f;
        if (Model(R.ZestawOgrodowy, "ogródek: stolik z krzesłami", px - .2f, y, pz - 1.15f, 0f)) Siedzisk += 2;
        if (Model(R.ZestawOgrodowy, "ogródek: stolik z krzesłami", px + .2f, y, pz + 1.25f, 180f)) Siedzisk += 2;
        Donica(b, PlacX1 - .6f, y, HZ0 - .6f); Donica(b, PlacX1 - .6f, y, HZ0 + 4.2f);
    }
}
