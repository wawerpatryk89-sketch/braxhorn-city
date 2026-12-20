using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Seating, service rooms and live mirrors. The bar furniture and bottles come from Blender.
public static partial class BraxChampionsE1
{
    static Material woodFloor,cloakFloor,slatWood,benchOak,quiltRed,leatherBlack,marbleWallWhite,marbleWallBlack,stoneBasin;
    static Transform mirrorGroup;
    public static int LiveMirrors,Seats;

    static void PremiumMaterials()
    {
        // Leather013 is a deep oxblood quilt (35,7,4): a little lifted, still red (no brown); Leather037 tinted to black hide
        // owner 10.11 23:20 ("podłoga ... całkowicie do zmiany" - billiards, bar, lounge, the passages): the board's own
        // material "Drewno (strefy wewn.)" - real oak planks (Poly Haven oak_wood_planks), smoked a shade darker as the board's
        // bar / billiards pictures; the cloakrooms: grey stone tiles in large format (granite_tile_04, neutral grey)
        woodFloor=Inside(Tex("interior_oak_planks","oak_wood_planks",2.2f,new Color(.50f,.44f,.42f)),.85f);
        // the board's "Drewno (strefy wewn.)" swatch: natural vertical wood slats on the hall walls (warm walnut, not black)
        slatWood=Inside(Tex("wall_walnut_slats","smoked_walnut_veneer",1.2f,new Color(1.0f,.92f,.86f)),.85f);
        benchOak=Inside(Tex("bench_oak_slats","oak_wood_planks",1.0f,new Color(.92f,.86f,.82f)),.85f);
        cloakFloor=Inside(Tex("cloakroom_stone_tiles","granite_tile_04",1.4f,new Color(.98f,1.03f,1.12f)),.85f);
        quiltRed=Inside(BraxChampionsFoundation.LibraryAcg("e1_quilted_leather_oxblood","Leather013",new Color(1.6f,1.0f,1.25f),.55f),.85f);
        leatherBlack=Inside(BraxChampionsFoundation.LibraryLeather("e1_leather_black_smooth",new Color(.30f,.52f,.70f)),.85f);
        marbleWallWhite=Inside(BraxChampionsFoundation.LibraryMarbleWhite("e1_white_marble_slabs",new Color(.97f,.97f,.98f),2.6f),BraxChampionsInteriorLight.Walls);
        marbleWallBlack=Inside(BraxChampionsFoundation.LibraryMarble("e1_black_marble_slabs",new Color(.92f,.92f,.95f),2.2f),BraxChampionsInteriorLight.Walls);
        stoneBasin=Inside(BraxChampionsFoundation.LibraryMarbleWhite("e1_white_stone_basin",new Color(.98f,.98f,.99f),.6f),.85f);
    }

    // ================================================================ live mirror (the region's planar reflection)
    // centre c on the glass (nominal), n = unit normal into the room (axis aligned), w x h; the caller builds the backing
    // 30 mm behind the glass (never closer: no flicker) and any halo / frame round it
    static void LiveMirror(string label,Vector3 c,Vector3 n,float w,float h,int texW=1024,int texH=512,float range=12f,float reach=18f)
    {
        if(!mirrorGroup)mirrorGroup=Group(root,"E1 lustra | żywe odbicie (BraxChampionsMirror)");
        var g0=BraxWnetrzaKit.Grupa;bool i0=BraxWnetrzaKit.Wnetrze;
        BraxWnetrzaKit.Grupa=mirrorGroup;BraxWnetrzaKit.Wnetrze=true;
        try{BraxChampionsMirror.Wall("E1 "+label,root.TransformPoint(c*K),root.rotation*n,w*K,h*K,null,range*K,reach*K,texW,texH);LiveMirrors++;}
        catch(System.Exception e){Debug.LogError("E1 live mirror "+label+" DO POPRAWKI: "+e.Message);}
        finally{BraxWnetrzaKit.Grupa=g0;BraxWnetrzaKit.Wnetrze=i0;}
    }

    // ================================================================ seats (BraxSeat: sit down on approach)
    static void Seat(float x,float surface,float z,Vector3 face,string label)
    {
        var g=new GameObject("Siedzisko "+label);g.transform.SetParent(cols,false);
        g.transform.localPosition=new Vector3(x,surface,z)*K;g.transform.localRotation=Quaternion.LookRotation(face);
        var s=g.AddComponent<BraxSeat>();s.label=label;s.surfaceY=root.TransformPoint(new Vector3(x,surface,z)*K).y;
        Seats++;
    }


    static void Stool(float x,float z,float height,Vector3 toward)
    {
        Col(x-.224f,x+.224f,FFL,FFL+height,z-.224f,z+.224f,"hoker");
        Seat(x,FFL+height,z,toward,"HOKER");
    }
    static void Pouf(float x,float z,float height,Vector3 toward,float radius)
    {
        Col(x-radius,x+radius,FFL,FFL+height,z-radius,z+radius,"pufa");
        Seat(x,FFL+height,z,toward,"PUFA");
    }

    static void Bar()
    {
        Col(21f,49f,FFL,FFL+5.02f,-15.93f,-14.84f,"zaplecze baru");
        Col(20.95f,49.05f,FFL,FFL+1.047f,-18.47f,-17.46f,"bar");
        LiveMirror("bar mirror wall",new Vector3(35f,FFL+1.986f,-15.315f),Vector3.back,27.2f,2.474f,2048,256,16f,22f);
        for(int i=0;i<25;i++)Stool(21.792f+1.102f*i,-18.967f,.826f,Vector3.forward);
    }

    static void Lounge()
    {
        for(int k=0;k<6;k++)
        {
            float x=14.5f+7.6f*k;
            Col(x-.55f,x+.55f,FFL,FFL+.5f,-22.26f,-21.16f,"stolik");
            foreach(float sign in new[]{-1f,1f})
            {
                float z=-21.779f+1.356f*sign;
                Col(x-1.30f,x+1.30f,FFL,FFL+.95f,z-.41f,z+.41f,"sofa");
                foreach(float dx in new[]{-.86f,0,.86f})Seat(x+dx,FFL+.483f,z,Vector3.back*sign,"SOFA");
                Pouf(x+1.857f*sign,-21.69f,.495f,Vector3.left*sign,.36f);
            }
        }
    }

    // changing-room bench: oak slats on a black steel frame (seat 45 cm), along x, centre (x, z)
    static void SlatBench(float x,float z,float len)
    {
        for(int i=0;i<5;i++){float dz=-.18f+i*.09f;RB(benchOak,x-len*.5f,x+len*.5f,FFL+.42f,FFL+.45f,z+dz-.035f,z+dz+.035f,.008f,false,2);}
        foreach(float s in new[]{-1f,1f})
        {
            float lx=x+s*(len*.5f-.15f);
            B(black,lx-.025f,lx+.025f,FFL,FFL+.42f,z-.20f,z-.16f);B(black,lx-.025f,lx+.025f,FFL,FFL+.42f,z+.16f,z+.20f);
            B(black,lx-.025f,lx+.025f,FFL+.38f,FFL+.42f,z-.20f,z+.20f);
        }
        B(black,x-len*.5f+.15f,x+len*.5f-.15f,FFL+.38f,FFL+.42f,z-.02f,z+.02f);
        Col(x-len*.5f,x+len*.5f,FFL,FFL+.45f,z-.22f,z+.22f,"ławka");
        foreach(float u in new[]{-.6f,0f,.6f})Seat(x+u,FFL+.45f,z,Vector3.back,"ŁAWKA");
    }

    // ================================================================ TOILETS M / K (x a..b, z 15.1..24.7)
    static void Toilets()
    {
        const float z0=15.1f,z1=24.7f,t=.012f,yc=FFL+2.85f,front=23.0f;
        foreach(var (a,b,men,tag) in new[]{(-22.4f,-15.1f,true,"M"),(-14.9f,-7.6f,false,"K")})
        {
            float wa=a+t,wb=b-t;
            // floor: black marble slabs; walls: white marble slabs, the vanity wall in black marble (12 mm, to above the ceiling)
            B(hallFloor,a,b,SlabTop,FFL,z0,z1);
            FaceRun(marbleWallBlack,true,a,1f,z0,z1,FFL,yc+.30f,t);
            FaceRun(marbleWallWhite,true,b,-1f,z0,z1,FFL,yc+.30f,t);
            FaceRun(marbleWallWhite,false,z0,1f,wa,wb,FFL,yc+.30f,t);
            FaceRun(marbleWallWhite,false,z1,-1f,wa,wb,FFL+1.12f,yc+.30f,t);
            // dropped ceiling: white, a 15 cm shadow gap round it with the light cove (warm LED line above the gap)
            B(ceilWhite,wa+.15f,wb-.15f,yc,yc+.05f,z0+t+.15f,z1-t-.15f);
            B(lampWarm,wa,wb,yc+.12f,yc+.135f,z0+t,z0+t+.15f);B(lampWarm,wa,wb,yc+.12f,yc+.135f,z1-t-.15f,z1-t);
            B(lampWarm,wa,wa+.15f,yc+.12f,yc+.135f,z0+t+.15f,z1-t-.15f);B(lampWarm,wb-.15f,wb,yc+.12f,yc+.135f,z0+t+.15f,z1-t-.15f);
            B(ceilWhite,wa,wb,yc+.135f,yc+.16f,z0+t,z1-t);                                                     // the cove's top
            // light slots: over the vanity, over the cubicle fronts, over the urinals / the room
            void Slot(float xa,float xb,float za,float zb){B(black,xa,xb,yc-.03f,yc,za,zb);B(lampWarm,xa+.015f,xb-.015f,yc-.042f,yc-.03f,za+.015f,zb-.015f);FinishItems++;}
            Slot(wa+.38f,wa+.48f,16.1f,20.3f);Slot(wa+.6f,wb-.6f,front-.75f,front-.65f);Slot(wb-.75f,wb-.65f,16.3f,20.4f);
            Sprinkler((a+b)*.5f,yc,19.5f);Smoke((a+b)*.5f+.8f,yc,17.5f);
            // vanity: floating white marble slab 12 cm on hidden brackets, warm light under it, three stone vessel basins,
            // wall spouts, pump dispensers
            float vz0=16.0f,vz1=20.4f,vt=FFL+.92f;
            RB(marbleWhite,wa,wa+.56f,vt-.12f,vt,vz0,vz1,.012f,true,2);
            B(lampWarm,wa+.08f,wa+.50f,vt-.134f,vt-.12f,vz0+.10f,vz1-.10f);
            for(int k=0;k<3;k++)
            {
                float bz=vz0+.75f+k*1.45f,bx=wa+.30f;
                m.Lathe(stoneBasin,new Vector3(bx,vt,bz),new[]{new Vector2(.09f,0),new Vector2(.16f,.012f),new Vector2(.198f,.05f),new Vector2(.21f,.10f),new Vector2(.21f,.12f),
                    new Vector2(.197f,.12f),new Vector2(.19f,.075f),new Vector2(.14f,.035f),new Vector2(.035f,.024f),new Vector2(0,.024f)},40,Quaternion.identity,false,false);
                m.Cylinder(steelPolished,new Vector3(bx,vt+.024f,bz),.032f,.003f,20,Quaternion.identity,true,false);
                // wall spout under the mirror: rosette, spout over the bowl, the lever above
                var w0=new Vector3(wa,vt+.22f,bz);
                m.Cylinder(steelPolished,w0,.032f,.012f,24,Quaternion.Euler(0,0,-90),true,false);
                m.Tube(steelPolished,w0+Vector3.right*.01f,w0+Vector3.right*.25f,.011f,14);
                m.Cylinder(steelPolished,w0+new Vector3(.25f,-.02f,0),.012f,.02f,12,Quaternion.identity,false,true);
                m.Cylinder(steelPolished,w0+new Vector3(0,.10f,0),.022f,.012f,20,Quaternion.Euler(0,0,-90),true,false);
                m.Tube(steelPolished,w0+new Vector3(.012f,.10f,0),w0+new Vector3(.07f,.13f,0),.006f,8);
                // pump dispenser on the slab
                var dp=new Vector3(wa+.12f,vt,bz+.36f);
                m.Lathe(steelPolished,dp,new[]{new Vector2(0,0),new Vector2(.032f,0),new Vector2(.034f,.01f),new Vector2(.034f,.15f),new Vector2(.03f,.165f),new Vector2(.012f,.17f),new Vector2(.01f,.20f),new Vector2(0,.20f)},20,Quaternion.identity,true,true);
                m.Tube(steelPolished,dp+Vector3.up*.195f,dp+new Vector3(.055f,.19f,0),.006f,8);
            }
            // backlit live mirror 4.4 x 1.1 m, glass 30 mm off the marble, a warm halo round it
            float my0=vt+.35f,my1=my0+1.10f;
            B(lampWarm,wa,wa+.012f,my0-.02f,my1+.02f,vz0-.02f,vz1+.02f);
            LiveMirror("WC "+tag+" vanity",new Vector3(wa+.042f,(my0+my1)*.5f,(vz0+vz1)*.5f),Vector3.right,vz1-vz0,my1-my0,1024,256,9f,12f);
            // recessed stainless towel / waste unit and a hand dryer by the vanity
            RB(steelPolished,wa,wa+.02f,FFL+.25f,FFL+1.65f,21.0f,21.5f,.006f,true,2);
            B(black,wa+.02f,wa+.032f,FFL+1.42f,FFL+1.45f,21.08f,21.42f);B(black,wa+.02f,wa+.032f,FFL+.55f,FFL+.75f,21.08f,21.42f);
            m.RoundedBox(steelPolished,new Vector3(wa+.10f,FFL+1.05f,22.05f),new Vector3(.20f,.62f,.30f),.05f,3);
            // cubicles: full-height black lacquer partitions on polished feet, full-height doors that open, wall-hung pans
            // on the black marble duct with the flush plate, a paper holder, brush, bin, hook in every cubicle
            const int n=5;float w=(b-a-.2f)/n;
            B(marbleWallBlack,wa,wb,FFL,FFL+1.12f,24.45f,z1,true);
            RB(marbleWhite,wa,wb,FFL+1.12f,FFL+1.15f,24.42f,z1,.006f,false,2);
            for(int i=0;i<=n;i++)
            {
                float px=a+.1f+i*w;
                RB(lacquer,px-.02f,px+.02f,FFL+.12f,FFL+1.16f,front,24.43f,.008f,true,2);
                RB(lacquer,px-.02f,px+.02f,FFL+1.16f,FFL+2.45f,front,z1-t,.008f,true,2);
                m.Cylinder(steelPolished,new Vector3(px,FFL,front+.10f),.022f,.12f,14);m.Cylinder(steelPolished,new Vector3(px,FFL,24.3f),.022f,.12f,14);
            }
            for(int i=0;i<n;i++)
            {
                float cx=a+.1f+(i+.5f)*w;
                RB(lacquer,cx-w*.5f+.02f,cx-.36f,FFL+.12f,FFL+2.45f,front-.02f,front+.02f,.008f,true,2);
                RB(lacquer,cx+.36f,cx+w*.5f-.02f,FFL+.12f,FFL+2.45f,front-.02f,front+.02f,.008f,true,2);
                RB(lacquer,cx-.36f,cx+.36f,FFL+2.33f,FFL+2.45f,front-.02f,front+.02f,.008f,false,2);
                Door("E1_WC_"+tag+"_"+(i+1),"E1 WC "+tag+" kabina "+(i+1),cx,FFL+.12f,front,0f,.70f,2.20f,false,lacquer);
                Toilet(cx,24.45f);
                m.Cylinder(steelPolished,new Vector3(cx+w*.5f-.02f,FFL+.75f,24.05f),.055f,.12f,20,Quaternion.Euler(0,0,90),true,true);
                m.Cylinder(steelPolished,new Vector3(cx-w*.5f+.14f,FFL,24.2f),.05f,.38f,16,Quaternion.identity,true,false);
                m.Cylinder(steelPolished,new Vector3(cx+w*.5f-.17f,FFL,24.25f),.09f,.30f,20,Quaternion.identity,true,false);
                m.Cylinder(steelPolished,new Vector3(cx,FFL+1.75f,front+.02f),.012f,.06f,10,Quaternion.Euler(90,0,0),true,false);
                FinishItems++;
            }
            if(men)for(int k=0;k<3;k++)
            {
                float uz=16.6f+k*.9f;Urinal(wb,uz,-1f);
                RB(lacquer,wb-.55f,wb,FFL+.55f,FFL+1.65f,uz+.43f,uz+.47f,.008f,true,2);
            }
            else m.RoundedBox(fixture,new Vector3(wb-.06f,FFL+.95f,17.0f),new Vector3(.12f,.55f,.85f),.04f,3);    // baby changing unit (folded)
            Plant(Group(root,"E1 WC "+tag+" roślina"),wa+.42f,z0+.48f,false);
        }
    }

    // ================================================================ linear light slots on the hall ceilings
    static void Slots(float x0,float x1,float z0,float z1,float y,float step,bool alongX,System.Func<float,float,bool> free=null,bool lights=true)
    {
        void Slot(float a,float b,float c)
        {
            if(alongX){B(black,a,b,y-.03f,y,c-.05f,c+.05f);B(lampWarm,a+.02f,b-.02f,y-.042f,y-.03f,c-.03f,c+.03f);}
            else{B(black,c-.05f,c+.05f,y-.03f,y,a,b);B(lampWarm,c-.03f,c+.03f,y-.042f,y-.03f,a+.02f,b-.02f);}
            FinishItems++;
        }
        float u0=alongX?x0:z0,u1=alongX?x1:z1,v0=alongX?z0:x0,v1=alongX?z1:x1;
        if(lights)for(float v=v0+step*.5f;v<v1-.3f;v+=step)
        {
            float start=float.NaN;
            for(float u=u0+.4f;;u+=.3f)
            {
                bool inside=u<=u1-.4f,f=inside&&(free==null||(alongX?free(u,v):free(v,u)));
                if(f){if(float.IsNaN(start))start=u;}
                else{if(!float.IsNaN(start)){float e=u-.3f;if(e-start>=.6f)Slot(start,e,v);start=float.NaN;}if(!inside)break;}
            }
        }
        for(float x=x0+1.6f;x<x1;x+=3.2f)for(float z=z0+1.6f;z<z1;z+=3.2f)if(free==null||free(x+.45f,z-.45f))Sprinkler(x+.45f,y,z-.45f,true);
        for(float x=x0+3.5f;x<x1;x+=7f)for(float z=z0+3.5f;z<z1;z+=7f)if(free==null||free(x-.6f,z+.6f))Smoke(x-.6f,y,z+.6f,true);
    }
}
