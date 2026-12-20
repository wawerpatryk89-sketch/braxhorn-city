using System;
using System.Collections.Generic;
using UnityEngine;
namespace Braxhorn.Marina {
 [DisallowMultipleComponent]
 public sealed class BraxShipKit:MonoBehaviour {
  [Tooltip("Use the GLB file stem if the imported root has a different name.")]
  public string model;
  public TextAsset planPokladowV7;
  public Transform vessel;
  public Transform waterline;
  public LayerMask seabed;
  public Shader unlit;
  public bool addSurfaceColliders=true,addStairGuides=true,mirrorX=true,reverseZ=false;
  public float metresPerUnit=1,updateHz=5,range=55;
  public int pageOffset;
  public double SpeedKnots{get;private set;}
  public double Heading{get;private set;}
  public double TurnRate{get;private set;}
  public double DistanceNM{get;private set;}
  public double Depth{get;private set;}=-1;
  readonly Texture2D[] maps=new Texture2D[3];
  readonly Material[] panels=new Material[3];
  readonly List<Renderer> screens=new List<Renderer>();
  readonly List<int> pages=new List<int>();
  readonly BraxMarinePanel dial=new BraxMarinePanel();
  float elapsed;
  Vector3 last; double oldHeading;
  Transform Root=>vessel?vessel:transform;
  Vector3 ToLocal(float x,float y,float z)=>new Vector3(mirrorX?-x:x,z,reverseZ?y:-y);
  public void NextPage(){pageOffset=(pageOffset+1)%3;Bind();}
  public void ResetLog(){DistanceNM=0;}
  public void ResetTrack(){last=Root.position;oldHeading=Angle();elapsed=0;}
  double Angle(){
   Vector3 f=Root.forward*(reverseZ?-1:1);
   return BraxMarinePanel.Wrap(Math.Atan2(f.x,f.z)*180/Math.PI);
  }
  void OnEnable(){ResetTrack();}
  void Start(){
   if(string.IsNullOrEmpty(model))model=gameObject.name.Replace("(Clone)","").Trim();
   foreach(var r in GetComponentsInChildren<Renderer>(true)){
    var n=r.gameObject.name;
    if(!n.StartsWith("MFD_")||n.Length<5||n[4]<'0'||n[4]>'2')continue;
    screens.Add(r);pages.Add(n[4]-'0');
   }
   bool fitted=BraxPokladyV7.Install(this);
   if(!fitted && addSurfaceColliders)AddDecks();
   if(!fitted && addStairGuides&&!BraxDeckData.Install(this,model))Debug.LogWarning("BRAXHORN / nieznana jednostka "+model,this);
   if(!unlit)unlit=Shader.Find("Universal Render Pipeline/Unlit");
   if(!unlit)unlit=Shader.Find("Unlit/Texture");
   if(!unlit||screens.Count==0){Debug.LogError("BRAXHORN / przypisz shader Unlit i sprawdź obiekty MFD_",this);enabled=false;return;}
   for(int i=0;i<3;i++){
    maps[i]=new Texture2D(BraxMarinePanel.W,BraxMarinePanel.H,TextureFormat.RGBA32,false,false);
    maps[i].wrapMode=TextureWrapMode.Clamp;
    panels[i]=new Material(unlit);panels[i].mainTexture=maps[i];
   }
   Heading=Angle();Paint();Bind();ResetTrack();
  }
  void Bind(){for(int i=0;i<screens.Count;i++)if(screens[i])screens[i].sharedMaterial=panels[(pages[i]+Math.Abs(pageOffset%3))%3];}
  void Paint(){
   for(int i=0;i<3;i++){
    dial.Draw(i,SpeedKnots,Heading,TurnRate,DistanceNM,Depth,false);
    maps[i].LoadRawTextureData(dial.Pixels);maps[i].Apply(false,false);
   }
  }
  void LateUpdate(){
   elapsed+=Time.deltaTime;
   if(elapsed<1f/Mathf.Clamp(updateHz,1,15))return;
   var now=Root.position;var delta=now-last;delta.y=0;
   double metres=delta.magnitude*Mathf.Max(.001f,metresPerUnit);
   bool warp=metres>Math.Max(45,elapsed*120);
   Heading=Angle();SpeedKnots=warp?0:BraxMarinePanel.Knots(metres,elapsed);
   TurnRate=warp?0:BraxMarinePanel.Turn(oldHeading,Heading,elapsed);
   if(!warp)DistanceNM+=metres/1852.0;
   last=now;elapsed=0;oldHeading=Heading;
   var cam=Camera.main;
   if(cam&&range>0){
    bool close=false;
    foreach(var s in screens)if(s&&(s.bounds.center-cam.transform.position).sqrMagnitude<range*range){close=true;break;}
    if(!close)return;
   }
   Depth=-1;
   if(waterline&&seabed.value!=0&&Physics.Raycast(waterline.position,Vector3.down,out RaycastHit hit,1000,seabed,QueryTriggerInteraction.Ignore))
    Depth=hit.distance*Mathf.Max(.001f,metresPerUnit);
   Paint();
  }
  void AddDecks(){
   var body=GetComponentInParent<Rigidbody>();
   if(body&&!body.isKinematic){Debug.LogWarning("BRAXHORN / dynamiczne Rigidbody wymaga osobnych brył wypukłych.",this);return;}
   foreach(var mf in GetComponentsInChildren<MeshFilter>(true)){
    if(!mf.sharedMesh||mf.GetComponent<Collider>())continue;
    string n=mf.gameObject.name.ToLowerInvariant();
    if(n.Contains("water")||n.Contains("seams")||n.Contains("lighting")||n.Contains("solar")||n.Contains("sunpad")||n.Contains("chair")||n.Contains("sofa")||n.Contains("mfd_")||n.Contains("bx_interact")||n.Contains("bx_name")||n.Contains("bx_structure")||n.Contains("bx_support")||n.Contains("bx_edge"))continue;
    if(addStairGuides&&(n.Contains("stairs")||n.Contains("bx_catwalk")||n.Contains("riser")))continue;
    if(!(n.Contains("flybridge_pearl_rim")||n.Contains("salon_sill_hull")||n.Contains("deck")||n.Contains("floor")||n.Contains("roof")||n.Contains("platform")||n.Contains("landing")||n.Contains("rail")||n.Contains("guard")||n.Contains("teak")||n.Contains("bx_aft")||n.Contains("bx_terrace")||n.Contains("bx_threshold")||n.Contains("beachclub")||n.Contains("bx_basin")||n.Contains("bx_flybridge")||n.Contains("bx_observation")||n.Contains("bx_upper")||n.Contains("bx_stairwell")||n.Contains("bx_platform")||n.Contains("bx_binnacle")||n.Contains("bx_lounge")||n.Contains("bx_billiards")||n.Contains("bx_shuffle")||n.Contains("bx_air")||n.Contains("bx_pingpong")||n.Contains("wall")||n.Contains("bulkhead")))continue;
    mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
   }
  }
  internal void Guide(bool fence,float x,float y,float z,float a,float b,float c,float width){
   Vector3 A=ToLocal(x,y,z),B=ToLocal(a,b,c),axis=B-A;
   if(axis.sqrMagnitude<.0001f)return;
   int count=fence?Math.Max(1,(int)Math.Ceiling(Math.Abs(axis.y)/.14)):1;
   for(int i=0;i<count;i++){
    var obj=new GameObject(fence?"BX_GuardCollider":"BX_Ramp");
    obj.layer=gameObject.layer;obj.transform.SetParent(transform,false);
    var pos=A+axis*((i+.5f)/count);var dir=axis;
    if(fence)dir.y=0;
    obj.transform.localRotation=Quaternion.LookRotation(dir,Vector3.up);
    obj.transform.localPosition=pos+(fence?Vector3.up*(width*.5f-.022f):obj.transform.localRotation*Vector3.down*.055f);
    obj.AddComponent<BoxCollider>().size=fence?new Vector3(.059f,width+.16f,dir.magnitude/count+.019f):new Vector3(width,.11f,dir.magnitude+.045f);
   }
  }
  void OnDestroy(){for(int i=0;i<3;i++){if(maps[i])Destroy(maps[i]);if(panels[i])Destroy(panels[i]);}}
 }
}
