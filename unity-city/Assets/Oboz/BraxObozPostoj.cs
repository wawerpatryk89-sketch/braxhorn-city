// A path recalculation can renumber corners without moving the character.
// Track the actor on the ground independently of the path solver and camera.
public struct BraxObozPostoj
{
    int odcinek;
    bool sledzony;
    float x, z, sekundy;
    public float Sekundy => sekundy;
    public bool MoznaPrzerwac => sekundy>=3f;
    public bool Stoi => sekundy>=9f;

    public void Sprawdz(int etap, float mx, float mz, float czasAktywny, bool wDrodze)
    {
        if(!wDrodze){this=default;return;}
        float dx=mx-x, dz=mz-z;
        if(!sledzony || etap!=odcinek || dx*dx+dz*dz>=.12f*.12f)
        {
            x=mx; z=mz; odcinek=etap; sledzony=true; sekundy=0f;
            return;
        }
        // Pause and app suspension must not count as a blocked doorway.
        if(czasAktywny>0f)sekundy+=System.Math.Min(czasAktywny,.5f);
    }
}
