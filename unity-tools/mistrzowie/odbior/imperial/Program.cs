using System;
using static BraxImperialTrasa;

// Bez Unity. Przejazd rzeczywistą funkcją C# co najwyżej 1 cm na próbkę.
// Obrys kontrolny jest szerszy i dłuższy od obrysu nadwozia.
float min=float.MaxValue;
var ostatni=(PostojX,PostojZ);
int n=(int)Math.Ceiling(Dlugosc*100);
for(int i=0;i<=n;i++)
{
    Pozycja(Dlugosc*i/n,out float x,out float y,out float z,out float yaw,out float pitch);
    if(!float.IsFinite(x+y+z+yaw+pitch) || y<0 || y>.184f || Math.Abs(pitch)>3.1f)
        throw new Exception("Profil rampy");
    if(Math.Abs(x-ostatni.Item1)>.0103f || Math.Abs(z-ostatni.Item2)>.0103f)
        throw new Exception("Nieciągłość trasy");
    ostatni=(x,z);
    if((i==0 || i==n) && (Math.Abs(x-PostojX)>.001f || Math.Abs(z-PostojZ)>.001f || Math.Abs(yaw-(i==0?-90:270))>.001f))
        throw new Exception("Stanowisko VIP");
    float a=yaw*MathF.PI/180f,s=MathF.Sin(a),c=MathF.Cos(a);
    void Przeszkoda(float px,float pz,float hx,float hz)
    {
        // Twierdzenie o osi rozdzielającej, prostokąt samochodu i prostokąt przeszkody.
        const float bok=1.25f,dl=4.24f;
        float dx=x-px,dz=z-pz,absS=Math.Abs(s),absC=Math.Abs(c);
        float odstep=Math.Max(
            Math.Max(Math.Abs(dx)-hx-bok*absC-dl*absS,Math.Abs(dz)-hz-bok*absS-dl*absC),
            Math.Max(Math.Abs(dx*c-dz*s)-bok-hx*absC-hz*absS,Math.Abs(dx*s+dz*c)-dl-hx*absS-hz*absC));
        if(odstep<.1f)throw new Exception($"Za blisko {px}, {pz} przy {x}, {z}, zapas {odstep}");
        min=Math.Min(min,odstep);
    }
    foreach(float strona in new[]{-1f,1f})
        Przeszkoda(PostojX,PostojZ+strona*2.55f,5.405f,.155f); // liny i podstawy słupków
    for(int j=0;j<11;j++)Przeszkoda(1042f+6.2f*j,311.9f,.1f,.1f);
    Przeszkoda(1053.5f,308.5f,1.2f,1.2f); // granitowa donica
    Przeszkoda(1090.84f,303.6f,2.64f,1.6f); // portal
    Przeszkoda(1106f,309.5f,3.5f,.35f);
    Przeszkoda(1073.455f,319.1f,.6f,.6f); // latarnia Z330
    Przeszkoda((Powrot+Wyjazd)/2f,316.5f,(Powrot-Wyjazd)/2f-PolSzerokosciWjazdu,3.5f);
    Przeszkoda(Wyjazd-PolSzerokosciWjazdu-10f,316.5f,10f,3.5f);
    Przeszkoda(Powrot+PolSzerokosciWjazdu+10f,316.5f,10f,3.5f);
}
Console.WriteLine($"Imperial {Dlugosc:F2} m | {n+1} próbek | prześwit co najmniej {min:F3} m");
