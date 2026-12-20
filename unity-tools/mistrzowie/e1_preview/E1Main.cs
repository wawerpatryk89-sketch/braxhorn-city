// E1 "Centrum Rozrywki" preview without Unity (owner: "renderowane zdjęcia przed buildem"): the real foundation round the
// plot (roads Z-70 / Z70, sidewalks, the promenade, the beach, the sea) and the real E1 generator (BraxChampionsE1),
// dumped in nominal metres for ../hotel_sobczak_preview/geom2bin.py + render3d.js.
// usage: e1_preview <Foundation.json> [out.json]
using System;
using System.Globalization;
using System.IO;
using UnityEngine;

public static class E1Program
{
    static Material Mat(string role)
    {
        string T(string id, string slug, float tile) => id + "|" + slug + "|" + tile.ToString(CultureInfo.InvariantCulture);
        switch (role)
        {
            case "sand_dry": return new Material { name = T("fnd_sand_dry", "coast_sand_02", 15f), color = new Color(1.59f, 1.68f, 1.81f), textured = true, roughness = .9f };
            case "sand_wet": return new Material { name = T("fnd_sand_wet", "coast_sand_02", 15f), color = new Color(1.30f, 1.38f, 1.50f), textured = true, roughness = .6f };
            case "paving": case "plot_base": return new Material { name = T("fnd_paving", "concrete_pavement_02", 1.8f), textured = true, roughness = .8f };
            case "prom_paving": return new Material { name = T("fnd_prom_paving", "PavingStones126A", 4.5f), textured = true, roughness = .7f };
            case "asphalt": return new Material { name = T("fnd_asphalt", "clean_asphalt", 2.1f), textured = true, roughness = .85f };
            case "grass": return new Material { name = T("fnd_grass", "sparse_grass", 2f), color = new Color(1.16f, 1.64f, 1.79f), textured = true, roughness = .9f };
            case "cycle_lane": return new Material { name = T("fnd_cycle_lane", "clean_asphalt", 2f), color = new Color(.74f, .12f, .16f), textured = true, roughness = .8f };
            case "cycle_mark": return new Material { name = T("fnd_cycle_mark", "concrete_pavement_02", 1.8f), color = new Color(.96f, .96f, .91f), textured = true, roughness = .7f };
            case "sea": return new Material { name = "fnd_sea", color = new Color(.12f, .25f, .27f), roughness = .12f, metallic = .1f };
            default: return null;
        }
    }

    // Exercise the same Generate() as the production scene builder. Never loads Unity or the private casino.
    static void CheckE1()
    {
        var neighbour = new GameObject("T11 | kontrola sąsiedniego obiektu");
        float K=BraxClaudeOsiedle.K;
        for (int run=1;run<=2;run++)
        {
            Rec.Clear(); // release the last preview dump, keep the actual scene hierarchy
            BraxChampionsE1.Generate("out");
            var buildings=GameObject.Registry.FindAll(g=>g.transform.parent==null && g.name.StartsWith("E1 | CENTRUM ROZRYWKI"));
            if(buildings.Count!=1 || !neighbour) throw new Exception("Duplicate E1 or modified neighbour");
            var root=buildings[0];
            foreach (string prefix in new[]{"E1 shell | Fala 10 S10", "E1 shell | Fala 01B S01B",
                "E1 site | Fala 10C S10C", "E1 signs | mural", "E1 interior | Fala 01 Moduł",
                "E1 interior | Fala 01B But", "E1 interior | Fala 02 Stół", "E1 interior | Fala 04M S04M-0"})
                if(GameObject.Registry.FindAll(g=>g.transform.parent==root.transform &&
                   g.name.StartsWith(prefix, StringComparison.Ordinal) && g.GetComponentsInChildren<Renderer>(true).Length>0).Count!=1)
                    throw new Exception("Missing or duplicate scene partition "+prefix);
            T One<T>() where T:Component
            {
                var entries=root.GetComponentsInChildren<T>(true);
                if(entries.Length!=1)throw new Exception("Expected one "+typeof(T).Name+", found "+entries.Length);
                return entries[0];
            }
            var bowling=One<BraxChampionsKregle>();
            var pool=One<BraxChampionsBilard>();
            var vr=One<BraxChampionsE1Motion>();
            var ui=One<BraxChampionsE1Ekrany>();
            var lift=One<BraxWinda>();
            var doors=root.GetComponentsInChildren<BraxCityDoor>(true);
            int stools=0;
            foreach(var seat in root.GetComponentsInChildren<BraxSeat>(true))
                if(seat.label=="HOKER" && seat.transform.position.x>530*K)stools++;
            Console.WriteLine($"E1 {root.transform.position.x}/{root.transform.position.z} faul={bowling.faul.Length} ekrany={bowling.ekrany.Length} konsole={bowling.konsole.Length} pins={bowling.kregle.Length} ball={!!bowling.kula} tables={pool.stoly.Length} balls={pool.bile.Length} bandy={pool.bandy.Length} kij={!!pool.kij} vr={vr.stanowiska.Length} tab={ui.tablice.Length} arc={ui.automaty.Length} kios={ui.kioski.Length} hockey={ui.cymbergaj.Length} lift={lift.pietraNazwy.Length}");
            if((root.transform.position-new Vector3(530,0,-13)*K).magnitude>.002f ||
               bowling.faul.Length!=24 || bowling.ekrany.Length!=24 || bowling.konsole.Length!=24 ||
               bowling.kregle.Length!=240 || !bowling.kula || pool.stoly.Length!=18 || pool.bile.Length!=288 ||
               pool.bandy.Length!=180 || Array.FindAll(pool.bandy,b=>b.gameObject.name=="banda").Length!=108 || !pool.kij || vr.stanowiska.Length!=4 || ui.tablice.Length<3 ||
               ui.automaty.Length!=10 || ui.kioski.Length!=4 || ui.cymbergaj.Length!=4 ||
               lift.pietraNazwy.Length!=2 || doors.Length<16 || stools!=25)
                throw new Exception("Missing E1 equipment, stools="+stools+", doors="+doors.Length);
            int models=0,triangles=0;
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh=f.sharedMesh;
                if(!mesh || !mesh.name.StartsWith("E1_"))continue;
                if(mesh.vertices.Length>65000 || mesh.triangles.Length==0 || !f.GetComponent<MeshRenderer>().sharedMaterial)
                    throw new Exception("Invalid mesh "+mesh.name);
                triangles+=mesh.triangles.Length/3;
                models++;
            }
            if(models==0)throw new Exception("Missing Fala");
            Console.WriteLine("E1 run="+run+" roots=1 pins=240 balls=288 cushions=108 seatsVR=4 stools=25 doors="+doors.Length+
                " bays="+BraxChampionsE1.Bays+" renderers="+models+" triangles="+triangles);
        }

        // Rebuild in an isolated working directory with an invalid package.
        // The last working building and its neighbour must survive.
        var previous=GameObject.Registry.Find(g=>g.name.StartsWith("E1 | CENTRUM ROZRYWKI"));
        string cwd=Directory.GetCurrentDirectory();
        string tmp=Path.Combine(Path.GetTempPath(),"E1-"+Guid.NewGuid().ToString("N"));
        string path=Path.Combine(tmp,"unity-tools/mistrzowie/e1_blender/E1Fala.bytes");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path,new byte[]{1,2,3,4,5,6,7,8});
        try
        {
            Directory.SetCurrentDirectory(tmp);
            Rec.Clear(); // release the last preview dump, keep the actual scene hierarchy
            BraxChampionsE1.Generate("out");
            throw new Exception("Broken package accepted");
        }
        catch(InvalidDataException)
        {
            if(!previous || !neighbour || !GameObject.Registry.Contains(previous) ||
               GameObject.Registry.Exists(g=>g.name=="E1 • montaż"))
                throw new Exception("Unsafe recovery after invalid E1 import");
            Console.WriteLine("E1 failed import preserved previous root and neighbour");
        }
        finally
        {
            Directory.SetCurrentDirectory(cwd);
            Directory.Delete(tmp,true);
        }
    }


    public static void Main(string[] args)
    {
        Rec.Clear();
        if(args.Length==1 && args[0]=="--check-e1"){ CheckE1(); return; }
        var d = JsonUtility.FromJson<BraxChampionsFoundation.Foundation>(File.ReadAllText(args[0]));
        float K = BraxClaudeOsiedle.K;
        var root = new GameObject("BRAXHORN | MIASTO MISTRZOW | E1 + surroundings").transform;
        var mats = new System.Collections.Generic.Dictionary<string, Material>();
        int meshes = 0;
        foreach (var m in d.meshes)
        {
            // chunks round the plot: x 300..900 (index 01..02), z -500..250 (00..02)
            var parts = m.id.Split('_'); if (parts.Length < 3) continue;
            int xi = int.Parse(parts[0].Substring(1)), zi = int.Parse(parts[1].Substring(1));
            if (xi < 1 || xi > 2 || zi > 2) continue;
            if (!mats.TryGetValue(m.role, out var mat)) mats[m.role] = mat = Mat(m.role);
            if (mat == null) continue;
            var v = new Vector3[m.positions.Length / 3];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector3(m.positions[3 * i], m.positions[3 * i + 1], m.positions[3 * i + 2]);
            var mesh = new Mesh { name = m.id, vertices = v, triangles = m.triangles };
            var o = new GameObject("FOUNDATION " + m.id); o.transform.SetParent(root, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh; o.AddComponent<MeshRenderer>().sharedMaterial = mat; meshes++;
        }
        Console.WriteLine("FOUNDATION_MESHES " + meshes);
        BraxChampionsFoundation.Optional("promenada K1-K12", () => BraxChampionsPromenade.Build(root, d.promenade));
        BraxChampionsFoundation.Optional("promenada: kwatery palm, ławki, latarnie", () => BraxChampionsPromenadeFurniture.Build(root, d.palmBeds, d.furniture, d.dining));
        BraxChampionsFoundation.Optional("E1 centrum rozrywki", () => BraxChampionsE1.Generate("out"));
        var e1 = GameObject.Registry.Find(g => g.transform.parent == null && g.name.StartsWith("E1 | "));
        if (e1 != null) e1.transform.SetParent(root, true);
        Console.WriteLine("E1 doors=" + BraxChampionsE1.Doors + " bays=" + BraxChampionsE1.Bays + " pins=" + BraxChampionsE1.Pins + " tables=" + BraxChampionsE1.BilliardTables + " colliders=" + BraxChampionsE1.Colliders);
        MeshDump.Write(args.Length > 1 ? args[1] : "e1_geometry.json", root, K);
    }
}
