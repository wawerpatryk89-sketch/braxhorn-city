using UnityEngine;
using UnityEngine.Audio;

namespace Braxhorn.Imperial
{
    /// Attach once per car to VIP_Audio or to an ancestor of it.
    [DisallowMultipleComponent]
    public sealed class ImperialVipAudio : MonoBehaviour
    {
        const string Folder = "ImperialVIP/";
        static readonly string[] Songs = { "01_Amber", "02_Riviera", "03_Midnight" };
        static readonly string[] Skins = { "Amber", "Riviera", "Midnight", "Lounge" };
        static readonly string[] Keys = { "VIP_Prev", "VIP_Play", "VIP_Next", "VIP_VolDown", "VIP_VolUp" };
        static readonly string[] TextureProperties = {
            "_BaseMap", "_MainTex", "_EmissionMap", "_BaseColorMap", "_EmissiveColorMap",
            "_BaseColorTexture", "_EmissiveTexture", "baseColorTexture", "emissiveTexture"
        };

        [Header("Guest interaction")]
        public bool directTaps = true;
        public Camera guestCamera;
        [Min(0.1f)] public float reach = 2.8f;
        public LayerMask obstructionMask = ~0;
        [Header("Playback")]
        [SerializeField, Range(0,10)] int volumeStep = 5;
        [SerializeField] AudioMixerGroup output = null;
        double launchTime;
        int resumeSample;

        public int TrackIndex { get; private set; }
        public float Volume => volumeStep * 0.1f;
        public bool PlayRequested { get; private set; }

        readonly BoxCollider[] boxes = new BoxCollider[Keys.Length];
        readonly bool[] ownsBox = new bool[Keys.Length];
        readonly AudioClip[,] clips = new AudioClip[Songs.Length, 2];
        readonly Texture2D[] skins = new Texture2D[Skins.Length];
        MaterialPropertyBlock saved, current;
        Renderer display;
        AudioSource left, right;
        int loaded = -1;
        bool paused;

        static Transform FindPart(Transform root, string partName)
        {
            if (root.name == partName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindPart(root.GetChild(i), partName);
                if (found) return found;
            }
            return null;
        }

        void Awake()
        {
            var panel = FindPart(transform, "VIP_Audio");
            if (!panel)
            {
                Debug.LogError("Imperial VIP: brak węzła VIP_Audio. Sprawdź hierarchię importu.", this);
                enabled = false;
                return;
            }
            var leftNode = FindPart(panel, "VIP_Speaker_L");
            var rightNode = FindPart(panel, "VIP_Speaker_R");
            if (!leftNode || !rightNode)
            {
                Debug.LogError("Imperial VIP: brak jednego z węzłów VIP_Speaker_L lub VIP_Speaker_R.", this);
                enabled = false;
                return;
            }
            left = AddChannel(leftNode);
            right = AddChannel(rightNode);
            for (int i = 0; i < Keys.Length; i++)
            {
                var key = FindPart(panel, Keys[i]);
                if (key) boxes[i] = key.GetComponent<BoxCollider>();
                if (boxes[i]) continue;
                var filter = key ? key.GetComponentInChildren<MeshFilter>(true) : null;
                if (!filter || !filter.sharedMesh)
                {
                    Debug.LogWarning("Imperial VIP: brak siatki " + Keys[i] + ". Użyj przycisku HUD.", this);
                    continue;
                }
                var b = filter.sharedMesh.bounds;
                var trigger = filter.gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = b.center;
                trigger.size = Vector3.Max(b.size, Vector3.one * 0.0001f);
                boxes[i] = trigger;
                ownsBox[i] = true;
            }
            var screen = FindPart(panel, "VIP_Display");
            if (screen) display = screen.GetComponentInChildren<Renderer>(true);
            if (!display) return;
            saved = new MaterialPropertyBlock();
            current = new MaterialPropertyBlock();
            for (int i = 0; i < skins.Length; i++)
                skins[i] = Resources.Load<Texture2D>(Folder + Skins[i]);
        }

        AudioSource AddChannel(Transform mount)
        {
            var source = mount.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = output;
            source.loop = true;
            source.spatialBlend = 1f;
            source.spread = 25f;
            source.dopplerLevel = 0f;
            source.minDistance = 1.6f;
            source.maxDistance = 5f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = 0f;
            return source;
        }

        void OnEnable()
        {
            if (display)
            {
                saved.Clear();
                display.GetPropertyBlock(saved);
                ShowScreen();
            }
            for (int i = 0; i < boxes.Length; i++)
                if (ownsBox[i] && boxes[i]) boxes[i].enabled = true;
        }

        void ShowScreen()
        {
            if (!display || !display.sharedMaterial) return;
            Texture tex = skins[PlayRequested ? TrackIndex : Skins.Length - 1];
            if (!tex)
            {
                display.SetPropertyBlock(saved.isEmpty ? null : saved);
                return;
            }
            display.GetPropertyBlock(current);
            var mat = display.sharedMaterial;
            foreach (string key in TextureProperties)
                if (mat.HasProperty(key)) current.SetTexture(key, tex);
            display.SetPropertyBlock(current);
        }

        public void PlayPause()
        {
            if (PlayRequested) Pause();
            else Play();
        }
        public void Play() => SelectTrack(TrackIndex);
        public void Pause()
        {
            if (!PlayRequested) return;
            PlayRequested = false;
            ShowScreen();
        }
        public void PreviousTrack() => SelectTrack((TrackIndex + Songs.Length - 1) % Songs.Length);
        public void NextTrack() => SelectTrack((TrackIndex + 1) % Songs.Length);
        public void VolumeDown() => volumeStep = Mathf.Max(0, volumeStep - 1);
        public void VolumeUp() => volumeStep = Mathf.Min(10, volumeStep + 1);
        public void SetDirectTaps(bool value) => directTaps = value;

        public void SelectTrack(int index)
        {
            if (!isActiveAndEnabled || !left || !right || index < 0 || index >= Songs.Length) return;
            if (!clips[index, 0]) clips[index, 0] = Resources.Load<AudioClip>(Folder + Songs[index] + "_L");
            if (!clips[index, 1]) clips[index, 1] = Resources.Load<AudioClip>(Folder + Songs[index] + "_R");
            AudioClip l = clips[index, 0], r = clips[index, 1];
            if (!l || !r || l.channels != 1 || r.channels != 1 ||
                l.samples != r.samples || l.frequency != r.frequency || l.samples <= 0)
            {
                Debug.LogWarning("Imperial VIP: sprawdź oba pliki mono " + Songs[index] + "_L oraz _R.", this);
                return;
            }
            if (l.loadState == AudioDataLoadState.Unloaded) l.LoadAudioData();
            if (r.loadState == AudioDataLoadState.Unloaded) r.LoadAudioData();
            TrackIndex = index;
            PlayRequested = true;
            ShowScreen();
        }

        void Update()
        {
            if (!left || !right) return;
            if (directTaps && TryPress(out Vector2 point))
                HandleTap(point, guestCamera ? guestCamera : Camera.main);
            if (AudioListener.pause || (!PlayRequested && (paused || loaded < 0))) return;

            // Fade as a pair. On resume both sides use the same playback frame and DSP start.
            if (loaded >= 0 && (!PlayRequested || loaded != TrackIndex))
            {
                left.volume = right.volume = Mathf.MoveTowards(left.volume, 0f, Time.unscaledDeltaTime / 0.18f);
                if (left.volume > 0f) return;
                if (!paused && AudioSettings.dspTime >= launchTime)
                    resumeSample = Mathf.Clamp(left.timeSamples, 0, left.clip.samples - 1);
                left.Stop();
                right.Stop();
                paused = loaded == TrackIndex;
                if (!paused)
                {
                    resumeSample = 0;
                    loaded = -1;
                }
            }
            if (!PlayRequested) return;
            if (loaded != TrackIndex || paused)
            {
                AudioClip l = clips[TrackIndex, 0], r = clips[TrackIndex, 1];
                if (l.loadState == AudioDataLoadState.Failed || r.loadState == AudioDataLoadState.Failed)
                {
                    Debug.LogWarning("Imperial VIP: błąd ładowania " + Songs[TrackIndex], this);
                    Pause();
                    return;
                }
                if (l.loadState != AudioDataLoadState.Loaded || r.loadState != AudioDataLoadState.Loaded) return;
                loaded = TrackIndex;
                left.clip = l;
                right.clip = r;
                left.timeSamples = right.timeSamples = resumeSample;
                launchTime = AudioSettings.dspTime + 0.10;
                left.PlayScheduled(launchTime);
                right.PlayScheduled(launchTime);
                paused = false;
            }
            if (AudioSettings.dspTime >= launchTime)
                left.volume = right.volume = Mathf.MoveTowards(left.volume, Volume * 0.64f, Time.unscaledDeltaTime / 0.24f);
        }

        // Allows a central input router to process HUD consumption before the 3D hit test.
        public bool HandleTap(Vector2 position, Camera view)
        {
            if (!isActiveAndEnabled || !left || !right || !view || !view.pixelRect.Contains(position)) return false;
            var ray = view.ScreenPointToRay(position);
            int best = -1;
            float limit = reach;
            for (int i = 0; i < boxes.Length; i++)
            {
                var b = boxes[i];
                if (!b || !b.enabled || !b.gameObject.activeInHierarchy) continue;
                if (!b.Raycast(ray, out RaycastHit keyHit, limit)) continue;
                limit = keyHit.distance;
                best = i;
            }
            if (best < 0) return false;
            if (Physics.Raycast(ray, out RaycastHit block, limit, obstructionMask, QueryTriggerInteraction.Ignore)
                && block.collider != boxes[best] && block.distance < limit - 0.002f) return false;
            switch (best)
            {
                case 0: PreviousTrack(); break;
                case 1: PlayPause(); break;
                case 2: NextTrack(); break;
                case 3: VolumeDown(); break;
                case 4: VolumeUp(); break;
            }
            return true;
        }

        static bool TryPress(out Vector2 point)
        {
            #if ENABLE_INPUT_SYSTEM && !IMPERIAL_VIP_MANUAL_INPUT
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                point = pointer.position.ReadValue();
                return true;
            }
            #elif ENABLE_LEGACY_INPUT_MANAGER && !IMPERIAL_VIP_MANUAL_INPUT
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                point = touch.position;
                return touch.phase == TouchPhase.Began;
            }
            if (Input.GetMouseButtonDown(0))
            {
                point = Input.mousePosition;
                return true;
            }
            #endif
            point = default;
            return false;
        }

        void OnDisable()
        {
            PlayRequested = false;
            if (display && saved != null) display.SetPropertyBlock(saved.isEmpty ? null : saved);
            if (left) { left.volume = 0f; left.Stop(); }
            if (right) { right.volume = 0f; right.Stop(); }
            loaded = -1;
            paused = false;
            resumeSample = 0;
            for (int i = 0; i < boxes.Length; i++)
                if (ownsBox[i] && boxes[i]) boxes[i].enabled = false;
        }

        void OnDestroy()
        {
            if (left) Destroy(left);
            if (right) Destroy(right);
            for (int i = 0; i < boxes.Length; i++)
                if (ownsBox[i] && boxes[i]) Destroy(boxes[i]);
        }
    }
}
