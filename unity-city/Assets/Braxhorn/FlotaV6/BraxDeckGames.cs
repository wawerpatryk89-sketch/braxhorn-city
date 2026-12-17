using System;
using System.Collections.Generic;
using UnityEngine;
namespace Braxhorn.Marina {
 // Short timing challenges. Coordinates relative to the GLB node, including when the ship moves.
 public sealed class BraxDeckGames:MonoBehaviour {
  public Transform player;
  public float distance=2.25f;
  public bool mirrorX=true, reverseZ=false;
  readonly List<Transform> pieces=new List<Transform>();
  Transform piece;
  Vector3 start;
  string kind,label;
  float phase,t,aim,power;
  int step,score,shots;
  bool awarded;
  static readonly Dictionary<string,string> Labels=new Dictionary<string,string>{
   {"Golf1","Minigolf 01"},{"Golf2","Minigolf 02"},{"Hoops","Rzut do kosza"},
   {"Shuffle","Shuffleboard"},{"Air","Cymbergaj / strzał"},{"Break","Bilard / celność"}};
  void Start(){
   foreach(var p in GetComponentsInChildren<Transform>(true))
    if(p.name.StartsWith("BX_INTERACT_")&&Labels.ContainsKey(p.name.Substring(12)))pieces.Add(p);
  }
  void OnDisable(){Close();}
  void Close(){if(piece)piece.localPosition=start;piece=null;step=score=shots=0;}
  float Meter()=>.5f+.5f*Mathf.Sin(phase);
  void Update(){
   if(!player){Close();return;}
   if(piece&&step>0&&(piece.parent.TransformPoint(start)-player.position).sqrMagnitude>distance*distance*1.75f)Close();
   if(step==0){
    Transform nearest=null;float best=distance*distance;
    foreach(var p in pieces)if(p&&p.gameObject.activeInHierarchy){
     float d=(p.position-player.position).sqrMagnitude;
     if(d<best){best=d;nearest=p;}
    }
    piece=nearest;
    if(piece){start=piece.localPosition;kind=piece.name.Substring(12);label=Labels[kind];}
    return;
   }
   if(!piece){Close();return;}
   phase+=Time.deltaTime*(step==1?3.25f:4.45f);
   if(step!=3)return;
   t+=Time.deltaTime;
   float u=Mathf.Clamp01(t/1.55f),f=u*(2-u);
   float x=aim*.27f,z=3.38f+power*.5f,y=0;
   if(kind=="Hoops"){
    float v=Mathf.Clamp01(t/1.09f);
    // Ascend from hand height and reach the rim on the downward part of the arc.
    float r=Mathf.Clamp01(v*5f),flight=Mathf.Clamp01((v-.2f)/.8f);
    x=aim*.53f*flight;z=(2.60f+power*.49f)*flight;
    y=1.23f*r+.836f*flight+3.731f*flight*(1-flight);
    if(v>=1)y=Mathf.Max(.006f,y-(t-1.09f)*4.4f);
    f=1;
   }else if(kind=="Shuffle"){x=aim*.186f;z=2.976f+power*.214f;}
   else if(kind=="Air"){x=(mirrorX?.05f:-.05f)+aim*.273f;z=1.385f+power*.034f;}
   else if(kind=="Break"){x=(mirrorX?.09f:-.09f)+aim*.32f;z=1.25f-Mathf.Abs(power)*.23f;}
   else x=aim*.16f;
   piece.localPosition=start+new Vector3(x*f,y,(reverseZ?-z:z)*f);
   if(u>=1&&!awarded){
    score+=Mathf.RoundToInt(100*Mathf.Max(0,1-Mathf.Sqrt(aim*aim+power*power)));shots++;awarded=true;
   }
   if(t>=2.05f){piece.localPosition=start;phase=1.57f;step=shots>=3?4:1;}
  }
  void OnGUI(){
   if(!piece||!player)return;
   float w=Mathf.Min(Screen.width*.87f,620f),h=Mathf.Clamp(Screen.height*.09f,48,86),x=(Screen.width-w)/2,y=Screen.height-h*2.7f;
   if(step==0){if(GUI.Button(new Rect(x,y+h,w,h),label+"   /   GRAJ")){step=1;phase=1.57f;}return;}
   GUI.Box(new Rect(x,y-h*.33f,w,h*2.50f),label+"     "+shots+" / 3     "+score+" pkt");
   GUI.Box(new Rect(x+8,y+h*.23f,w-16,16),"");
   GUI.Box(new Rect(x+w*.5f-18,y+h*.18f,36,23),"");
   if(step<3)GUI.Box(new Rect(x+10+(w-34)*Meter(),y+h*.1f,14,32),"");
   if(step<3&&GUI.Button(new Rect(x+8,y+h,w*.69f,h),step==1?"KIERUNEK / traf w środek":"SIŁA / traf w środek")){
    float value=Meter()*2-1;
    if(step==1){aim=value;step=2;phase=-1.57f;}
    else {power=value;step=3;t=0;awarded=false;}
   }else if(step==4&&GUI.Button(new Rect(x+8,y+h,w*.69f,h),"JESZCZE RAZ")){step=1;phase=1.57f;score=shots=0;}
   if(GUI.Button(new Rect(x+w*.72f,y+h,w*.255f,h),"WYJDŹ"))Close();
  }
 }
}
