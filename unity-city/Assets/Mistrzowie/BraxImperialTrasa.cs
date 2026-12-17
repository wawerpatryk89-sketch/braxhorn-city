using System;

// Obrys Imperial 8,358 × 2,392 m. Dwa łuki styczne do podjazdu salonu i prawego pasa Z330.
// Metry sprzed skalowania miasta przez K. Ta sama geometria w generatorze i podczas jazdy.
public static class BraxImperialTrasa
{
    public const float PostojX=1080.2f, PostojZ=307.9f, Wyjazd=1062.9f, Powrot=1095.4f;
    public const float PolSzerokosciWjazdu=4.2f;
    const float R=8.4f, Lewy=Wyjazd+R, Prawy=Powrot-R, Odcinek=Prawy-Lewy;
    const float Luk=(float)Math.PI*R;
    public const float Dlugosc=2*(Luk+Odcinek);
    public const float Predkosc=3.5f, Przyspieszenie=1.3f;

    public static float Skret(float droga)
    {
        float s=droga-(PostojX-Lewy);
        if(s>Luk+Odcinek*.5f)s-=Luk+Odcinek;
        float faza=Math.Max(0,Math.Min(1,Math.Min(s,Luk-s)+.5f));
        return faza*(float)(Math.Atan2(5.6,R)*180/Math.PI);
    }

    static float Nawierzchnia(float z)
    {
        // Profil BraxChampionsDriveMouth.Spec.H, od granitu salonu do asfaltu.
        if(z<=313f)return .18f;
        if(z<=317f)return .18f-.005f*(z-313f);
        return z<320f?.16f*(320f-z)/3f:0f;
    }

    public static void Pozycja(float droga,out float x,out float y,out float z,out float azymut,out float nachylenie)
    {
        droga=Math.Max(0,Math.Min(droga,Dlugosc));
        float s=droga-(PostojX-Lewy);
        if(s<=0){x=Lewy-s;z=PostojZ;azymut=-90;}
        else if(s<Luk)
        {
            float a=s/R;
            x=Lewy-R*(float)Math.Sin(a);z=PostojZ+R*(1-(float)Math.Cos(a));azymut=-90+180*s/Luk;
        }
        else if(s<=Luk+Odcinek){x=Lewy+(s-Luk);z=PostojZ+2*R;azymut=90;}
        else if(s<2*Luk+Odcinek)
        {
            s-=Luk+Odcinek;
            float a=s/R;
            x=Prawy+R*(float)Math.Sin(a);z=PostojZ+R*(1+(float)Math.Cos(a));azymut=90+180*s/Luk;
        }
        else{x=PostojX+(Dlugosc-droga);z=PostojZ;azymut=270;}
        const float polRozstawu=2.8f;
        float dz=polRozstawu*(float)Math.Cos(azymut*Math.PI/180);
        float przod=Nawierzchnia(z+dz),tyl=Nawierzchnia(z-dz);
        y=.003f+(przod+tyl)*.5f;
        nachylenie=(float)(Math.Atan2(tyl-przod,2*polRozstawu)*180/Math.PI);
    }
}
