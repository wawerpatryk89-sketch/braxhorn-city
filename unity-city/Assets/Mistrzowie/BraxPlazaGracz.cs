using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Braxhorn.Plaza;

[DefaultExecutionOrder(100)]
public sealed class BraxPlazaGracz : MonoBehaviour
{
    public static readonly string[] Poses={"Postoj","Pchanie","Spacer","Obsluga","Podanie"};
    public GameObject luca;
    public AnimationClip[] clips;
    BraxPlaza place;
    BraxGymPlayer user;
    BraxSprzedawcaGlos glosLuki;
    BraxPlaza.Guest guest;
    Transform seat;
    string mode;
    int active=-1;
    float time;
    void Awake()
    {
        place=GetComponent<BraxPlaza>();
        glosLuki=GetComponentInChildren<BraxSprzedawcaGlos>(true);
        guest=new BraxPlaza.Guest{id="MM_local",local=true};
        place.guests=new[]{guest};
    }
    void OnEnable()
    {
        place.PoseChanged+=OnPose;
        place.PhotoRequested+=OnPhoto;
    }
    void OnDisable()
    {
        if(!place)return;
        if(seat)place.Stand(guest);
        place.PoseChanged-=OnPose;
        place.PhotoRequested-=OnPhoto;
    }
    void OnPose(BraxPlaza.Guest g,string kind,Transform anchor,bool enter)
    {
        if(g!=guest)return;
        seat=enter?anchor:null;mode=kind;
        if(!user)return;
        var pose=!enter?BraxPose.Mode.None:
            kind=="lie"||kind=="vip"?BraxPose.Mode.Lie:
            kind=="seat"||kind=="swing"?BraxPose.Mode.Sit:BraxPose.Mode.None;
        BraxPose.Get(user).Set(pose,seat);
    }
    void OnPhoto(BraxPlaza.Guest g,Transform anchor)
    {
        if(g!=guest || !user || !anchor)return;
        StartCoroutine(ZapiszWidok());
    }
    IEnumerator ZapiszWidok()
    {
        yield return new WaitForEndOfFrame();
        Texture2D obraz=null;
        try
        {
            int w=Screen.width,h=Screen.height;
            obraz=new Texture2D(w,h,TextureFormat.RGB24,false);
            obraz.ReadPixels(new Rect(0,0,w,h),0,0,false);
            var png=obraz.EncodeToPNG();
            if(png==null || png.Length==0)throw new IOException("Pusty obraz");
            string file="BRAXHORN_Widok_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".png";
            File.WriteAllBytes(Path.Combine(Application.persistentDataPath,file),png);
            BraxChampionsGry.Pokaz("Zdjęcie • "+file);
        }
        catch(Exception e)
        {
            Debug.LogWarning("BRAXHORN • błąd zapisu zdjęcia: "+e);
            BraxChampionsGry.Pokaz("Nie udało się zapisać zdjęcia");
        }
        finally
        {
            if(obraz)Destroy(obraz);
        }
    }
    void Update()
    {
        var p=BraxChampionsGry.Gracz;
        if(glosLuki)glosLuki.sluchacz=p?p.transform:null;
        if(p && (p.Martwy || p.Swimming || p.championsCar || p.seat || p.vessel))p=null;
        if(!ReferenceEquals(user,p))
        {
            if(seat)place.Stand(guest);
            user=p;
            guest.root=p?p.transform:null;
            guest.pauseWhileSeated=p?new Behaviour[]{p}:Array.Empty<Behaviour>();
        }
        if(!luca || !place.Ready)return;
        int index=Array.IndexOf(Poses,place.BiezacaPoza);
        if(index<0)return;
        if(active!=index){active=index;time=0;}
        var clip=clips[index];
        time+=Time.deltaTime;
        if(clip.length>0) clip.SampleAnimation(luca,active==4?Mathf.Min(time,clip.length):Mathf.Repeat(time,clip.length));
    }
    void LateUpdate()
    {
        if(!user || !seat)return;
        if(mode=="vip" || mode=="lie")
            user.transform.SetPositionAndRotation(seat.position+Vector3.up*.12f+seat.forward*.9f,Quaternion.LookRotation(Vector3.up,-seat.forward));
        else if(mode=="seat" || mode=="swing")
            user.transform.SetPositionAndRotation(seat.position-Vector3.up*1.06f-seat.forward*.1f,seat.rotation);
    }
}
