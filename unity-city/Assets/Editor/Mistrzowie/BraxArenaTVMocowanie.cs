using System;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

public static class BraxArenaTVMocowanie
{
    const string Model = "Assets/Source/Mistrzowie/KameryAren/TV_PTZ.fbx";
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/KameryAren";
    public static void Montuj(Transform rodzic, int nr, Vector3 srodek, float r,
                              float slup, float spodEkranu, BraxWidocznoscWnetrza strefa)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (!src) throw new InvalidOperationException(Model);
        var root = new GameObject("A" + nr + " | Kamery transmisji").transform;
        root.SetParent(rodzic, false);
        root.localPosition = srodek;
        var tv = root.gameObject.AddComponent<BraxArenaTV>();
        tv.wnetrze = strefa; tv.promien = r; tv.arena = nr;
        tv.kamery = new Camera[5];
        var arm = new BraxChampionsMeshBatch();
        var stal = new Material(Shader.Find("Standard")) { name = "PTZ stal", color = new Color(.17f,.185f,.21f) };
        stal.SetFloat("_Metallic", .68f);
        var os = Quaternion.FromToRotation(Vector3.up, Vector3.right);
        for (int i = 0; i < 5; ++i)
        {
            bool gora = i == 4;
            float a = Mathf.PI * (1 + 4 * i) / 8;
            var p = gora ? Vector3.up * spodEkranu :
                new Vector3(r * Mathf.Cos(a), slup, r * Mathf.Sin(a));
            float h = gora ? .56f : nr == 2 && i == 3 ? 1.30f : .68f;
            var d = (gora ? Vector3.down : Vector3.up);
            Vector3 o = p + d * h;
            float y0 = gora ? o.y + .214f : p.y - .01f;
            arm.Cylinder(stal, new Vector3(p.x, y0, p.z), .043f, h - .204f, 16);
            arm.Cylinder(stal, p + d * .012f - Vector3.up * .018f, .089f, .036f, 16);
            arm.Cylinder(stal, o - d * .223f - Vector3.up * .035f, .098f, .07f, 16);
            var pan = new GameObject("TV A" + nr + " | " + (gora ? "Góra" : "Słupek " + (i+1))).transform;
            pan.SetParent(root, false);
            pan.localPosition = o;
            var fork = new BraxChampionsMeshBatch();
            fork.RoundedBox(stal, -d * .20f, new Vector3(.36f,.038f,.075f), .01f, 2);
            for (int j = -1; j <= 1; j += 2)
            {
                fork.RoundedBox(stal, Vector3.right*(.162f*j)-d*.10f, new Vector3(.032f,.245f,.073f), .01f, 2);
                fork.Cylinder(stal, Vector3.right*(j*.162f-.026f), .032f, .052f, 16, os, true, true);
            }
            fork.Build(pan,"Jarzmo A"+nr+"_"+i,Folder,false,1);
            var tilt = new GameObject("PTZ").transform;
            tilt.SetParent(pan,false);
            var body = Object.Instantiate(src, tilt, false);
            // Resolve FBX handedness by the long end of the lens before aiming.
            var rr = body.GetComponentInChildren<Renderer>(true);
            if (!rr) throw new InvalidOperationException("Brak korpusu TV");
            var ext = tilt.InverseTransformPoint(rr.bounds.center);
            if (Mathf.Abs(ext.z) < .025f || Mathf.Abs(ext.z) > .17f)
                throw new InvalidOperationException("Błędna skala lub oś obiektywu");
            if (ext.z < 0) body.transform.localRotation = Quaternion.Euler(0,180,0) * body.transform.localRotation;
            foreach (var tr in pan.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(tr.gameObject, (StaticEditorFlags)0);
            var cam = tilt.gameObject.AddComponent<Camera>();
            tv.kamery[i] = cam;
            cam.enabled = false; cam.allowHDR = false; cam.allowMSAA = false;
            cam.nearClipPlane = .41f * Mathf.Abs(rodzic.lossyScale.x);
            cam.farClipPlane = 85f * Mathf.Abs(rodzic.lossyScale.x);
            cam.aspect=16f/9f; cam.fieldOfView=42;
            cam.useOcclusionCulling=false;
            BraxArenaTV.Ustaw(cam, Quaternion.LookRotation(Vector3.up - o, gora ? Vector3.forward : Vector3.up));
        }
        arm.Build(root, "Mocowania A" + nr, Folder, false, 1);
        Debug.Log("BRAXHORN TV | A" + nr + " | 4 słupki i 1 kamera górna");
    }
}
