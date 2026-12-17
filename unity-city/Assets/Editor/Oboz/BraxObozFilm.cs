using System;
using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Process=System.Diagnostics.Process;
using ProcessStartInfo=System.Diagnostics.ProcessStartInfo;

// Editor only. Capture the same game view, overlays and audio as the camp.
// Does not open another scene, award a score, move a camera or start CI.
[InitializeOnLoad]
public static class BraxObozFilm
{
    const string Key="BRAXHORN.Oboz.Film.arm";
    const string MenuPath="BRAXHORN/Obóz/Nagraj przebieg w następnym Play Mode";
    const int Fps=30;
    static string folder,segment,prefix;
    static int previousFps,width,height,channels,rate,frames,index,previousFrame;
    static bool active,offline;
    static Texture2D image;
    static RenderTexture target;
    static int heatMask;
    static string executable="ffmpeg";
    static FileStream sound;
    static Process encoder;
    static float[] samples;
    static byte[] bytes;
    static BraxObozTrener director;

    static BraxObozFilm()
    {
        EditorApplication.playModeStateChanged+=State;
        AssemblyReloadEvents.beforeAssemblyReload+=Close;
    }
    [MenuItem(MenuPath)]
    static void Arm()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||Application.isBatchMode)return;
        if(SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);return;}
        using(var probe=Ffmpeg("-version",false))
            if(!Successful(probe,5000))throw new InvalidOperationException("Brak FFmpeg");
        SessionState.SetBool(Key,true);
        Debug.Log("OBÓZ · Nagrywanie włączone dla następnej sesji Play. Pozostaw aktywne okno Game.");
    }
    [MenuItem(MenuPath,true)]
    static bool Allowed()
    {
        Menu.SetChecked(MenuPath,SessionState.GetBool(Key,false));
        return !EditorApplication.isPlayingOrWillChangePlaymode&&!Application.isBatchMode;
    }
    static void State(PlayModeStateChange change)
    {
        if(change==PlayModeStateChange.ExitingPlayMode){Close();return;}
        if(change!=PlayModeStateChange.EnteredPlayMode||Application.isBatchMode||!SessionState.GetBool(Key,false))return;
        SessionState.SetBool(Key,false);
        folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","ObozFilmy",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
        index=0;active=true;EditorApplication.update+=Attach;
    }
    static void Attach()
    {
        if(!active||!EditorApplication.isPlaying){Close();return;}
        if(director)return;
        if(segment!=null){Close();return;}
        var coach=BraxObozTrener.Rezyser;
        if(!coach||!coach.gracz||coach.gameObject.scene.path!=BraxObozActors.ScenePath)return;
        director=coach;
        coach.StartCoroutine(Record(coach));
    }
    static IEnumerator Record(BraxObozTrener coach)
    {
        var end=new WaitForEndOfFrame();
        while(active&&coach&&coach==director)
        {
            yield return end;
            if(!active||!coach||coach!=director)yield break;
            try
            {
                if(!Advance(coach,coach.UjecieFilmu,null))continue;
                Frame();
            }
            catch(Exception ex){Debug.LogException(ex);Close();yield break;}
        }
    }
    static bool Advance(BraxObozTrener coach,string shot,Camera camera)
    {
        // Keep both tracks open over the two handoffs. A recording started
        // in the middle of a rotation is not a complete three-heat film.
        int heat=shot=="03_Start_1"?1:shot=="03_Start_2"?2:shot=="03_Start_3"?4:0;
        string key=heat!=0?"03_Bieg":shot;
        if(key!=segment)
        {
            Finish(!coach.PrzerwanyFilm);
            if(key!=null)Begin(key,camera);
        }
        if(segment==null)return false;
        heatMask|=heat;
        if(!coach.gracz||coach.gracz.Paused||Time.frameCount!=previousFrame+1)
            throw new InvalidOperationException("Przerwa w nagraniu lub zmiana okna Game");
        previousFrame=Time.frameCount;
        return true;
    }
    // WaitForEndOfFrame does not run in the batch Editor. Use the existing
    // camera after the game frame, at its actual aspect. No IMGUI or HUD.
    internal static void ReviewFrame(BraxObozTrener coach,string output,string shot)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Wymagany izolowany edytor");
        folder=output;
        executable=Path.GetFullPath(Path.Combine(output,"..","CampLifeReview","ffmpeg"));
        var camera=coach.gracz.view;
        if(!camera)throw new InvalidOperationException("Brak kamery obozu");
        if(!Advance(coach,shot,camera))return;
        var old=camera.targetTexture;var previous=RenderTexture.active;
        try
        {
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;
            Frame();
        }
        finally{camera.targetTexture=old;RenderTexture.active=previous;}
    }
    internal static void AbortReview()=>Finish(false);
    // Uruchom zegar audio przed pierwszym Update. Na maszynie renderującej
    // programowo pierwszy kadr może trwać dłużej niż cały sygnał budzika.
    internal static void PrepareReviewAudio()
    {
        if(!Application.isBatchMode||offline)return;
        offline=AudioRenderer.Start();
        if(!offline)throw new InvalidOperationException("Nie uruchomiono nagrywania dźwięku przed pobudką");
    }
    static bool Successful(Process process,int timeout)
    {
        if(process.WaitForExit(timeout))return process.ExitCode==0;
        if(!process.HasExited)process.Kill();
        process.WaitForExit(5000);
        return false;
    }
    static Process Ffmpeg(string args,bool pipe)
    {
        var psi=new ProcessStartInfo(executable,"-hide_banner -loglevel error -nostdin -n "+args)
        {UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=pipe};
        if(folder!=null&&Directory.Exists(folder))psi.WorkingDirectory=folder;
        return Process.Start(psi);
    }
    static void Begin(string key,Camera camera)
    {
        Directory.CreateDirectory(folder);
        heatMask=0;
        width=Screen.width;height=Screen.height;
        if(camera)
        {
            height=Mathf.Min(1080,Mathf.RoundToInt(1920f/camera.aspect));
            width=Mathf.RoundToInt(height*camera.aspect);
        }
        if(width<2||height<2)throw new InvalidOperationException("Brak obrazu Game");
        var mode=AudioSettings.GetConfiguration().speakerMode;
        channels=mode==AudioSpeakerMode.Stereo?2:mode==AudioSpeakerMode.Mono?1:0;
        rate=AudioSettings.outputSampleRate;
        if(channels==0||rate<8000||!BitConverter.IsLittleEndian)throw new InvalidOperationException("Wymagane mono lub stereo PCM LE");
        previousFps=Time.captureFramerate;Time.captureFramerate=Fps;
        segment=key;prefix=(++index).ToString("D2")+"_D"+BraxObozPlan.Dzien+"_"+key;
        frames=0;previousFrame=Time.frameCount-1;
        if(!offline)offline=AudioRenderer.Start();
        if(!offline)throw new InvalidOperationException("AudioRenderer nie wystartował");
        if(camera)target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
        image=new Texture2D(width,height,TextureFormat.RGB24,false);
        sound=new FileStream(Path.Combine(folder,prefix+".f32"),FileMode.CreateNew,FileAccess.Write);
        encoder=Ffmpeg($"-f rawvideo -pixel_format rgb24 -video_size {width}x{height} -framerate {Fps} -i pipe:0 "+
            $"-vf vflip,pad=ceil(iw/2)*2:ceil(ih/2)*2 -c:v libx264 -preset veryfast -crf 15 -pix_fmt yuv420p {prefix}.video.mkv",true);
    }
    static void Frame()
    {
        if((!target&&(Screen.width!=width||Screen.height!=height))||AudioSettings.outputSampleRate!=rate)
            throw new InvalidOperationException("Zmiana formatu w trakcie ujęcia");
        int n=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
        using(var pcm=new NativeArray<float>(n,Allocator.Temp))
        {
            if(!AudioRenderer.Render(pcm))throw new InvalidOperationException("Błąd renderowania dźwięku");
            if(n>0)
            {
                if(samples==null||samples.Length!=n){samples=new float[n];bytes=new byte[4*n];}
                pcm.CopyTo(samples);Buffer.BlockCopy(samples,0,bytes,0,bytes.Length);sound.Write(bytes,0,bytes.Length);
            }
        }
        image.ReadPixels(new Rect(0,0,width,height),0,0,false);
        var rgb=image.GetRawTextureData();
        encoder.StandardInput.BaseStream.Write(rgb,0,rgb.Length);frames++;
    }
    static void Finish(bool complete=true)
    {
        if(segment==null)
        {
            if(!complete&&offline){AudioRenderer.Stop();offline=false;}
            return;
        }
        if(segment=="03_Bieg"&&heatMask!=7)complete=false;
        segment=null;
        if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);target=null;}
        Time.captureFramerate=previousFps;
        if(offline){AudioRenderer.Stop();offline=false;}
        if(image)UnityEngine.Object.DestroyImmediate(image);
        long size=sound?.Length??0;sound?.Dispose();sound=null;
        var video=encoder;encoder=null;
        if(video==null)return;
        using(video)
        {
            video.StandardInput.Close();
            if(!Successful(video,30000))throw new IOException("Błąd kodera wideo");
        }
        double drift=Math.Abs(size/(4.0*channels*rate)-frames/(double)Fps);
        bool niepelne=!complete||frames==0||size==0||drift>.12;
        string destination=folder;
        if(niepelne)
        {
            Debug.LogWarning("OBÓZ · niepełne ujęcie "+prefix+" · pozostawiono ścieżki źródłowe");
            if(!Application.isBatchMode||frames==0)return;
            // Oddzielnie od czterech wymaganych filmów. Przerwane nagranie
            // zachowuje się w artefakcie również po wyjściu z Play Mode.
            destination=Path.Combine(folder,"Niepelne");
            Directory.CreateDirectory(destination);
            if(size==0||drift>.12)
            {
                File.Copy(Path.Combine(folder,prefix+".video.mkv"),Path.Combine(destination,prefix+".video.mkv"));
                if(size>0)File.Copy(Path.Combine(folder,prefix+".f32"),Path.Combine(destination,prefix+$".{rate}Hz-{channels}ch.f32"));
                return;
            }
        }
        // FFmpeg 7 can wait forever for end-of-stream with infinite apad
        // and stream-copied video. Bound the mix in samples per channel.
        long sampleCount=((long)rate*frames+Fps/2)/Fps;
        using(var mux=Ffmpeg($"-i {prefix}.video.mkv -f f32le -ar {rate} -ac {channels} -i {prefix}.f32 "+
            $"-map 0:v -map 1:a -c:v copy -c:a aac -b:a 192k -af apad=whole_len={sampleCount},atrim=end_sample={sampleCount} -movflags +faststart -f mp4 {prefix}.partial",false))
        {
            if(!Successful(mux,60000))throw new IOException("Błąd łączenia obrazu z dźwiękiem");
        }
        File.Move(Path.Combine(folder,prefix+".partial"),Path.Combine(destination,prefix+".mp4"));
        Debug.Log($"OBÓZ · {destination}/{prefix}.mp4 · {frames} klatek · {width}x{height}");
    }
    static void Close()
    {
        active=false;director=null;EditorApplication.update-=Attach;
        Finish(false);
    }
}
