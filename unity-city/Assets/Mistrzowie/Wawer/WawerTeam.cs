using System;
using UnityEngine;

namespace Braxhorn.Wawer
{
    // Seven actors from the owner's V15 scene. Only one conversation can run at a time.
    public sealed class WawerTeam : MonoBehaviour
    {
        public const int Bones = 65, Fps = 24, IdleFrames = 120, Stride = (3 * Bones + 1) * 4;
        [Serializable]
        public sealed class Actor
        {
            public string person, role, question, answer;
            public Vector3 at;
            public AudioSource voice;
            public AudioClip ask, reply;
            public TextAsset motion;
            public MeshRenderer body;
            public int frames, askFrame, replyFrame;
            [NonSerialized] public byte[] data;
            [NonSerialized] public int last = -1;
        }
        public Actor[] team;
        readonly Vector4[] matrices = new Vector4[Bones * 3];
        readonly float[] sample = new float[Stride];
        MaterialPropertyBlock properties;
        Actor closest, talking;
        float began, refresh;
        int phase;

        void Pose(Actor a, int frame)
        {
            if (a.last == frame) return;
            if (a.data == null) a.data = a.motion.bytes;
            Buffer.BlockCopy(a.data, frame * Stride * 4, sample, 0, Stride * 4);
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.SetVector("_Face", new Vector4(sample[0], sample[1], sample[2], 0));
            for (int j = 0, k = 4; j < matrices.Length; ++j, k += 4)
                matrices[j] = new Vector4(sample[k], sample[k + 1], sample[k + 2], sample[k + 3]);
            properties.SetVectorArray("_Bones", matrices);
            a.body.SetPropertyBlock(properties);
            a.last = frame;
        }

        void OnEnable()
        {
            if (team == null) return;
            foreach (var a in team) { a.last = -1; Pose(a, a.frames); }
        }
        void StopTalk()
        {
            if (talking != null && talking.voice) talking.voice.Stop();
            talking = null;
            closest = null;
        }
        void OnDisable() { StopTalk(); }
        void Update()
        {
            if (team == null) return;
            float now = Time.time;
            if (now >= refresh)
            {
                refresh = now + .15f;
                closest = null;
                var player = BraxChampionsGry.Gracz;
                bool available = player && !player.seat && !BraxChampionsStanowisko.Aktywne;
                Vector3 pos = available ? player.transform.position : Vector3.zero;
                float best = 2.85f * 2.85f;
                bool inRange = false;
                foreach (var a in team)
                {
                    if (!available) break;
                    var d = pos - a.body.transform.position;
                    if (Mathf.Abs(d.y) > 1.1f) continue;
                    d.y = 0;
                    if (talking == a && d.sqrMagnitude < 25f) inRange = true;
                    if (d.sqrMagnitude < best) { best = d.sqrMagnitude; closest = a; }
                }
                if (talking != null && !inRange) StopTalk();
            }
            if (talking != null)
            {
                int frame = Mathf.FloorToInt((now - began) * Fps);
                if (frame >= talking.frames) StopTalk();
                else
                {
                    if (frame >= talking.replyFrame && phase < 2)
                    {
                        phase = 2;
                        talking.voice.Stop();
                        talking.voice.PlayOneShot(talking.reply);
                    }
                    else if (frame >= talking.askFrame && phase == 0)
                    {
                        phase = 1;
                        talking.voice.PlayOneShot(talking.ask);
                    }
                    Pose(talking, frame);
                }
            }
            for (int i = 0; i < team.Length; ++i)
            {
                var a = team[i];
                if (a == talking || !a.body.isVisible) continue;
                int idle = Mathf.FloorToInt(Mathf.PingPong(now * Fps + i * 13, IdleFrames - 1));
                Pose(a, a.frames + idle);
            }
        }

        void OnGUI()
        {
            if (Time.timeScale <= 0 || BraxChampionsStanowisko.Aktywne) return;
            if (talking == null && closest == null) return;
            var screen = Screen.safeArea;
            float h = Mathf.Clamp(screen.height * .064f, 34f, 76f);
            float y = Screen.height - screen.yMax + screen.height * .155f;
            if (talking != null)
            {
                if (phase == 0) return;
                var r = new Rect(screen.x + screen.width * .15f, y, screen.width * .70f, h * 1.32f);
                var label = new GUIStyle(GUI.skin.box) {fontSize = (int)(h * .41f), wordWrap = true, alignment = TextAnchor.MiddleCenter};
                GUI.Box(r, phase == 1 ? talking.question : talking.person + "   ·   " + talking.answer, label);
            }
            else
            {
                var r = new Rect(screen.x + screen.width * .35f, y, screen.width * .30f, h);
                var btn = new GUIStyle(GUI.skin.button) {fontSize = (int)(h * .43f)};
                if (GUI.Button(r, "ROZMOWA   ·   " + closest.person, btn))
                {
                    talking = closest;
                    phase = 0;
                    began = Time.time;
                }
            }
        }
    }
}
