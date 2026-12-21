using System;
using UnityEngine;

namespace Braxhorn.Plaza
{
    public sealed partial class BraxPlaza
    {
        bool menuOpen;
        int product;
        GUIStyle font;
        static readonly Color Navy=new Color32(7,39,49,249),Gold=new Color32(255,204,133,255),
            Teal=new Color32(23,92,93,255),Ivory=new Color32(255,247,227,255);
        static void Fill(Rect rect,Color color)
        {
            GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(Rect r,string label,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            font.fontSize=size;font.normal.textColor=color;font.alignment=align;
            GUI.Label(r,label,font);
        }
        bool Button(float x,float y,float w,string title,bool bold=false)
        {
            var r=new Rect(x,y,w,48);
            Fill(r,bold?Gold:Teal);
            Text(r,title,17,bold?Navy:Ivory,TextAnchor.MiddleCenter);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        string Caption()
        {
            switch(focus.data.kind)
            {
                case "vip":return Model+"   /   VIP";
                case "lie":return "Hamak";
                case "seat":return "Fotel widokowy";
                case "swing":return "Huśtawka";
                case "dj":return "Sunset   /   DJ";
                case "dance":return "Sunset   /   Parkiet";
                case "photo":return "Punkt fotograficzny";
                default:return "Lody, napoje i owoce";
            }
        }
        void OnGUI()
        {
            if(!showPanel||focus==null||!Valid(selected)||!selected.local)return;
            foreach(var other in views)
                if(other&&other!=this&&other.showPanel&&other.focus!=null&&
                   (other.score<score||other.score==score&&other.GetInstanceID()<GetInstanceID()))return;
            var area=Screen.safeArea;
            float scale=Math.Min(area.width/592f,area.height/390f);
            if(scale<=0)return;
            var matrix=GUI.matrix;var tint=GUI.color;
            bool extra=(IsCart&&menuOpen)||(focus.guest==selected&&focus.data.kind=="vip")||focus.data.kind=="dj";
            float height=extra?185:128;
            GUI.matrix=Matrix4x4.TRS(new Vector3(area.x+area.width*.5f-285*scale,Screen.height-area.y-(height+10)*scale,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            if(font==null)font=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,clipping=TextClipping.Clip,richText=false};
            try
            {
                Fill(new Rect(0,0,570,height),Navy);Fill(new Rect(0,0,570,3),Gold);
                Text(new Rect(14,7,400,29),"BRAXHORN    /    "+Caption(),19,Ivory);
                string info=Message!=""?Message:focus.data.id.Replace('_',' ')+(demoMode&&Requested==null?"    •    demo":"");
                Text(new Rect(14,35,406,24),info,15,Gold);
                if(Pending!=null)
                {
                    Text(new Rect(14,64,330,48),"Czekam na potwierdzenie…",17,Ivory);
                    if(Button(355,64,200,"Anuluj"))CancelPending();
                    return;
                }
                if(near.Count>1&&Button(422,10,134,"Następne ›")){Next();return;}
                if(IsCart)
                {
                    if(menuOpen)
                    {
                        int count=PlazaMenu.Items.Count;
                        var item=PlazaMenu.Items[product];
                        if(Button(14,64,65,"‹"))product=(product+count-1)%count;
                        if(Button(491,64,65,"›"))product=(product+1)%count;
                        Text(new Rect(86,64,398,48),(product+1)+"/"+count+"    "+item.Label+"    "+(item.Grosze/100)+" zł",18,Ivory,TextAnchor.MiddleCenter);
                        if(Button(14,122,345,"Zamów",true))Order(product);
                        if(Button(369,122,187,"Wróć"))menuOpen=false;
                    }
                    else
                    {
                        if(Button(14,64,320,"Pokaż menu",true))menuOpen=true;
                        if(Button(344,64,212,"Dziękuję"))ignored=selected;
                    }
                    return;
                }
                string k=focus.data.kind;
                if(k=="photo"){if(Button(14,64,542,"Otwórz aparat",true))Photo();return;}
                if(focus.guest==selected)
                {
                    if(Button(14,64,240,k=="dance"||k=="dj"?"Zakończ":"Wstań",true)){Stand(selected);return;}
                    if(k=="vip")
                    {
                        if(Button(264,64,292,"Wezwij obsługę"))AskService();
                        if(Model=="Royal")
                        {
                            if(Button(14,122,542,Folded?"Rozłóż zadaszenie":"Zwiń zadaszenie"))ToggleCanopy();
                        }
                        else if(focus.back!=null)
                        {
                            if(Button(14,122,266,"Oparcie   −"))Adjust(-.25f);
                            if(Button(290,122,266,"Oparcie   +"))Adjust(.25f);
                        }
                    }
                    else if(focus.moving!=null&&focus.moving.data.kind=="swing")
                    {
                        if(Button(264,64,292,focus.moving.enabled?"Zatrzymaj kołysanie":"Wznów kołysanie"))
                            focus.moving.enabled=!focus.moving.enabled;
                    }
                    else if(k=="dj"&&dziennySet&&!BraxChampionsNiebo.Dzien)
                        Text(new Rect(264,64,292,47),"Muzyka od świtu",18,Ivory);
                    else if(k=="dj"&&Button(264,64,292,Playing?"Wyłącz muzykę":"Włącz muzykę"))SetMusic(!Playing);
                }
                else if(!Service.Available(instanceId,focus.data.id))Text(new Rect(14,64,535,47),"Miejsce zajęte",18,Ivory);
                else if(Button(14,64,542,k=="vip"?"Wynajmij miejsce":k=="lie"?"Połóż się":k=="dance"?"Tańcz":k=="dj"?"Zajmij stanowisko DJ":"Usiądź",true))
                    Use(selected,focus.data.id);
                if(k=="dj")Text(new Rect(14,121,540,48),music&&music.clip?music.clip.name:"Brak nagrania w AudioSource",17,Gold);
            }
            finally{GUI.matrix=matrix;GUI.color=tint;}
        }
    }
}
