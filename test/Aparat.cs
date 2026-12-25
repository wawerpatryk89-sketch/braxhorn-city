// PRZEGLĄD POSTACI I WALK (25.12.2026): zdjęcie każdej postaci z bliska, wysokość nad podłogą, przebieg walki klatka po klatce. Tylko kopia testowa, wydanie zostaje bez zmian.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.SceneManagement;
public static class BraxAparat
{
    internal static string kat; internal static void L(string s) => Debug.Log("BRAX_POMIAR " + s);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Wlacz() { kat = Environment.GetEnvironmentVariable("BRAX_APARAT_DIR"); if (string.IsNullOrEmpty(kat)) return; Directory.CreateDirectory(kat); var o = new GameObject("Aparat"); UnityEngine.Object.DontDestroyOnLoad(o); o.AddComponent<BraxAparatKlatki>(); L("włączony"); }
}
public sealed class BraxAparatKlatki : MonoBehaviour
{
    const float K = 2.33f / 1.8f; Camera kam; BraxGymPlayer g; RenderTexture rt; Texture2D tx; static void L(string s) => BraxAparat.L(s);
    void Zdjecie(string n, Vector3 p, Vector3 na, float fov = 34f) { try { kam.transform.position = p; kam.transform.LookAt(na); kam.fieldOfView = fov; kam.targetTexture = rt; kam.Render(); RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false); tx.Apply(); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(BraxAparat.kat, n + ".jpg"), tx.EncodeToJPG(82)); } catch (Exception e) { L("ZDJECIE " + n + " " + e.Message); } }
    // podłoga pod punktem, bez brył ludzi
    static float Podloga(Vector3 p, Transform bez) { float y = -9999f, best = 1e9f; foreach (var h in Physics.RaycastAll(p + Vector3.up * 1.2f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore)) { if (h.collider.GetComponentInParent<BraxOsoba>() || h.collider.GetComponentInParent<BraxGymPlayer>() || h.collider is CharacterController || h.transform.IsChildOf(bez)) continue; if (h.distance < best) { best = h.distance; y = h.point.y; } } return y; }
    static float DolCiala(BraxCialo c) { float m = 1e9f; foreach (var t in c.kosc.Take(22)) if (t) m = Mathf.Min(m, t.position.y); return m; }
    static string F(float x) => x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    IEnumerator Start()
    {
        while (!BraxChampionsObszary.Gotowe) yield return null; while (!g) { g = FindAnyObjectByType<BraxGymPlayer>(); yield return null; } while (!g.ready || !BraxZycie.Jest || BraxZycie.Jest.Gracz == null) yield return null; for (int i = 0; i < 60; i++) yield return null;
        var z = BraxZycie.Jest; L("miasto gotowe po " + F(Time.realtimeSinceStartup) + " osób " + z.osoby.Length); rt = new RenderTexture(720, 900, 24) { antiAliasing = 4 }; tx = new Texture2D(720, 900, TextureFormat.RGB24, false); var gl = g.view; foreach (var c in Camera.allCameras) if (c != gl) L("kamera " + c.name);
        kam = new GameObject("aparat kamera").AddComponent<Camera>(); kam.CopyFrom(gl); kam.enabled = false; int maska = gl.cullingMask; gl.cullingMask = 0; BraxChampionsNiebo.UstawZegar = 1300f; yield return null; yield return null;
        // 1. Brax: gdzie stoi, z czego jest zrobiony
        var pg = g.transform.position; L("BRAX korzeń y " + F(pg.y) + " podłoga " + F(Podloga(pg, g.transform)) + " skala " + F(g.transform.lossyScale.y) + " kontroler śr " + g.body.center.ToString("F2") + " wys " + F(g.body.height) + " skóra " + F(g.body.skinWidth) + " wizual " + g.visual.localPosition.ToString("F3") + " skala wiz " + F(g.visual.lossyScale.y));
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m) L("BRAX_MAT " + r.name + " wł " + r.enabled + " | " + m.name + " | " + m.shader.name + " | " + string.Join(", ", m.GetTexturePropertyNames().Where(q => m.GetTexture(q)).Select(q => q + "=" + m.GetTexture(q).name + " " + m.GetTexture(q).width)));
        foreach (int k in new[] { 0, 1, 2 }) { var d = Quaternion.Euler(0, k * 120 + 20, 0) * g.transform.forward; Zdjecie("00_brax_" + k, pg + d * 3.4f * K + Vector3.up * 1.5f * K, pg + Vector3.up * .95f * K); yield return null; }
        Zdjecie("00_brax_twarz", pg + g.transform.forward * 1.3f * K + Vector3.up * 1.75f * K, pg + Vector3.up * 1.62f * K, 30f);
        // 2. kto wisi nad podłogą albo pod nią, tam gdzie teraz jest
        int zle = 0, wid = 0; foreach (var o in z.osoby) { if (!o || o.stan == BraxOsoba.Stan.Ukryta || o.przejeta != null) continue; wid++; float po = Podloga(o.transform.position, o.transform), dy = o.transform.position.y - po; if ((po < -9000f) || Mathf.Abs(dy) > .25f) { zle++; L("WYSOKOSC " + o.id + " miejsce " + o.gdzie + "/" + o.co + " stan " + o.stan + " y " + F(o.transform.position.y) + " podłoga " + F(po) + " w planie " + (o.transform.position / K).ToString("F0")); } } L("WYSOKOSC razem poza domem " + wid + ", źle " + zle);
        foreach (var mm in z.miejsca) { int n = 0; float naj = 0; foreach (var p in mm.punkty) { float po = Podloga(p, transform); if (!(po < -9000f) && Mathf.Abs(p.y - po) > .3f) { n++; naj = Mathf.Max(naj, Mathf.Abs(p.y - po)); } } if (n > 0) L("PUNKTY " + mm.nazwa + " " + n + "/" + mm.punkty.Length + " najwięcej " + F(naj) + " w planie " + (mm.srodek / K).ToString("F0")); }
        // 3. każda postać z bliska: stoi i idzie
        var tlo = pg + g.transform.forward * 5f * K; if (BraxZycie.NaSiatce(tlo, 8f, out var ws)) tlo = ws; int nr = 0; var modele = new HashSet<string>(); var patrz = -Vector3.ProjectOnPlane(g.transform.forward, Vector3.up).normalized;
        foreach (var o in z.osoby)
        {
            if (!o) continue; foreach (var c in o.ciala.Where(q => q).ToArray())
            {
                if (!modele.Add(c.model + "|" + c.name)) continue; var par = c.transform.parent; bool akt = c.gameObject.activeSelf; o.enabled = false; o.Przejmij("aparat"); bool oa = o.gameObject.activeSelf; o.gameObject.SetActive(true); var bylo = c.transform.localPosition; var kat0 = c.transform.localRotation; foreach (var q in o.ciala) if (q) q.gameObject.SetActive(q == c); c.transform.SetPositionAndRotation(tlo, Quaternion.LookRotation(patrz));
                for (int v = 0; v < 2; v++) { try { c.Graj(v == 0 ? "Stoi" : o.chod, 0f, 1f, true, .3f); c.dokladnosc = 2; for (int i = 0; i < 3; i++) c.Krok(.12f); } catch (Exception e) { L("POSTAC błąd " + o.id + " " + e.Message); } float w = o.wzrost * K; Zdjecie("p" + nr.ToString("000") + (v == 0 ? "a_" : "b_") + o.id, tlo + Quaternion.Euler(0, v == 0 ? 18 : 62, 0) * patrz * w * 1.85f + Vector3.up * w * .62f, tlo + Vector3.up * w * .5f, 38f); }
                L("POSTAC " + nr + " " + o.id + " model " + c.model + " " + o.rola + " własnych ruchów " + (BraxRuchy.Wlasny(c.model, "Stoi") ? "tak" : "nie") + " skala " + F(c.Skala) + " wzrost " + F(o.wzrost) + " dół " + F(DolCiala(c) - tlo.y) + " biodra " + F(c.biodraY)); nr++;
                c.transform.localPosition = bylo; c.transform.localRotation = kat0; c.gameObject.SetActive(akt); o.enabled = true; try { o.Oddaj(); } catch (Exception) { } if (nr % 6 == 0) yield return null;
            }
        }
        // 4. walki: ulica, szkółka, klatka. Gracz bije cały czas; zapis wysokości korzenia, bioder, stóp i podłogi
        rt.Release(); rt = new RenderTexture(960, 640, 24) { antiAliasing = 4 }; tx = new Texture2D(960, 640, TextureFormat.RGB24, false); foreach (var mm in z.miejsca) L("MIEJSCE " + mm.nazwa + " " + mm.rodzaj + " " + (mm.srodek / K).ToString("F0") + " " + mm.opis);
        var gdzieW = new List<string> { "TU" }; foreach (var n in new[] { "SZKOLKA", "SZKOLA_MMA", "MMA", "BOKS", "FITNESS", "ARENA2" }) { var m = z.miejsca.FirstOrDefault(q => q.nazwa.StartsWith(n)); if (m != null && m.punkty.Length > 0) gdzieW.Add(m.nazwa); }
        foreach (var gn in gdzieW.Take(4))
        {
            var m = z.M(gn); Vector3 cel = m == null ? pg : m.punkty[0]; g.body.enabled = false; g.transform.position = cel + Vector3.up * .1f; g.body.enabled = true; float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 25f) yield return null;
            BraxOsoba prz = null; float bd = 1e9f; foreach (var o in z.osoby) if (o && o.przejeta == null && o.ciala.Length > 0 && o.rola != "policja") { float d = (o.transform.position - g.transform.position).sqrMagnitude; if (d < bd) { bd = d; prz = o; } } if (!prz) { L("WALKA brak przeciwnika " + gn); continue; }
            var pp = g.transform.position + g.transform.forward * 1.6f * K; if (bd > 30f) prz.Przestaw(pp); L("WALKA " + gn + " z " + prz.id + " widoczna " + prz.Widoczna + " odl " + F(Mathf.Sqrt(bd))); yield return null; yield return null;
            BraxWalkaMM.Walka w = null; try { w = BraxWalkaMM.Jest.Zacznij("TEST", new BraxOsoba[0], new[] { prz }, true, prz.transform.position, 0f, null, true); } catch (Exception e) { L("WALKA błąd " + e); continue; }
            float od = Time.time, nast = 0f; int zd = 0; while (w.trwa && Time.time - od < 22f)
            {
                BraxWalkaMM.Jest.Wejscie(new Vector2(0, .4f), Time.frameCount % 24 == 0, Time.frameCount % 90 == 0, false, false);
                if (Time.time >= nast) { nast = Time.time + .8f; foreach (var q in w.z) { float po = Podloga(q.P, q.T); L("W " + gn + " " + F(Time.time - od) + " " + q.Imie + " " + q.f + " ruch " + (q.c ? q.c.Nazwa : "-") + " korzeń " + F(q.P.y - po) + " biodra " + F((q.c ? q.c.Biodra.y : 0) - po) + " najniższa kość " + F((q.c ? DolCiala(q.c) : 0) - po) + " hp " + F(q.hp) + " odl " + F(w.z.Count > 1 ? Vector3.Distance(w.z[0].P, w.z[1].P) : 0) + (q.g ? " uziem " + q.g.body.isGrounded + " wł " + q.g.body.enabled + " wizual " + F(q.g.visual.position.y - po) : "")); } if (zd < 14) { var sr = (w.z[0].P + w.z[1].P) * .5f; var bok = Vector3.Cross(Vector3.up, (w.z[1].P - w.z[0].P).normalized); if (bok.sqrMagnitude < .1f) bok = Vector3.right; Zdjecie("w_" + gn + "_" + zd.ToString("00"), sr + bok * 4.6f * K + Vector3.up * 1.5f * K, sr + Vector3.up * .8f * K, 40f); zd++; } }
                yield return null;
            }
            L("WALKA koniec " + gn + " trwa " + w.trwa); if (w.trwa) BraxWalkaMM.Jest.Przerwij(w, 0); t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 6f) yield return null; float pk = Podloga(g.transform.position, g.transform); L("PO WALCE Brax korzeń nad podłogą " + F(g.transform.position.y - pk)); Zdjecie("w_" + gn + "_po", g.transform.position + g.transform.forward * 3.4f * K + Vector3.up * 1.4f * K, g.transform.position + Vector3.up * .9f * K);
        }
        L("KONIEC"); File.WriteAllText(Path.Combine(BraxAparat.kat, "koniec.txt"), "ok"); Application.Quit();
    }
}
