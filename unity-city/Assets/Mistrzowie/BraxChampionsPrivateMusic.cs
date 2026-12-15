using UnityEngine;

// Owner 13.12.2026: extract both supplied recordings and play that music in WAWER B2.
// Keeps the established room audio/volume channel. Playlist state belongs to this room,
// so the PULS club's independent static playlist is never reused or changed.
[DisallowMultipleComponent]
public sealed class BraxChampionsPrivateMusic : MonoBehaviour
{
    public BraxClaudeMuzyka muzyka;
    public AudioClip[] utwory = new AudioClip[0];
    public Bounds salaLokalnie;
    public Vector3[] glosnikiLokalnie = new Vector3[0];
    AudioSource source;
    int current;
    float lastTime;

    void Awake()
    {
        if (!muzyka) muzyka = GetComponent<BraxClaudeMuzyka>();
        if (!muzyka || utwory == null || utwory.Length == 0) { enabled = false; return; }
        current = NextAvailable(-1);
        if (current < 0) { enabled = false; return; }
        muzyka.utwor = utwory[current];
        Vector3 min = salaLokalnie.min, max = salaLokalnie.max;
        var world = new Bounds(transform.TransformPoint(min), Vector3.zero);
        for (int i = 0; i < 8; i++)
            world.Encapsulate(transform.TransformPoint(new Vector3((i & 1) == 0 ? min.x : max.x,
                (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z)));
        muzyka.wnetrze = world;
        if (glosnikiLokalnie != null && glosnikiLokalnie.Length > 0)
        {
            muzyka.glosniki = new Vector3[glosnikiLokalnie.Length];
            for (int i = 0; i < glosnikiLokalnie.Length; i++)
                muzyka.glosniki[i] = transform.TransformPoint(glosnikiLokalnie[i]);
        }
    }

    int NextAvailable(int after)
    {
        for (int offset = 1; offset <= utwory.Length; offset++)
        {
            int index = (after + offset) % utwory.Length;
            if (utwory[index]) return index;
        }
        return -1;
    }

    void LateUpdate()
    {
        // BraxClaudeMuzyka creates the single AudioSource in Start; cache it once ready.
        if (!source) source = muzyka.GetComponent<AudioSource>();
        if (!source || !source.clip || !source.isPlaying || AudioListener.pause) return;
        float time = source.time;
        bool ended = time >= source.clip.length - .06f || time + 1f < lastTime;
        lastTime = time;
        if (!ended) return;
        int next = NextAvailable(current);
        if (next < 0) return;
        current = next;
        source.Stop();
        muzyka.utwor = utwory[current]; source.clip = utwory[current];
        lastTime = 0f;
        // The established room component owns distance, wall filtering, mute and pause.
        if (source.volume > .001f) source.Play();
    }
}
