// SPIS PRZED PRZEJŚCIEM NA URP: ile jest materiałów, na jakich shaderach stoją, które shadery trzeba napisać od nowa i co w kodzie działa tylko na starym systemie.
// Niczego nie zmienia. Wynik: BRAXHORN\pilot\urp_spis.txt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class BraxSpisURP
{
    [MenuItem("MIASTO MISTRZÓW/5. Policz materiały do URP", false, 5)]
    public static void Policz()
    {
        var zegar = System.Diagnostics.Stopwatch.StartNew(); var w = new StringBuilder(); string assets = Application.dataPath, projekt = Path.GetDirectoryName(assets);
        w.AppendLine("SPIS DO URP, Unity " + Application.unityVersion + ", " + DateTime.Now.ToString("dd.MM.yyyy HH:mm")); w.AppendLine("grafika: " + SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsMemorySize + " MB, przestrzeń " + PlayerSettings.colorSpace);

        // materiały: czytam sam tekst plików, żeby nie wczytywać tekstur
        var wzor = new Regex(@"m_Shader: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}))?", RegexOptions.Compiled); var grupy = new Dictionary<string, int>(); var przyklad = new Dictionary<string, string>(); int mat = 0;
        foreach (var p in Directory.EnumerateFiles(assets, "*.mat", SearchOption.AllDirectories))
        {
            mat++; string k = "?"; try { string t = File.ReadAllText(p); var m = wzor.Match(t); if (m.Success) { string g = m.Groups[2].Value, f = m.Groups[1].Value; if (g.StartsWith("0000000000000000")) { string tryb = Regex.Match(t, @"_Mode: (\S+)").Groups[1].Value; k = "WBUDOWANY " + f + " tryb " + tryb; } else k = AssetDatabase.GUIDToAssetPath(g); if (string.IsNullOrEmpty(k)) k = "BRAK SHADERA " + g; } } catch (Exception e) { k = "błąd " + e.GetType().Name; }
            grupy[k] = grupy.TryGetValue(k, out int n) ? n + 1 : 1; if (!przyklad.ContainsKey(k)) przyklad[k] = p.Substring(assets.Length + 1);
        }
        w.AppendLine().AppendLine("MATERIAŁY (.mat): " + mat); foreach (var g in grupy.OrderByDescending(x => x.Value)) w.AppendLine(g.Value + "\t" + g.Key + "\t(np. " + przyklad[g.Key] + ")");
        var modele = AssetDatabase.FindAssets("t:Model", new[] { "Assets" }); w.AppendLine().AppendLine("MODELE: " + modele.Length);

        // shadery w projekcie
        w.AppendLine().AppendLine("SHADERY W PROJEKCIE"); int sh = 0; foreach (var roz in new[] { "*.shader", "*.shadergraph", "*.surfshader" }) foreach (var p in Directory.EnumerateFiles(assets, roz, SearchOption.AllDirectories))
        {
            sh++; string t = ""; try { t = File.ReadAllText(p); } catch { } var c = new List<string>();
            if (t.Contains("#pragma surface")) c.Add("surface"); if (t.Contains("GrabPass")) c.Add("GrabPass"); if (t.Contains("ForwardBase")) c.Add("ForwardBase"); if (t.Contains("Deferred")) c.Add("Deferred"); if (t.Contains("UniversalPipeline")) c.Add("URP jest"); if (t.Contains("tessellate")) c.Add("teselacja"); if (t.Contains("_CameraDepthTexture")) c.Add("głębia"); if (Regex.IsMatch(t, "Shader\\s+\"Hidden/")) c.Add("ukryty");
            string rel = "Assets/" + p.Substring(assets.Length + 1).Replace('\\', '/'); grupy.TryGetValue(rel, out int uz); w.AppendLine(uz + " mat.\t" + rel + "\t" + t.Count(z => z == '\n') + " linii\t" + string.Join(", ", c));
        }
        w.AppendLine("razem shaderów: " + sh);

        // kod zależny od starego systemu
        w.AppendLine().AppendLine("KOD ZALEŻNY OD STAREGO SYSTEMU"); var szukaj = new[] { "OnRenderImage", "AddCommandBuffer", "GrabPass", "Shader.Find(", "OnPreRender", "OnPostRender", "OnWillRenderObject", "OnPreCull", "RenderWithShader", "SetReplacementShader", "Graphics.DrawMesh", "depthTextureMode", "PostProcessing", "_MetallicGlossMap", "_EMISSION", "\"_Color\"", "\"_MainTex\"", "\"_Glossiness\"", "material.color", "LightmapSettings", "ReflectionProbe", "Projector" };
        var ile = szukaj.ToDictionary(x => x, x => new List<string>()); int cs = 0; foreach (var p in Directory.EnumerateFiles(assets, "*.cs", SearchOption.AllDirectories)) { if (p.EndsWith("BraxSpisURP.cs")) continue; cs++; string t; try { t = File.ReadAllText(p); } catch { continue; } foreach (var s in szukaj) { int n = Regex.Matches(t, Regex.Escape(s)).Count; if (n > 0) ile[s].Add(p.Substring(assets.Length + 1) + " x" + n); } }
        w.AppendLine("plików .cs: " + cs); foreach (var s in szukaj) if (ile[s].Count > 0) w.AppendLine(s + "\t" + ile[s].Count + " plików: " + string.Join("; ", ile[s].Take(60)));

        w.AppendLine().AppendLine("SCENY: " + Directory.EnumerateFiles(assets, "*.unity", SearchOption.AllDirectories).Count() + ", PREFABY: " + Directory.EnumerateFiles(assets, "*.prefab", SearchOption.AllDirectories).Count() + ", TERENY: " + AssetDatabase.FindAssets("t:TerrainData", new[] { "Assets" }).Length);
        w.AppendLine("PAKIETY:"); w.AppendLine(File.ReadAllText(Path.Combine(projekt, "Packages/manifest.json")));
        long Rozmiar(string d) { long s = 0; try { foreach (var f in new DirectoryInfo(d).EnumerateFiles("*", SearchOption.AllDirectories)) s += f.Length; } catch { } return s; }
        w.AppendLine("Assets GB: " + (Rozmiar(assets) / 1e9).ToString("0.0") + ", Library GB: " + (Rozmiar(Path.Combine(projekt, "Library")) / 1e9).ToString("0.0")); foreach (var d in DriveInfo.GetDrives()) if (d.IsReady) w.AppendLine("dysk " + d.Name + " wolne GB: " + (d.AvailableFreeSpace / 1e9).ToString("0") + " z " + (d.TotalSize / 1e9).ToString("0"));
        w.AppendLine("czas spisu: " + zegar.Elapsed.TotalSeconds.ToString("0") + " s");
        string cel = Path.Combine(Path.GetDirectoryName(projekt), "pilot"); Directory.CreateDirectory(cel); File.WriteAllText(Path.Combine(cel, "urp_spis.txt"), w.ToString(), new UTF8Encoding(true)); Debug.Log("BRAX_URP spis gotowy: " + mat + " materiałów, " + sh + " shaderów, " + zegar.Elapsed.TotalSeconds.ToString("0") + " s");
    }
}
