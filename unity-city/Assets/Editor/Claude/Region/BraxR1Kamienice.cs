using System;
using System.Collections.Generic;
using UnityEngine;

// Bydgoszcz, plik rynek.bin. Poprawki w imporcie dotyczą materiałów i UV0.
// Położenia, indeksy, kolizje i drugie UV (okna, napisy, zabrudzenia) zostają z BYD2.
internal static class BraxR1Kamienice
{
    // W paleta.py _KOL0 przechowuje pierwotne barwy sRGB. Nagłówek rynek.bin
    // zawiera już średnie skanów wybrane przez _skan_elewacji, np. róż i ochra
    // mają ten sam kolor. Przywracamy wyłącznie kolory tynków kamienic.
    // test_r1_kamienice_12_12.py sprawdza każdy wpis względem źródłowej palety.
    static readonly Dictionary<string, Color32> Barwy = new Dictionary<string, Color32>(StringComparer.Ordinal)
    {
        { "k_bialy", new Color32(236, 232, 222, 255) },
        { "k_jasnozolty", new Color32(228, 212, 150, 255) },
        { "k_krem", new Color32(232, 220, 190, 255) },
        { "k_kremowy2", new Color32(226, 206, 160, 255) },
        { "k_losos", new Color32(226, 194, 180, 255) },
        { "k_niebieskoszary", new Color32(176, 186, 194, 255) },
        { "k_ochra", new Color32(206, 168, 104, 255) },
        { "k_piaskowy", new Color32(178, 166, 142, 255) },
        { "k_rozowy", new Color32(222, 172, 160, 255) },
        { "k_szarobez", new Color32(200, 178, 154, 255) },
        { "k_szarobez_dol", new Color32(186, 160, 133, 255) },
        { "k_szaroniebieski", new Color32(170, 182, 190, 255) },
        { "k_terakota", new Color32(196, 128, 96, 255) },
        { "k_wypelnienie", new Color32(214, 200, 172, 255) },
        { "k_zielony", new Color32(188, 202, 168, 255) },
        { "k_zolty", new Color32(222, 196, 120, 255) },
        { "pw_bez", new Color32(228, 206, 176, 255) },
        { "pw_bialy", new Color32(240, 236, 226, 255) },
        { "pw_fartuch", new Color32(150, 84, 62, 255) },
        { "pw_gzyms", new Color32(224, 220, 208, 255) },
        { "pw_kamien", new Color32(196, 190, 176, 255) },
        { "pw_komin", new Color32(168, 150, 132, 255) },
        { "pw_krem", new Color32(228, 218, 194, 255) },
        { "pw_krem7", new Color32(236, 222, 186, 255) },
        { "pw_niebieski", new Color32(176, 192, 210, 255) },
        { "pw_ochra", new Color32(208, 164, 96, 255) },
        { "pw_opaska_nieb", new Color32(128, 144, 166, 255) },
        { "pw_opaska_ochra", new Color32(200, 154, 82, 255) },
        { "pw_opaska_ziel", new Color32(168, 172, 118, 255) },
        { "pw_plycina_nieb", new Color32(150, 168, 196, 255) },
        { "pw_plycina_ziel", new Color32(190, 200, 150, 255) },
        { "pw_zolty", new Color32(206, 184, 122, 255) },
        { "pn_f2", new Color32(214, 152, 142, 255) },
        { "pn_f2_parter", new Color32(232, 222, 200, 255) },
        { "pn_f4", new Color32(212, 206, 168, 255) },
        { "pn_f6", new Color32(234, 222, 176, 255) },
        { "pn_f8", new Color32(232, 214, 200, 255) },
        { "pn_oficyna", new Color32(222, 214, 196, 255) },
        { "pn_sr1", new Color32(228, 224, 178, 255) },
        { "pn_sr1_orn", new Color32(242, 238, 214, 255) },
        { "pn_sr3", new Color32(236, 214, 160, 255) },
        { "pn_sr3_parter", new Color32(226, 208, 188, 255) },
        { "pn_sr5", new Color32(238, 218, 218, 255) },
        { "pn_sr5_parter", new Color32(198, 180, 160, 255) },
        { "pn_sr5_pas", new Color32(218, 168, 172, 255) },
        { "pn_sr7", new Color32(240, 240, 236, 255) },
        { "pl_bialy_got", new Color32(228, 226, 218, 255) },
        { "pl_bib", new Color32(222, 196, 136, 255) },
        { "pl_bib_cokol", new Color32(214, 198, 162, 255) },
        { "pl_krem7", new Color32(236, 226, 200, 255) },
        { "pl_krem_sf", new Color32(226, 216, 192, 255) },
        { "pl_krem_sf2", new Color32(212, 202, 180, 255) },
        { "pl_nieb", new Color32(184, 196, 206, 255) },
        { "pl_nieb_ciemna", new Color32(146, 158, 168, 255) },
        { "pl_roz_parter", new Color32(228, 210, 198, 255) },
        { "pl_rozowa", new Color32(232, 206, 200, 255) },
        { "pl_zaulek", new Color32(230, 206, 142, 255) },
        { "pl_zolta2", new Color32(226, 204, 140, 255) },
        { "pz_bez_n7", new Color32(224, 212, 196, 255) },
        { "pz_bialy_n3", new Color32(238, 232, 220, 255) },
        // Urząd. Ręczna korekta w paleta.py z 8.12 jest późniejsza od _KOL0.
        // Lico i opaski mają ten sam jasny tynk. Bonie i skrzydło są nieco ciemniejsze.
        { "pz_bialy_urz", new Color32(210, 208, 200, 255) },
        { "pz_krem", new Color32(210, 208, 200, 255) },
        { "pz_krem_bon", new Color32(199, 197, 189, 255) },
        { "pz_skrzydlo", new Color32(206, 205, 196, 255) },
        { "pz_krem_fuga", new Color32(168, 158, 136, 255) },
        { "pz_mieta_n5", new Color32(222, 232, 220, 255) },
        { "pz_n9", new Color32(230, 210, 164, 255) },
        { "pz_zolty_s2", new Color32(236, 214, 136, 255) },
        { "dl_31", new Color32(238, 236, 230, 255) },
        { "dl_32", new Color32(224, 210, 188, 255) },
        { "dl_32_parter", new Color32(110, 76, 58, 255) },
        { "dl_33", new Color32(192, 190, 186, 255) },
        { "dl_34", new Color32(184, 196, 118, 255) },
        { "dl_35", new Color32(234, 233, 230, 255) },
        { "dl_36", new Color32(234, 230, 220, 255) },
        { "dl_36_parter", new Color32(120, 44, 38, 255) },
        { "dl_37", new Color32(228, 224, 212, 255) },
        { "dl_38", new Color32(236, 232, 222, 255) },
        { "dl_39", new Color32(224, 220, 192, 255) },
        { "dl_40", new Color32(200, 112, 88, 255) },
        { "dl_41", new Color32(232, 212, 150, 255) },
        { "dl_42", new Color32(168, 140, 118, 255) },
        { "dl_43", new Color32(222, 150, 112, 255) },
        { "dl_43_cokol", new Color32(96, 62, 56, 255) },
        { "dl_45", new Color32(228, 218, 190, 255) },
        { "dl_47", new Color32(232, 224, 200, 255) },
        { "dl_49", new Color32(226, 210, 196, 255) },
        { "dl_51", new Color32(208, 198, 186, 255) },
        { "dl_52", new Color32(214, 218, 220, 255) },
        { "dl_52_parter", new Color32(150, 156, 162, 255) },
        { "dl_53", new Color32(200, 222, 204, 255) },
        { "dl_54", new Color32(196, 206, 214, 255) },
        { "dl_55", new Color32(222, 200, 186, 255) },
        { "dl_56", new Color32(232, 214, 196, 255) },
        { "dl_58", new Color32(176, 182, 160, 255) },
        { "dl_58_parter", new Color32(128, 140, 104, 255) },
        { "dl_60", new Color32(190, 186, 140, 255) },
        { "dl_62", new Color32(230, 214, 180, 255) },
        { "dl_68", new Color32(150, 142, 134, 255) },
        { "dl_p15_r", new Color32(214, 178, 170, 255) },
        { "mo_bialy_parter", new Color32(238, 236, 230, 255) },
        { "mo_czerw", new Color32(168, 92, 74, 255) },
        { "mo_krem", new Color32(232, 218, 184, 255) },
        { "mo_krem_bal", new Color32(230, 220, 194, 255) },
        { "mo_lody", new Color32(238, 238, 234, 255) },
        { "mo_ochra", new Color32(232, 206, 156, 255) },
        { "mo_ochra_orn", new Color32(212, 168, 116, 255) },
        { "mo_przejazd", new Color32(150, 60, 52, 255) },
        { "mo_rest", new Color32(234, 226, 206, 255) },
        { "mo_rest_orn", new Color32(244, 238, 224, 255) },
        { "mo_rest_parter", new Color32(204, 196, 182, 255) },
        { "mo_roz", new Color32(234, 194, 180, 255) },
        { "mo_roz_orn", new Color32(238, 226, 208, 255) },
        { "mo_tynk_b", new Color32(236, 233, 224, 255) },
        { "mo_zielona", new Color32(198, 202, 180, 255) },
        { "mo_zielona_orn", new Color32(228, 226, 206, 255) },
        { "pt_kolumna", new Color32(242, 240, 234, 255) },
        { "pt_nieb", new Color32(196, 208, 210, 255) },
        { "pt_nieb_ciemny", new Color32(150, 172, 178, 255) },
        { "pt_nieb_jasny", new Color32(224, 230, 230, 255) },
        { "pt_nieb_parter", new Color32(120, 156, 166, 255) },
        { "pt_roz", new Color32(236, 190, 182, 255) },
        { "pt_roz_orn", new Color32(244, 238, 232, 255) },
        { "pt_roz_parter", new Color32(222, 176, 168, 255) },
        { "pt_savoy", new Color32(236, 232, 222, 255) },
        { "pt_savoy_orn", new Color32(244, 242, 236, 255) },
        { "f4_bialy", new Color32(238, 236, 230, 255) },
        { "f4_orn", new Color32(246, 244, 240, 255) },
        { "f4_parter", new Color32(226, 222, 214, 255) },
        { "f6_krem", new Color32(238, 230, 210, 255) },
        { "f6_parter", new Color32(228, 222, 206, 255) },
        { "f8_orn", new Color32(236, 222, 186, 255) },
        { "f8_piask", new Color32(224, 198, 142, 255) },
        { "f10_orn", new Color32(222, 216, 202, 255) },
        { "f10_szary", new Color32(204, 196, 180, 255) },
        { "sp_apart", new Color32(228, 230, 230, 255) },
        { "sp_apart_parter", new Color32(214, 216, 216, 255) },
        { "sp_gzyms", new Color32(246, 242, 232, 255) },
        { "sp_krem3", new Color32(236, 222, 184, 255) },
        { "sp_krem7", new Color32(240, 232, 206, 255) },
        { "sp_parter3", new Color32(226, 208, 166, 255) },
        { "sp_parter7", new Color32(228, 216, 186, 255) },
        { "sp_szary17", new Color32(214, 216, 210, 255) },
        { "gb_cokol_pzu", new Color32(150, 152, 146, 255) },
        { "gb_dom_cokol", new Color32(242, 242, 238, 255) },
        { "gb_g25", new Color32(232, 218, 182, 255) },
        { "gb_mur_bialy", new Color32(236, 234, 226, 255) },
        { "gb_opaska_biala", new Color32(244, 244, 238, 255) },
        { "gb_pzu", new Color32(228, 230, 214, 255) },
        { "gb_teatr_bialy", new Color32(238, 238, 234, 255) },
        { "gb_teatr_opaska", new Color32(222, 222, 216, 255) },
        { "kub_sciana", new Color32(66, 68, 72, 255) },
        { "p5_tynk", new Color32(226, 208, 172, 255) },
    };

    internal static bool Kolor(string nazwa, out Color c)
    {
        bool znaleziono = Barwy.TryGetValue(nazwa, out var kolor);
        c = kolor;
        return znaleziono;
    }

    static readonly HashSet<string> Poziome = new HashSet<string>(StringComparer.Ordinal)
    {
        "papa", "deska_podbitka", "pl_granit_jasny", "pt_kamien", "opaska",
        "zwir", "f10_orn", "pz_kora", "latarnia_czarna", "pt_roz_orn",
        "obrobka", "pz_bez_n7", "mo_lodziarnia_sufit", "pz_plyta_czerw"
    };

    // W podcieniach Savoy, na dachach i gzymsach część poziomych ścian dostała
    // rzut XY. Stałe V rozciąga jeden rząd pikseli na całą głębokość powierzchni.
    internal static int NaprawUV(string grupa, string nazwa, Vector3[] v, Vector3[] n,
                                 Vector4[] styczne, Vector2[] uv, int[] indeksy)
    {
        if (grupa.StartsWith("teren", StringComparison.Ordinal) || !Poziome.Contains(nazwa)) return 0;
        bool Zapadniete(int i)
        {
            int a = indeksy[i], b = indeksy[i + 1], c = indeksy[i + 2];
            if (Mathf.Abs(n[a].y) < .999f || Mathf.Abs(n[b].y) < .999f || Mathf.Abs(n[c].y) < .999f) return false;
            if (uv[a].y != uv[b].y || uv[a].y != uv[c].y) return false;
            if (Mathf.Abs(v[a].y - v[b].y) > .0001f || Mathf.Abs(v[a].y - v[c].y) > .0001f) return false;
            return Mathf.Abs(Vector3.Cross(v[b] - v[a], v[c] - v[a]).y) > .000001f;
        }
        // Wierzchołek innej, poprawnie zmapowanej ściany nie może zostać zmieniony.
        var nowe = new List<int>();
        for (int i = 0; i < indeksy.Length; i += 3)
            if (Zapadniete(i)) nowe.Add(i);
        if (nowe.Count == 0) return 0;
        var chronione = new bool[v.Length];
        for (int i = 0; i < indeksy.Length; i += 3)
            if (!Zapadniete(i))
                chronione[indeksy[i]] = chronione[indeksy[i + 1]] = chronione[indeksy[i + 2]] = true;
        int zmiany = 0;
        foreach (int i in nowe)
        {
            if (chronione[indeksy[i]] || chronione[indeksy[i + 1]] || chronione[indeksy[i + 2]]) continue;
            for (int j = i; j < i + 3; j++)
            {
                int k = indeksy[j];
                uv[k] = new Vector2(v[k].x, v[k].z);
                styczne[k] = new Vector4(1f, 0f, 0f, n[k].y < 0f ? 1f : -1f);
            }
            zmiany++;
        }
        return zmiany;
    }
}
