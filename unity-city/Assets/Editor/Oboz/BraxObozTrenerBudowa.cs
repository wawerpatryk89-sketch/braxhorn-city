using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// OBÓZ — TRENER w scenie obozu (właściciel 2.12.2026, 01:08 i 01:43): model i animacje z prywatnej paczki właściciela
// (unity-tools/oboz/owner_trainer_assets.py → Assets/Source/Prywatne/Oboz/{characters,animations}/trener/), nałożone
// potokiem obozu (BraxObozCharacters: Humanoid → klipy Legacy) z rozstawem ramion z pomiarów na siatce
// (unity-tools/oboz/animacje/naloz_mixamo: Idle 16°, pozostałe 12° — ręka w ciele 0,0 cm).
// TRENER JEST DODATKIEM: brak paczki albo błąd budowy = ostrzeżenie i obóz bez trenera, nigdy zatrzymany build.
public static class BraxObozTrenerBudowa
{
    const string Root = "Assets/Source/Prywatne/Oboz/";
    public const string ModelBezMimiki = Root + "characters/trener/tripo_convert_282e043e-6e24-4ac7-87ba-7ccd4fa0f7e1.fbx";
    // Paczka V4 (2.12.2026): ten sam trener z mimiką od GPT — kształty MouthOpen_V4 i Blink_V4, 7 części wnętrza ust.
    public const string ModelMimika = Root + "characters/trener/trener_mimika_v4.fbx";
    public static string Model { get { return File.Exists(ModelMimika) ? ModelMimika : ModelBezMimiki; } }
    // Kolory części wnętrza ust z GLB od GPT (baseColorFactor, liniowe), w kolejności materiałów: jama, dziąsło, zęby ×4, warga wewn.
    static readonly Color[] WnetrzeUst = {
        new Color(.0152f, .0048f, .0065f), new Color(.0976f, .0242f, .0262f), new Color(.6445f, .5520f, .4020f), new Color(.6105f, .5149f, .3763f),
        new Color(.5647f, .4678f, .3372f), new Color(.5029f, .3968f, .2961f), new Color(.1500f, .0307f, .0343f) };
    static readonly int[] WnetrzeTrojkaty = { 80, 80, 640, 1280, 1280, 3200, 80 };
    const string Tekstury = Root + "characters/trener/tekstury/trainer_character_3d_model_";
    const string Animacje = Root + "animations/trener/TrainerCamp_";
    public const float Wzrost = 1.80f;
    // Pierwszych osiem klipów ma raport rozstawu i przenikania rąk z 2.12.2026.
    // Walk i PunchDemo są oryginalnymi ujęciami V4 potrzebnymi do obchodu oraz
    // interwencji; wymagają oglądu na modelu. Starszy raport ich nie mierzył.
    public static readonly string[] Klipy = { "Idle", "Talk", "Talk2", "Point", "Point2", "Shout", "Wave", "Wave2", "Walk", "PunchDemo" };
    // Idle: spoczynek Rokoko Regular_Medium jak u całej dziesiątki (właściciel 18.12), instalowany przez
    // owner_trainer_assets.py obok klipów V4. Bez niego trener stoi na dotychczasowym Idle_fb2ab37c561a.
    static readonly string[] Pliki = { File.Exists(Animacje + "Idle_RokokoRegularMedium.fbx") ? "Idle_RokokoRegularMedium" : "Idle_fb2ab37c561a", "Talk_1253544b1844", "Talk2_a89bfa49f93e", "Point_3ff1aa0620cf",
        "Point2_4b4287b76924", "Shout_d22b71e5cfb9", "Wave_a461701d1ac0", "Wave2_95561882e402", "Walk_a87c79f90322", "PunchDemo_a5007f3098fb" };
    public static readonly float[] RozstawRamion = { 16f, 12f, 12f, 12f, 12f, 12f, 12f, 12f, 12f, 12f };
    // Miejsca trenera przy starcie gracza (metry obozu, przed mnożeniem przez K): pierwsze wolne od przeszkód.
    static readonly Vector2[] Miejsca = { new Vector2(4f, -15f), new Vector2(-4f, -15f), new Vector2(4f, -21f), new Vector2(-4f, -21f),
        new Vector2(6f, -18f), new Vector2(-6f, -18f) };

    public static bool Dostepny { get { return File.Exists(Model); } }

    static BraxObozCharacters.CharacterSpec Spec(bool idleZTalk, bool tylkoIdle)
    {
        var klipy = new List<BraxObozCharacters.ClipSpec>();
        for (int i = 0; i < Klipy.Length; i++)
        {
            if (tylkoIdle && i > 0) break;
            // Idle z paczki ma własny, inny szkielet (68 kości, „Retargeted Clip”); gdyby Unity go nie przyjęło,
            // trener stoi w pętli z klipu Talk.
            string plik = i == 0 && idleZTalk ? Pliki[1] : Pliki[i];
            string sciezka = Animacje + plik + ".fbx";
            if (!File.Exists(sciezka)) { if (i == 0) return null; BraxBuildQuality.Warn("OBOZ_TRENER brak klipu " + Klipy[i]); continue; }
            klipy.Add(new BraxObozCharacters.ClipSpec { name = Klipy[i], path = sciezka, loop = i == 0 || Klipy[i] == "Walk", inPlace = true,
                armSpace = i == 0 && idleZTalk ? RozstawRamion[1] : RozstawRamion[i] });
        }
        return new BraxObozCharacters.CharacterSpec
        {
            id = "trener", name = "Trener", role = "trener obozu", modelPath = Model,
            colorPath = Tekstury + "basecolor.png", normalPath = Tekstury + "normal.png",
            roughnessPath = Tekstury + "roughness.png", metallicPath = Tekstury + "metallic.png",
            realHeight = Wzrost, hasGloves = false, glovesVerified = true, sourceIssues = new string[0], clips = klipy.ToArray()
        };
    }

    // Nazwa kształtu po imporcie FBX bywa poprzedzona nazwą siatki („Trainer_V4.MouthOpen_V4”) — szukamy po końcówce.
    static int Ksztalt(Mesh m, string nazwa)
    {
        int i = m.GetBlendShapeIndex(nazwa);
        if (i >= 0) return i;
        for (int k = 0; k < m.blendShapeCount; k++) if (m.GetBlendShapeName(k).EndsWith(nazwa, StringComparison.Ordinal)) return k;
        return -1;
    }

    /// Mimika trenera z paczki V4: części wnętrza ust dostają własne kolory (CreateCached daje całej postaci materiał skóry),
    /// a skrypt ruchu twarzy — kształty MouthOpen_V4 (mówienie) i Blink_V4 (mruganie). Paczka bez mimiki = bez zmian.
    static void ZalozMimike(GameObject postac)
    {
        foreach (var smr in postac.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var m = smr.sharedMesh;
            if (!m) continue;
            int usta = Ksztalt(m, "MouthOpen_V4"), mrug = Ksztalt(m, "Blink_V4");
            if (usta < 0 && mrug < 0) continue;
            var mats = smr.sharedMaterials;
            if (m.subMeshCount > 1 && mats.Length > 0 && mats[0])
            {
                var shader = mats[0].shader;
                var nowe = new Material[m.subMeshCount];
                nowe[0] = mats[0];
                for (int s = 1; s < m.subMeshCount; s++)
                {
                    int tri = (int)(m.GetIndexCount(s) / 3);
                    int k = s - 1 < WnetrzeUst.Length && WnetrzeTrojkaty[s - 1] == tri ? s - 1 : tri >= 600 ? 2 : 0;
                    var mat = new Material(Shader.Find("Braxhorn/Oboz Postac Areny") ?? shader) { name = "Trener — wnętrze ust " + s + " (standard gry)" };
                    mat.SetColor("_Color", WnetrzeUst[k].gamma);
                    if (mat.HasProperty("_Gladkosc")) mat.SetFloat("_Gladkosc", 0f);
                    if (mat.HasProperty("_MetalMnoznik")) mat.SetFloat("_MetalMnoznik", 0f);
                    if (mat.HasProperty("_SilaNormalnych")) mat.SetFloat("_SilaNormalnych", 0f);
                    nowe[s] = mat;
                }
                smr.sharedMaterials = nowe;
            }
            var ruch = smr.gameObject.GetComponent<BraxObozTwarzRuch>();
            if (!ruch) ruch = smr.gameObject.AddComponent<BraxObozTwarzRuch>();
            ruch.skora = smr; ruch.kto = "TRENER"; ruch.usta = usta; ruch.mruganie = mrug; ruch.silaMowy = .85f;
            Debug.Log("BRAXHORN_OBOZ_TRENER mimika: MouthOpen_V4=" + usta + " Blink_V4=" + mrug + ", podsiatek " + m.subMeshCount);
            return;
        }
        BraxBuildQuality.Warn("OBOZ_TRENER bez mimiki — model bez kształtów MouthOpen_V4/Blink_V4 (paczka bez mimiki)");
    }

    /// <summary>Stawia trenera w scenie i podłącza go do gracza, worków, tarcz i ringów. Zwraca null, gdy trenera nie ma.</summary>
    public static BraxObozTrener Postaw(BraxObozSceneInfo info, BraxGymPlayer gracz, BraxObozWalka walka, float k)
    {
        if (!Dostepny)
        {
            BraxBuildQuality.Warn("OBOZ_TRENER_BRAK — brak paczki trenera w Assets/Source/Prywatne/Oboz/characters/trener; obóz bez trenera");
            return null;
        }
        GameObject postac = null; string wariant = "";
        string[] opisy = { "pełny zestaw klipów", "Idle z klipu Talk", "tylko Idle z klipu Talk" };
        for (int proba = 0; proba < 3 && !postac; proba++)
        {
            var spec = Spec(proba >= 1, proba == 2);
            if (spec == null) { BraxBuildQuality.Warn("OBOZ_TRENER brak klipu Idle (" + opisy[proba] + ")"); continue; }
            try { postac = BraxObozCharacters.CreateCached(spec, k, false, new[] { "Idle" }); wariant = opisy[proba]; }
            catch (Exception e) { BraxBuildQuality.Warn("OBOZ_TRENER próba „" + opisy[proba] + "” nieudana: " + e.Message); }
        }
        if (!postac) { BraxBuildQuality.Warn("OBOZ_TRENER_POMINIETY — nie udało się zbudować postaci; obóz bez trenera"); return null; }

        GameObject root = null;
        try
        {
            root = new GameObject("TRENER — obóz (model i animacje właściciela)"); root.transform.SetParent(info.transform, false); root.layer = 8;
            float wys = Wzrost * k, promien = .36f * k;
            Vector3 miejsce = Vector3.zero; bool wolne = false;
            Physics.SyncTransforms();
            foreach (var m in Miejsca)
            {
                var p = new Vector3(m.x, 0f, m.y) * k;
                RaycastHit grunt;
                if (!Physics.Raycast(p + Vector3.up * (3.2f * k), Vector3.down, out grunt, 7f * k, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
                p.y = grunt.point.y + .004f * k;
                if (Physics.CheckCapsule(p + Vector3.up * (promien + .12f * k), p + Vector3.up * (wys - promien), promien, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
                miejsce = p; wolne = true; break;
            }
            if (!wolne) throw new InvalidOperationException("brak wolnego miejsca dla trenera przy starcie (sprawdzono " + Miejsca.Length + ")");
            root.transform.position = miejsce;
            Vector3 doGracza = gracz.transform.position - miejsce; doGracza.y = 0f;
            if (doGracza.sqrMagnitude > .01f) root.transform.rotation = Quaternion.LookRotation(doGracza);
            postac.transform.SetParent(root.transform, false);   // lokalna skala i podniesienie stóp z BraxObozCharacters zostają
            var kapsula = root.AddComponent<CapsuleCollider>(); kapsula.height = wys; kapsula.radius = promien; kapsula.center = Vector3.up * wys * .5f;

            ZalozMimike(postac);
            var trener = root.AddComponent<BraxObozTrener>();
            trener.klipy = postac.GetComponent<Animation>(); trener.gracz = gracz; trener.walka = walka;
            trener.worki = info.bags.Where(b => b).Select(b => b.transform).ToArray();
            trener.ringi = info.GetComponentsInChildren<BraxObozMiejsceWalki>(true).Where(m => m).Select(m => m.transform).ToArray();
            var tarcze = info.GetComponentsInChildren<BraxObozTarcze>(true).FirstOrDefault(t => t);
            trener.saTarcze = tarcze; if (tarcze) { trener.punktTarcz = tarcze.punktBraxa; trener.punktNyxy = tarcze.punktNyxy; }
            trener.nyxa = info.GetComponentsInChildren<BraxObozNyxa>(true).FirstOrDefault(n => n);     // biega na polecenia trenera
            trener.twarz = postac.GetComponentInChildren<BraxObozTwarzRuch>(true);
            if (!trener.klipy || trener.klipy.GetClip("Idle") == null) throw new InvalidOperationException("postać trenera bez klipu Idle");
            int klipow = Klipy.Count(n => trener.klipy.GetClip(n) != null);
            Debug.Log("BRAXHORN_OBOZ_TRENER postawiony: " + wariant + ", klipów " + klipow + "/" + Klipy.Length + ", miejsce " +
                (miejsce / k).ToString("F1") + " m, worków " + trener.worki.Length + ", ringów " + trener.ringi.Length + ", tarcze " + trener.saTarcze +
                ". Wygląd i ruch NIEZWERYFIKOWANE w Unity i na telefonie.");
            return trener;
        }
        catch (Exception e)
        {
            if (root) Object.DestroyImmediate(root); else if (postac) Object.DestroyImmediate(postac);
            BraxBuildQuality.Warn("OBOZ_TRENER_POMINIETY " + e.Message);
            return null;
        }
    }
}
