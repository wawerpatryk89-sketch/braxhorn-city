using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Ratownictwo
{
    // Jeden komponent na postać. Odtwarzanie kwestii albo obserwowanie własnego AudioSource.
    [DefaultExecutionOrder(100)] // Usta po próbkowaniu ciała i obserwacji z wieży.
    [DisallowMultipleComponent]
    public sealed class BraxMowa : MonoBehaviour
    {
        [Serializable] public class Cue { public float t, end, jaw, round, wide; }
        [Serializable] public class Track { public float length; public Cue[] cues; }
        public AudioSource glos;
        public AudioClip kwestia;
        public TextAsset znaczniki;
        public bool mowPoWlaczeniu;
        [Range(0,1)] public float usmiech, napiecie, uniesienieBrwi;
        [Range(0,1)] public float otwarcie=.73f;
        public bool mrugaj=true;
        static readonly string[] Pola={"jawOpen","mouthFunnel","mouthWide","mouthSmile","eyeBlinkLeft","eyeBlinkRight","browInnerUp","browDown"};
        sealed class Czesc
        {
            public SkinnedMeshRenderer model;
            public int[] id;
            public float[] limit;
        }
        readonly List<Czesc> elementy=new List<Czesc>();
        readonly float[] pcm=new float[512];
        AudioClip przypisany;
        Track tor;
        float licznik;
        float energia;
        void OnEnable()
        {
            Odswiez();
            if(mowPoWlaczeniu) Mow();
        }
        public void Odswiez()
        {
            elementy.Clear();
            foreach(var model in GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                Mesh m=model.sharedMesh;
                if(!m || m.blendShapeCount==0) continue;
                var cz=new Czesc {model=model,id=new int[Pola.Length],limit=new float[Pola.Length]};
                for(int i=0;i<Pola.Length;i++){
                    cz.id[i]=m.GetBlendShapeIndex(Pola[i]);
                    if(cz.id[i]>=0)continue;
                    for(int j=0;j<m.blendShapeCount;j++)
                        if(m.GetBlendShapeName(j).EndsWith("."+Pola[i],StringComparison.Ordinal)){
                            cz.id[i]=j;
                            break;
                        }
                }
                for(int i=0;i<Pola.Length;i++){
                    if(cz.id[i]<0)continue;
                    int frames=m.GetBlendShapeFrameCount(cz.id[i]);
                    float v=frames>0?m.GetBlendShapeFrameWeight(cz.id[i],frames-1):0f;
                    cz.limit[i]=v>0?v:100f;
                }
                elementy.Add(cz);
            }
        }
        public void Mow() => Odtworz(kwestia,znaczniki);
        public void Odtworz(AudioClip audio,TextAsset czasy=null)
        {
            if(!glos || !audio)return;
            if(elementy.Count==0) Odswiez();
            przypisany=audio;
            tor=null;
            if(czasy){
                try {tor=JsonUtility.FromJson<Track>(czasy.text);}
                catch(ArgumentException){tor=null;}
                if(tor!=null && Mathf.Abs(tor.length-audio.length)>.085f) tor=null;
            }
            glos.clip=audio;
            glos.loop=false;
            glos.Play();
        }
        void Ustaw(int id,float w)
        {
            foreach(var part in elementy){
                if(part.model && part.id[id]>=0)part.model.SetBlendShapeWeight(part.id[id],part.limit[id]*Mathf.Clamp01(w));
            }
        }
        public static Vector3 Probka(Track a,float t)
        {
            if(a==null || a.cues==null) return Vector3.zero;
            float total=0, j=0, r=0, w=0;
            foreach(Cue k in a.cues){
                if(k==null)continue;
                float dt=Mathf.Max(0f,Mathf.Max(k.t-t,t-k.end));
                if(dt>=.064f) continue;
                float f=(1-dt/.064f);f*=f;total+=f;
                j+=f*k.jaw;r+=f*k.round;w+=f*k.wide;
            }
            return new Vector3(j,r,w)*(1f/Mathf.Max(1f,total));
        }
        void LateUpdate()
        {
            licznik+=Time.deltaTime;
            Vector3 stan=Vector3.zero;
            if(glos && glos.isPlaying){
                if(glos.clip==przypisany && tor!=null && tor.cues!=null && tor.cues.Length>0) {
                    stan=Probka(tor,glos.time+.023f);
                } else {
                    glos.GetOutputData(pcm,0);
                    float s=0;
                    foreach(float v in pcm) s+=v*v;
                    energia=Mathf.Lerp(energia,Mathf.Clamp01(Mathf.Sqrt(s/pcm.Length)*6f),Mathf.Clamp01(Time.deltaTime*23f));
                    stan.x=energia;
                }
            } else energia=0;
            Ustaw(0,stan.x*otwarcie);Ustaw(1,stan.y*.83f);Ustaw(2,stan.z*.54f);
            Ustaw(3,usmiech);
            float blink=mrugaj?1f-Mathf.Abs(Mathf.Repeat(licznik,3.18f)-1.29f)/.108f:0;
            Ustaw(4,blink);Ustaw(5,blink);
            Ustaw(6,uniesienieBrwi);Ustaw(7,napiecie);
        }
        void OnDisable(){for(int i=0;i<Pola.Length;i++) Ustaw(i,0);}
    }
}
