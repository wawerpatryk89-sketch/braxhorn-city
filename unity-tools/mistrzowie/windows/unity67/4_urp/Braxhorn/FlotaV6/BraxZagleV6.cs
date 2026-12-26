using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Marina
{
    [DisallowMultipleComponent]
    public sealed class BraxZagleV6 : MonoBehaviour
    {
        public bool katamaran;
        public BraxVessel lodz;
        // Marina korzysta z lokalnego wiatru portowego, w jednostkach świata na sekundę.
        public Vector3 wiatrPortu = new Vector3(-5.5f,0,3.4f);
        public float skala;
        sealed class Plat
        {
            public MeshFilter filtr;
            public Mesh model, ruch;
            public Vector3[] spoczynek, pozycje;
            public Vector3 kierunek;
            public float[] profil, cos, sin;
        }

        readonly List<Plat> platy = new List<Plat>();
        float nacisk, predkosc, kolejna;
        Camera widok;

        void Start()
        {
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                bool fok=mf.name.StartsWith("jib_",StringComparison.Ordinal);
                if (!fok && !mf.name.StartsWith("mainsail_",StringComparison.Ordinal)) continue;
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable)
                    throw new InvalidOperationException("Nieczytelna siatka żagla "+mf.name);
                var p=new Plat{filtr=mf,model=mf.sharedMesh,ruch=Instantiate(mf.sharedMesh)};
                platy.Add(p);
                p.ruch.MarkDynamic();
                p.spoczynek=p.ruch.vertices;
                int n=p.spoczynek.Length;
                p.pozycje=new Vector3[n]; p.profil=new float[n]; p.cos=new float[n]; p.sin=new float[n];
                var m=transform.worldToLocalMatrix*mf.transform.localToWorldMatrix;
                p.kierunek=m.inverse.MultiplyVector(Vector3.right);
                for(int i=0;i<n;i++)
                {
                    var a=m.MultiplyPoint3x4(p.spoczynek[i]);
                    p.profil[i]=ProfilZagla.Strzalka(katamaran,fok,a.y,a.z);
                    float faza=1.85f*a.z-.95f*a.y;
                    p.sin[i]=Mathf.Sin(faza); p.cos[i]=Mathf.Cos(faza);
                }
                mf.sharedMesh=p.ruch;
            }
            if (platy.Count<8) throw new InvalidOperationException("Niepełny grot lub fok "+name);
        }

        void LateUpdate()
        {
            if (!lodz || skala<=0 || Time.time<kolejna) return;
            if (!widok) widok=Camera.main;
            float dystans=widok ? Vector3.Distance(transform.position,widok.transform.position)/skala : 0;
            // 26.12: żagle daleko albo poza kadrem nie liczą się wcale (razem zabierały 2,3 ms na klatkę)
            bool widac=false; if (dystans<350) foreach (var p in platy) if (p.filtr && p.filtr.TryGetComponent(out Renderer rr) && rr.isVisible) { widac=true; break; }
            if (!widac) { kolejna=Time.time+.25f+.01f*(transform.GetSiblingIndex()%10); return; }
            float dt=dystans>150 ? .125f : dystans>60 ? .066f : .033f;
            kolejna=Time.time+dt;
            float t=Time.time;
            float podmuch=1f+.20f*Mathf.Sin(.87f*t)+.12f*Mathf.Sin(2.31f*t+.03f*transform.position.x);
            var wzgledny=lodz.transform.InverseTransformDirection(wiatrPortu*podmuch)-Vector3.forward*(lodz.Speed/skala);
            var cel=ProfilZagla.Cisnienie(wzgledny.x,wzgledny.z);
            nacisk=Mathf.SmoothDamp(nacisk,cel,ref predkosc,.32f,5f,dt);
            float sila=Mathf.Clamp01(wzgledny.magnitude/7f);
            float faza=t*5.6f+.7f*Mathf.Sin(t*2.1f);
            float s=Mathf.Sin(faza),c=Mathf.Cos(faza);
            foreach (var p in platy)
            {
                for (int i=0;i<p.pozycje.Length;i++)
                    p.pozycje[i]=p.spoczynek[i]+p.kierunek*ProfilZagla.Ruch(p.profil[i],nacisk,s*p.cos[i]+c*p.sin[i],sila);
                p.ruch.vertices=p.pozycje;
                p.ruch.RecalculateBounds();
                p.ruch.RecalculateNormals();
                if (dystans<40 && p.ruch.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)) p.ruch.RecalculateTangents();
            }
        }

        void OnDestroy()
        {
            foreach(var p in platy)
            {
                if(p.filtr && p.filtr.sharedMesh==p.ruch) p.filtr.sharedMesh=p.model;
                if(p.ruch) Destroy(p.ruch);
            }
        }
    }
}
