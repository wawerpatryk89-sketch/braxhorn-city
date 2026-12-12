// One accepted input per swing. Only started actions can advance a chain.
// Pure logic shared with the offline tests, independent of rendering and FPS.
public sealed class BraxObozSeria
{
    int hands;
    float left;
    public bool Active => hands>0;
    public void Reset(){hands=0;left=0f;}
    public void Tick(float seconds)
    {
        if((left-=seconds)<=0f)Reset();
    }
    public string Select(bool kick,float x,float y)
    {
        if(kick)
        {
            if(x<-.5f)return "TEEP";
            return x>.5f || hands>=2 ? "HEAVY_KICK" : "LIGHT_KICK";
        }
        if(y<-.5f)return "UPPERCUT";
        if(x<-.5f)return "HOOK";
        return x>.5f || hands==1 ? "HEAVY_PUNCH" : "LIGHT_PUNCH";
    }
    public void Started(string id)
    {
        if(id=="LIGHT_PUNCH" || id=="HEAVY_PUNCH")
        {
            hands=hands==1 ? 2 : 1;
            left=1.12f;
        }
        else Reset();
    }
    public static bool CanQueue(float remaining,float rate)
        => rate>0f && remaining>=0f && remaining<=.18f*rate;
    public static float StopAtOpponent(int side,float x,float other,float gap)
        => side==0 ? System.Math.Min(x,other-gap) : System.Math.Max(x,other+gap);
}
