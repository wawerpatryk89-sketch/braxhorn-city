using UnityEngine;

// Equipment coordinates in metres. X across the frame, +Z towards the console.
// Four shared finishes: powder coat, machined steel, rubber and red enamel.
public sealed class BraxObozSilownia : BraxObozProfilSprzetu
{
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly float[] Sides={-1,1};
    static Vector3 P(float y,float z)=>new Vector3(0,y,z);
    public static readonly Vector3 Panel=P(1.445f,.86f), Up=P(.8944272f,.4472136f);
    public static readonly Vector3 EkranRoweru=P(1.404f,.589f);
    public static readonly Vector3 Axis=P(.382f,.09f), Fly=P(.425f,.498f);
    public const float Deck=.183f, Width=.68f, Length=1.86f, Hip=1.082f;
    public static Vector3 Pedal(float s)=>new Vector3(.218f*s,-.217f*s,0);

    // Bevel the corners and both end caps, including sloped spars.
    void Beam(int mat,Vector3 a,Vector3 b,float w,float h,float edge=.008f)
    {
        var dir=(b-a).normalized;
        var y=Vector3.Cross(dir,Mathf.Abs(dir.x)<.9f?X:Y).normalized;
        var x=Vector3.Cross(y,dir);
        float len=(b-a).magnitude;
        float e=Mathf.Min(edge,.22f*w,.22f*h,.22f*len);
        for(int k=0;k<4;k++)
        {
            int start=vertices.Count;
            float d=k==0?0:k==1?e:k==2?len-e:len;
            float bevel=k==0||k==3?e:0;
            float u=.5f*w-bevel,v=.5f*h-bevel;
            var xs=new[]{e-u,u-e,u,u,u-e,e-u,-u,-u};
            var ys=new[]{-v,-v,e-v,v-e,v,v,v-e,e-v};
            for(int i=0;i<=8;i++)
            {
                vertices.Add(a+dir*d+x*xs[i%8]+y*ys[i%8]);
                uv.Add(new Vector2(i*.125f,d));
            }
            if(k>0)Ring(mat,start-9,8);
            if(k==0||k==3)
            for(int j=1;j<7;j++)
            {
                indices[mat].Add(start);indices[mat].Add(start+j+(k==0?1:0));indices[mat].Add(start+j+(k==0?0:1));
            }
        }
    }
    void Block(int mat,Vector3 c,float width,float height,float depth,float edge=.008f)
    {Beam(mat,c-Z*(depth*.5f),c+Z*(depth*.5f),width,height,edge);}

    void Bolt(Vector3 c,Vector3 axis,float scale=.012f)
    {
        Shaft(1,c,c+axis*.007f,scale,10);
        Shaft(2,c+axis*.006f,c+axis*.008f,scale*.46f,6);
    }

    void Console(Vector3 centre,float width)
    {
        var face=Vector3.Cross(Up,X);
        float height=width*.75f;
        Beam(0,centre-face*.084f,centre-face*.012f,width+.089f,height+.093f,.018f);
        Beam(1,centre-face*.024f,centre-face*.008f,width+.064f,height+.068f);
        Beam(2,centre-face*.012f,centre,width+.056f,height+.060f);
        Beam(0,centre-face*.002f,centre+face*.001f,width,height);
        var led=centre-Up*(height*.5f+.016f);
        Beam(3,led,led+face*.002f,width*.24f,.006f);
    }

    public Mesh Treadmill()
    {
        Block(0,P(.103f,-.014f),.945f,.124f,2.226f,.032f);
        Block(2,P(Deck-.024f,-.152f),Width+.014f,.048f,Length+.028f);
        Shaft(2,new Vector3(-.449f,.126f,-1.069f),new Vector3(.449f,.126f,-1.069f),.055f,28);
        Block(0,P(.195f,.961f),.91f,.172f,.365f,.035f);
        Beam(0,P(.184f,.784f),P(.25f,.907f),.8f,.069f,.014f);
        for(int i=-7;i<=7;i++)Block(2,new Vector3(.044f*i,.28f,.988f),.022f,.007f,.119f);
        foreach(float s in Sides)
        {
            var x=X*(s*.424f);
            foreach(float z in new[]{-.936f,.845f})
            {
                Shaft(2,x+P(0,z),x+P(.077f,z),.054f);
                Shaft(3,x+P(.024f,z),x+P(.033f,z),.055f);
            }
            Block(0,x+P(.148f,-.119f),.144f,.129f,2.046f,.024f);
            Block(3,X*(.496f*s)+P(.136f,-.157f),.009f,.019f,1.869f);
            Block(2,x+P(.215f,-.239f),.119f,.019f,1.56f);
            for(int j=0;j<22;j++)Block(0,x+P(.225f,-.965f+j*.068f),.094f,.005f,.012f);
            var post=x+P(.16f,.565f);
            var crown=x+P(1.108f,.86f);
            Beam(0,post,crown,.115f,.147f,.021f);
            Beam(3,post+X*(s*.058f)+P(.087f,.027f),crown+X*(s*.058f)-P(.023f,.007f),.008f,.024f);
            Beam(1,post+P(.04f,.093f),crown+P(-.02f,.069f),.075f,.021f);
            Beam(0,x+P(.968f,.818f),x+P(1.115f,.557f),.079f,.084f);
            var cap=x+P(1.12f,.866f);
            Shaft(0,cap,cap-Z*.69f,.041f,18);
            Shaft(2,cap-Z*.39f,cap-Z*.84f,.045f,18);
            foreach(float end in new[]{.392f,.819f})Shaft(3,cap-Z*end,cap-Z*(end+.014f),.046f,18);
            Shaft(1,cap-Z*.835f,cap-Z*.846f,.036f);
            foreach(var pos in new[]{P(.128f,-1.061f),P(.262f,.597f),P(1.015f,.833f)})
                Bolt(pos+X*(s*(pos.z<0?.493f:.482f)),X*s,.019f);
            var cup=X*(s*.325f)+P(1.16f,.775f);
            Turn(2,cup,Y,24,0,-.044f,.065f,-.044f,.075f,.052f,.071f,.06f,.059f,.06f,.055f,.016f,0,.016f);
            Turn(1,cup,Y,24,.075f,.04f,.076f,.05f,.071f,.061f,.059f,.061f);
            for(int i=0;i<3;i++)
            {
                var key=X*(s*(.115f+i*.048f))+P(1.171f,.65f);
                Shaft(i==1?3:1,key,key+Y*.012f,.017f);
            }
        }
        Block(0,P(1.119f,.778f),.861f,.109f,.335f,.02f);
        Block(2,P(1.176f,.725f),.456f,.017f,.034f);
        Beam(0,P(1.144f,.868f),P(1.426f,.971f),.16f,.085f);
        Shaft(1,P(1.165f,.659f),P(1.19f,.659f),.052f,24);
        Shaft(3,P(1.18f,.659f),P(1.218f,.659f),.043f,24);
        Console(Panel,.444f);
        return Finish("Bieżnia");
    }

    public Mesh Bike()
    {
        foreach(float z in new[]{-.623f,.644f})
        {
            Shaft(0,P(.07f,z)-X*.335f,P(.07f,z)+X*.335f,.05f,20);
            foreach(float s in Sides)
            {
                var x=X*s;
                Shaft(2,P(.07f,z)+x*.278f,P(.07f,z)+x*.366f,.07f,16);
                Shaft(3,P(.07f,z)+x*.275f,P(.07f,z)+x*.288f,.063f);
                Bolt(P(.07f,z)+x*.363f,x,.02f);
            }
        }
        Beam(0,P(.102f,-.635f),P(.102f,.637f),.132f,.095f,.018f);
        Beam(0,P(.12f,-.578f),Axis,.107f,.132f,.019f);
        Beam(0,P(.117f,.151f),P(.639f,-.256f),.114f,.113f,.018f);
        Beam(1,P(.581f,-.21f),P(.785f,-.369f),.066f,.068f);
        Beam(3,P(.589f,-.217f),P(.629f,-.248f),.121f,.119f);
        Beam(0,Axis,P(.799f,.432f),.099f,.118f,.019f);
        Beam(0,P(.421f,-.088f),P(.82f,.471f),.076f,.078f,.012f);
        Shaft(1,P(.551f,.107f),P(.787f,.082f),.019f);
        Shaft(3,P(.765f,.088f),P(.823f,.073f),.038f,20);
        Block(1,P(.763f,-.407f),.063f,.042f,.205f);
        Block(3,P(.788f,-.461f),.178f,.026f,.182f);
        Block(2,P(.811f,-.468f),.197f,.058f,.178f,.016f);
        Beam(2,P(.805f,-.421f),P(.748f,-.301f),.086f,.047f);
        Beam(0,P(.784f,.425f),P(1.003f,.512f),.106f,.098f);
        Beam(1,P(.96f,.495f),P(1.236f,.469f),.061f,.065f);
        Beam(3,P(.983f,.504f),P(1.012f,.512f),.11f,.101f);
        Shaft(0,P(1.226f,.472f)-X*.185f,P(1.226f,.472f)+X*.185f,.031f);
        Beam(0,P(1.226f,.487f),P(1.385f,.623f),.064f,.048f);
        Console(EkranRoweru,.185f);
        foreach(float s in Sides)
        {
            var x=X*s;
            Beam(3,Axis+x*.049f,P(.768f,.406f)+x*.049f,.008f,.032f);
            Beam(0,x*.076f+P(.119f,.604f),x*.076f+P(.875f,.46f),.037f,.066f);
            Bolt(Fly+x*.095f,x,.027f);
            var bar=P(1.317f,.45f);
            Shaft(0,P(1.223f,.47f)+x*.155f,bar+x*.206f,.025f);
            Shaft(2,bar+x*.19f,bar+x*.393f,.024f);
            Shaft(3,bar+x*.193f,bar+x*.206f,.026f);
            Shaft(1,bar+x*.39f,bar+x*.405f,.022f);
            Shaft(2,bar+x*.384f,bar+x*.384f+P(.049f,.212f),.022f);
            Shaft(3,bar+x*.384f+P(.046f,.2f),bar+x*.384f+P(.049f,.215f),.023f);
        }
        Beam(2,Axis+X*.053f,Fly+X*.053f,.03f,.132f,.012f);
        return Finish("Rama");
    }
    public Mesh Wheel()
    {
        var o=P(0,0);
        Turn(1,o,X,56,.238f,-.037f,.27f,-.037f,.28f,-.027f,.28f,.027f,.27f,.037f,.238f,.037f,.238f,-.037f);
        Turn(3,o,X,56,.221f,-.04f,.251f,-.04f,.251f,.04f,.221f,.04f,.221f,-.04f);
        Turn(0,o,X,48,.199f,-.038f,.223f,-.038f,.223f,.038f,.199f,.038f,.199f,-.038f);
        Shaft(0,X*(-.054f),X*.054f,.083f,28);
        for(int i=0;i<8;i++)
        {
            float a=Mathf.PI*i*.25f;
            var r=P(Mathf.Cos(a),Mathf.Sin(a));
            var q=P(Mathf.Cos(a+.37f),Mathf.Sin(a+.37f));
            Beam(i==0?3:0,r*.056f,q*.21f,.05f,.04f);
        }
        Shaft(2,X*(-.102f),X*.102f,.036f);
        return Finish("Koło zamachowe");
    }
    public Mesh Crank()
    {
        Shaft(0,X*(-.084f),X*.084f,.101f,32);
        Shaft(3,X*(-.087f),X*.087f,.082f,28);
        Shaft(1,X*(-.11f),X*.11f,.048f,24);
        foreach(float s in Sides)
        {
            var x=X*s;
            Beam(2,x*.109f,x*.109f-Y*(s*.217f),.035f,.041f);
            Shaft(1,x*.105f-Y*(s*.217f),Pedal(s),.013f);
            Bolt(x*.124f,x,.022f);
        }
        return Finish("Korba");
    }
    public Mesh Platform()
    {
        Block(0,P(0,0),.146f,.029f,.123f);
        Block(2,P(.014f,0),.144f,.008f,.117f);
        for(int i=-2;i<=2;i++)Block(1,P(.018f,i*.021f),.138f,.004f,.005f);
        Block(3,P(-.001f,-.062f),.081f,.012f,.004f);
        return Finish("Pedał");
    }
    Mesh Finish(string title)
    {
        var mesh=new Mesh{name=title};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=indices.Length;
        for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        return mesh;
    }
    public Mesh Dumbbell(int size)
    {
        float r=.074f+size*.011f;
        Shaft(1,Z*(-.131f),Z*.131f,.021f,16);
        for(int i=-5;i<=5;i++)Shaft(0,Z*(i*.014f),Z*(i*.014f+.003f),.0218f,12);
        foreach(float s in Sides)
        {
            var axis=Z*s;
            Shaft(1,axis*.085f,axis*.123f,.034f,16);
            Turn(2,P(0,0),axis,12,0,.103f,r-.012f,.103f,r,.115f,r,.178f,r-.012f,.19f,0,.19f);
            Turn(3,P(0,0),axis,12,r+.001f,.142f,r+.001f,.155f);
            Turn(0,P(0,0),axis,20,0,.19f,r*.67f,.19f,r*.61f,.195f,0,.195f);
            Shaft(1,axis*.194f,axis*.197f,.025f,16);
            Shaft(3,axis*.197f,axis*.199f,.017f,16);
        }
        return Finish("Hantla");
    }
    public Mesh Kettlebell(int size)
    {
        float r=.081f+size*.005f;
        Turn(0,P(0,0),Y,20,0,0,r*.66f,0,r*.88f,.022f,r,.068f,r*.96f,.106f,r*.76f,.149f,r*.5f,.167f,0,.168f);
        Turn(2,P(0,0),Y,20,0,0,r*.69f,0,r*.92f,.023f,r*.94f,.031f);
        Turn(3,P(0,0),Y,20,r*.985f,.101f,r*.925f,.116f);
        Shaft(1,P(.256f,-.073f),P(.256f,.073f),.013f);
        foreach(float s in Sides)
        {
            var a=P(.256f,.069f*s);var b=P(.23f,.097f*s);
            Shaft(1,a,b,.0135f);
            Shaft(1,b,P(.14f,.053f*s),.014f);
            Shaft(3,P(.167f,.066f*s),P(.18f,.072f*s),.016f);
        }
        return Finish("Kettlebell");
    }
}
