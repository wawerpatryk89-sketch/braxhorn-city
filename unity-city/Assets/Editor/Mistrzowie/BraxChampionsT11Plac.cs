using System.Collections.Generic;
using UnityEngine;

public static partial class BraxChampionsCasinoT11
{
    const float SurfaceT11=.2485f;
    static Vector3 RoadT11(float x,float z,float rise=0f) => new Vector3(x,SurfaceT11+rise,z)*K;

    // One continuous sheet at the four former dead ends. Outer corner or a concave fillet
    // tangent to both straight edges. No decal covering a kerb, the triangle fan carries the wheels.
    static void ZakretT11(string id,float cx,float cz,float sx,float sz,float radius,bool outside)
    {
        const float edge=.18f;
        const int div=16;
        Vector3 P(float a,float r,float h=0f) => RoadT11(cx+sx*r*Mathf.Cos(a),cz+sz*r*Mathf.Sin(a),h);
        var deck=new List<Vector3>();var rim=new List<Vector3>();
        var ctr=outside ? RoadT11(cx,cz) : RoadT11(cx+sx*radius,cz+sz*radius);
        float r2=radius+(outside?edge:-edge);
        for(int i=0;i<div;i++) {
            float a=i*Mathf.PI*.5f/div,b=(i+1)*Mathf.PI*.5f/div;
            var x=P(a,radius);var y=P(b,radius);
            Up(deck,ctr,x,y);
            var z=P(b,r2);var w=P(a,r2);
            var lift=Vector3.up*(.14f*K);
            var c=(x+y+w+z)*.25f+lift*.5f;
            Quad(rim,c,x+lift,y+lift,z+lift,w+lift);
            Quad(rim,c,x,y,y+lift,x+lift);
            Quad(rim,c,w,z,z+lift,w+lift);
            // Exposed side of wearing course at the outside of a corner.
            var low=Vector3.down*(.041f*K);
            Quad(rim,c,w+low,z+low,z,w);
        }
        TriMesh("T11 asfalt | "+id,asphalt,deck,true);
        TriMesh("T11 granit | "+id,paving,rim,true);
    }
    static void T11Pierscien()
    {
        float top=SurfaceT11;
        void Plyta(string name,float x0,float x1,float z0,float z1)
            => GradedDrive(shell,"T11_"+name,asphalt,x0,x1,z0,z1,top,top,false);
        void Kraweznik(string name,float x0,float x1,float z0,float z1)
            => B(shell,name,paving,(x0+x1)*.5f,top+.07f,(z0+z1)*.5f,x1-x0,.14f,z1-z0,true,true);
        foreach (float s in new[]{-1f,1f})
        {
            // Rear lane was ending at x=49.5 while the flanks stopped at z=44.
            string suffix=s>0?"E":"W";
            Plyta("north_A_"+suffix,Mathf.Min(49.5f*s,52.9f*s),Mathf.Max(49.5f*s,52.9f*s),44,49.4f);
            Plyta("north_B_"+suffix,Mathf.Min(52.9f*s,56.5f*s),Mathf.Max(52.9f*s,56.5f*s),44,45.8f);
            ZakretT11("N"+suffix,52.9f*s,45.8f,s,1,3.6f,true);
            ZakretT11("N"+suffix+" inner",45.9f*s,40.4f,s,1,3.6f,false);
            Kraweznik("Fire lane OUTER concrete curb",s>0?56.5f:-56.68f,s>0?56.68f:-56.5f,s>0?-42f:-34.5f,45.8f);
        }
        Plyta("east_A",49.5f,51f,-47.5f,-37.5f);
        Plyta("east_B",51f,56.5f,-42f,-37.5f);
        ZakretT11("SE",51,-42,1,-1,5.5f,true);
        // Ramp and service lane split around a single narrow round-ended granite divider.
        var cap=new List<Vector3>();var wedge=new List<Vector3>();
        for(int i=0;i<16;i++)
        {
            Vector3 P(int k,float rise) => RoadT11(49.20f-.30f*Mathf.Cos(k*Mathf.PI/16f),-36.3f-.30f*Mathf.Sin(k*Mathf.PI/16f),rise);
            Vector3 F(int k)=>RoadT11(P(k,0).x/K,-37.5f);
            var a=P(i,0);var b=P(i+1,0);var h=Vector3.up*.14f*K;
            Up(wedge,F(i),F(i+1),b); Up(wedge,F(i),b,a);
            Up(cap,RoadT11(49.20f,-36.3f,.14f),a+h,b+h);
            Quad(cap,RoadT11(49.2f,-36.3f,.07f),a,b,b+h,a+h);
        }
        TriMesh("T11 | rozwidlenie B1",asphalt,wedge,true);
        TriMesh("T11 | czubek wyspy",paving,cap,true);
        Kraweznik("Garage driveway EAST concrete curb",48.90f,49.50f,-36.30f,-22.38f);
        Kraweznik("Fire lane INNER concrete curb east",49.32f,49.50f,-22.38f,40.4f);
        Kraweznik("Fire lane INNER concrete curb west",-49.5f,-49.32f,-34.5f,40.4f);
        // West entry, B1 and delivery bays.
        ZakretT11("west outer",-59.5f,-34.5f,1,-1,3f,false);
        ZakretT11("west inner",-46.5f,-34.5f,-1,-1,3f,false);
        ZakretT11("B1 west",36.35f,-34.3f,1,-1,3.2f,false);
        ZakretT11("south left",-25.6f,-49.6f,1,1,2.10f,false);
        ZakretT11("south right",-14.4f,-49.6f,-1,1,2.10f,false);
        ZakretT11("loading west",-26.2f,41,1,1,3,false);
        ZakretT11("loading east",-13.8f,41,-1,1,3,false);
        Kraweznik("Front driveway NORTH concrete curb west",-46.5f,-4.2f,-37.50f,-37.32f);
        Kraweznik("Front driveway NORTH concrete curb",4.2f,36.35f,-37.50f,-37.32f);
        Kraweznik("Garage driveway WEST concrete curb",39.37f,39.55f,-34.3f,-24);
        Kraweznik("Front driveway SOUTH concrete curb west",-59.8f,-25.6f,-47.68f,-47.50f);
        Kraweznik("Front driveway SOUTH concrete curb middle",-14.4f,-4.2f,-47.68f,-47.50f);
        Kraweznik("Front driveway SOUTH concrete curb",4.2f,51,-47.68f,-47.50f);
        Kraweznik("Rear service SOUTH concrete curb left",-45.9f,-26.2f,43.82f,44f);
        Kraweznik("Rear service SOUTH concrete curb right",-13.8f,45.9f,43.82f,44f);
        Kraweznik("Rear service NORTH concrete curb",-52.9f,52.9f,49.4f,49.58f);
        Kraweznik("Delivery corridor WEST concrete curb",-23.38f,-23.2f,28.15f,41);
        Kraweznik("Delivery corridor EAST concrete curb",-16.8f,-16.62f,28.15f,41);
        // Short, flush wayfinding on the garage approach only. Nothing in the drop-off walk.
        var arrows=new List<Vector3>();
        foreach (float s in new[]{-1f,1f})
        {
            Vector3 A(float u,float v)=>RoadT11(44.225f+s*2.25f+u,-30.6f+s*v,.006f);
            Up(arrows,A(0,1.58f),A(-.65f,.19f),A(.65f,.19f));
            Up(arrows,A(-.12f,.19f),A(.12f,.19f),A(.12f,-1.14f));
            Up(arrows,A(-.12f,.19f),A(.12f,-1.14f),A(-.12f,-1.14f));
        }
        TriMesh("B1 | kierunki jazdy",parkingPaint,arrows,false);
        for(int j=0;j<4;j++) B(trim,"B1 | oś wjazdu",parkingPaint,44.225f,top+.004f,-34.9f+j*3.35f,.104f,.008f,1.52f,false);
    }
}
