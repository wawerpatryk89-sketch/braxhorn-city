using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Fit the overlay to planar triangles in the actual original treadmill FBX.
public static class BraxObozBiezniaBudowa
{
    const float K=BraxObozZawodnik.K;
    const string TexturePath="Assets/Oboz/Textures/BraxhornTreadmillScreen.jpg";
    sealed class PlanePatch
    {
        public Vector3 normal,origin,right,up,center;
        public float area,width,height;
        public List<Vector3> vertices=new List<Vector3>();
        public List<Vector3> edges=new List<Vector3>();
        public void Measure()
        {
            float best=float.PositiveInfinity;
            foreach(var edge in edges)
            {
                Vector3 x=Vector3.ProjectOnPlane(edge,normal).normalized;
                if(x.sqrMagnitude<.5f)continue;
                Vector3 y=Vector3.Cross(normal,x).normalized;
                float loX=float.PositiveInfinity,loY=loX,hiX=float.NegativeInfinity,hiY=hiX;
                foreach(var v in vertices){Vector3 d=v-origin;float a=Vector3.Dot(d,x),b=Vector3.Dot(d,y);loX=Mathf.Min(loX,a);hiX=Mathf.Max(hiX,a);loY=Mathf.Min(loY,b);hiY=Mathf.Max(hiY,b);}
                float w=hiX-loX,h=hiY-loY;
                if(w*h>=best)continue;
                best=w*h;width=w;height=h;right=x;up=y;center=origin+x*((hiX+loX)*.5f)+y*((hiY+loY)*.5f);
            }
        }
        public float Fill=>area/Mathf.Max(.000001f,width*height);
    }
    static List<PlanePatch> Patches(BraxObozEquipmentGeometry geometry)
    {
        var patches=new List<PlanePatch>();
        foreach(var filter in geometry.geometry)
        {
            var mesh=filter.sharedMesh;var v=mesh.vertices;var triangles=mesh.triangles;var matrix=filter.transform.localToWorldMatrix;
            for(int i=0;i<triangles.Length;i+=3)
            {
                Vector3 a=matrix.MultiplyPoint3x4(v[triangles[i]]),b=matrix.MultiplyPoint3x4(v[triangles[i+1]]),c=matrix.MultiplyPoint3x4(v[triangles[i+2]]);
                Vector3 cross=Vector3.Cross(b-a,c-a);float area=cross.magnitude*.5f;
                if(area<.0000001f)continue;
                Vector3 n=cross.normalized;
                var p=patches.FirstOrDefault(q=>Vector3.Dot(q.normal,n)>.9998f&&Mathf.Abs(Vector3.Dot(q.normal,a-q.origin))<.001f*K);
                if(p==null){p=new PlanePatch{normal=n,origin=a};patches.Add(p);}
                p.vertices.Add(a);p.vertices.Add(b);p.vertices.Add(c);p.edges.Add(b-a);p.edges.Add(c-b);p.edges.Add(a-c);p.area+=area;
            }
        }
        foreach(var p in patches)p.Measure();
        return patches;
    }
    public static void Podepnij(Transform root,BraxObozZawodnik brax,BraxGymPlayer player)
    {
        var importer=AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if(importer && (importer.textureType!=TextureImporterType.Default || importer.textureShape!=TextureImporterShape.Texture2D || importer.npotScale!=TextureImporterNPOTScale.None))
        {
            importer.textureType=TextureImporterType.Default;
            importer.textureShape=TextureImporterShape.Texture2D;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        AssetDatabase.ImportAsset(TexturePath,ImportAssetOptions.ForceSynchronousImport);
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        foreach(var t in root.GetComponentsInChildren<BraxObozBieznia>(true))
        {
            t.surfaceShader=Shader.Find("Unlit/Texture");
            t.displayShader=Shader.Find("Unlit/Transparent");
            t.gracz=player;t.brax=brax;t.monitor=texture;
        }
        foreach(var equipment in root.GetComponentsInChildren<BraxObozEquipmentGeometry>(true))
        {
            if(equipment.GetComponent<BraxObozBieznia>()||equipment.sourceParts==null||!equipment.sourceParts.Contains("treadmill"))continue;
            if(!texture){Debug.LogError("BRAX_CAMP_TREADMILL monitor missing");continue;}
            if(!equipment.TryMeasureBounds(out var bounds))continue;
            var patches=Patches(equipment);
            var belt=patches.Where(p=>p.normal.y>.98f&&p.center.y<bounds.min.y+.55f*K&&p.Fill>.70f&&Mathf.Max(p.width,p.height)>.85f*K&&Mathf.Min(p.width,p.height)>.28f*K&&Mathf.Min(p.width,p.height)<.95f*K)
                .OrderByDescending(p=>p.area).FirstOrDefault();
            if(belt==null){Debug.LogError("BRAX_CAMP_TREADMILL belt surface not measured");continue;}
            Vector3 axis=belt.width>belt.height?belt.right:belt.up;
            var panel=patches.Where(p=>p.center.y>belt.center.y+.45f*K&&p.normal.y>.05f&&p.Fill>.70f&&Mathf.Min(p.width,p.height)>.12f*K&&Mathf.Max(p.width,p.height)<.85f*K&&
                Mathf.Abs(Vector3.Dot(p.center-belt.center,axis))>Mathf.Max(belt.width,belt.height)*.24f&&Vector3.Dot(p.normal,Vector3.ProjectOnPlane(belt.center-p.center,Vector3.up))>0f)
                .OrderByDescending(p=>p.area).FirstOrDefault();
            if(panel==null){Debug.LogError("BRAX_CAMP_TREADMILL monitor surface not measured");continue;}
            if(Vector3.Dot(axis,panel.center-belt.center)<0f)axis=-axis;
            Vector3 front=Vector3.ProjectOnPlane(axis,Vector3.up).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,front).normalized;
            Vector3 su=Vector3.ProjectOnPlane(Vector3.up,panel.normal).normalized;
            if(su.sqrMagnitude<.5f)su=Vector3.ProjectOnPlane(front,panel.normal).normalized;
            Vector3 sr=Vector3.Cross(panel.normal,su).normalized;
            float w=panel.vertices.Max(v=>Vector3.Dot(v,sr))-panel.vertices.Min(v=>Vector3.Dot(v,sr));
            float h=panel.vertices.Max(v=>Vector3.Dot(v,su))-panel.vertices.Min(v=>Vector3.Dot(v,su));
            // Fit 4:3 without stretching the approved decal.
            w=Mathf.Min(w,h*4f/3f)*.96f;h=w*.75f;
            var t=equipment.transform;var drill=equipment.gameObject.AddComponent<BraxObozBieznia>();
            // Explicit references keep both unlit variants in the Android player.
            drill.surfaceShader=Shader.Find("Unlit/Texture");
            drill.displayShader=Shader.Find("Unlit/Transparent");
            drill.gracz=player;drill.brax=brax;drill.monitor=texture;
            drill.beltCenter=t.InverseTransformPoint(belt.center);drill.beltForward=t.InverseTransformDirection(front);drill.beltRight=t.InverseTransformDirection(right);
            drill.beltLength=Mathf.Max(belt.width,belt.height)*.98f;drill.beltWidth=Mathf.Min(belt.width,belt.height)*.94f;
            drill.screenCenter=t.InverseTransformPoint(panel.center);drill.screenRight=t.InverseTransformDirection(sr);drill.screenUp=t.InverseTransformDirection(su);
            drill.screenWidth=w;drill.screenHeight=h;
            Debug.Log("BRAX_CAMP_TREADMILL calibrated belt="+drill.beltWidth+" x "+drill.beltLength+" monitor="+w+" x "+h);
        }
    }
}
