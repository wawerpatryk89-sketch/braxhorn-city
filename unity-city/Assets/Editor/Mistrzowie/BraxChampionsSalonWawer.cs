using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using W = BraxWnetrzaKit;
using Obj = UnityEngine.Object;

public static partial class BraxChampionsKasynoSprzet
{
    const string SalonSource = "Assets/Source/Mistrzowie/CasinoT11/Salon/";
    static void SalonWidok(Transform t, float relativeHeight)
    {
        var renderers=t.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length==0 || t.GetComponentInChildren<LODGroup>(true)) return;
        var lod=t.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(relativeHeight, renderers) });
        lod.RecalculateBounds();
    }
    public static void SalonNaglosnienie(Transform sala)
    {
        const string path = SalonSource + "Black_Seventeen_Loop.ogg";
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (!importer) throw new FileNotFoundException(path);
        var opt = importer.defaultSampleSettings;
        opt.loadType = AudioClipLoadType.Streaming; opt.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        opt.compressionFormat = AudioCompressionFormat.Vorbis; opt.quality = .74f; opt.preloadAudioData = false;
        importer.defaultSampleSettings = opt; importer.forceToMono = false; importer.loadInBackground = true;
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (!clip || clip.channels != 2 || clip.frequency != 44100 || Mathf.Abs(clip.samples - 6858652) > 1024)
            throw new InvalidDataException("T11 | Black Seventeen | import audio");
        var kit = PrivateShowInstance(sala, PrivateShowAudioFile);
        if (!kit) throw new FileNotFoundException(PrivateShowAudioFile);
        Transform[] speakers = new Transform[4];
        try
        {
            for (int i = 0; i < 4; i++)
            {
                string group = i % 2 == 0 ? "01_Tower_L" : "02_Tower_R";
                Transform original = PrivateShowNamed(kit.transform, group);
                if (!original) throw new InvalidDataException(group);
                var mount = speakers[i] = new GameObject("T11 | " + group + " | " + i).transform;
                mount.SetParent(sala, false);
                var model = Obj.Instantiate(original, mount, true);
                var bb = PrivateOwnerBounds(mount, model.gameObject);
                model.localPosition -= bb.center;
                var cone = PrivateShowNamed(model, group + "__Carbon_cone");
                if (!cone || bb.size.y < .99f || bb.size.y > 1.3f) throw new InvalidDataException("T11 | wymiary kolumny " + group);
                Vector3 front = PrivateOwnerBounds(mount, cone.gameObject).center; front.y = 0;
                if (front.sqrMagnitude < .001f) throw new InvalidDataException("T11 | oś kolumny");
                var rs = model.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var r in rs) {
                    if (!r.sharedMaterial) throw new InvalidDataException("T11 | materiał " + group);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Obj.DestroyImmediate(c);
                int sx = i % 2 == 0 ? -1 : 1, sz = i < 2 ? -1 : 1;
                Vector3 pos = new Vector3(sx * 37.27f, 4.35f, sz * 27.05f);
                mount.localPosition = pos;
                mount.localRotation = Quaternion.LookRotation(new Vector3(0,1.6f,0) - pos) * Quaternion.Inverse(Quaternion.LookRotation(front));
                SalonWidok(mount,.013f);
                // Mocowanie do pełnego kamiennego narożnika. Kolumna pozostaje oryginalnym modelem GLB.
                var trim = new BraxChampionsMeshBatch();
                trim.Tube(stal, pos, new Vector3(sx * 37.92f, pos.y, pos.z), .037f, 10);
                trim.RoundedBox(stal, new Vector3(sx * 37.66f,pos.y,pos.z), new Vector3(.07f,.36f,.19f), .015f,2);
                trim.Build(sala,"T11 uchwyt kolumny " + i,Out + "/Meshes",false,1f);
            }
        }
        catch { foreach (var t in speakers) if (t) Obj.DestroyImmediate(t.gameObject); throw; }
        finally { Obj.DestroyImmediate(kit); }
        var audio = sala.gameObject.AddComponent<BraxChampionsSalonMuzyka>();
        audio.kolumny = speakers; audio.utwor = clip; audio.poziom = .16f;
    }
    public static void SalonLoze(Transform g, float y)
    {
        // Rotunda i przeciwległe strony sali. Otwarta oś między wejściem a ruletką.
        foreach (int s in new[] { -1,1 })
        {
            foreach (var spot in new[] {
                new Vector3(s*8.7f,y,-28.75f), new Vector3(s*34.8f,y,-8.2f),
                new Vector3(s*34.8f,y,6.8f) })
            {
                float yaw = -90*s;
                var rot = Quaternion.Euler(0,yaw,0);
                if (!PrivateModel(g,"sofa_burgundy_gold","SOFA WAWER",spot,yaw,2.85f,out var sofa))
                    throw new InvalidDataException("T11 | sofa_burgundy_gold");
                sofa.name = "T11 | loża gości";
                foreach (float x in new[] { -.78f,0f,.78f })
                    W.Siedzisko(spot + rot * new Vector3(x,.46f,.12f), rot * Vector3.forward,"LOŻA KASYNA");
                if (!PrivateModel(g,"WAWER_Marble_Table","STOLIK WAWER",spot + rot * new Vector3(0f,Mathf.Abs(spot.x)>30f ? .004f : 0f,1.63f + .20f / (2.33f / 1.80f)),yaw,1.25f,out var table))
                    throw new InvalidDataException("T11 | WAWER_Marble_Table");
                SalonWidok(sofa.transform,.028f);
                SalonWidok(table.transform,.028f);
                table.name = "T11 | stolik gości";
            }
        }
    }
}
