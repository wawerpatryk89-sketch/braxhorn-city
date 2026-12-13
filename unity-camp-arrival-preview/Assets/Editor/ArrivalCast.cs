using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Braxhorn.Arrival
{
    // Deterministic editor-only film cast. The original Obóz scenes and gameplay are not opened.
    // Original League meshes, original V4 trainer, existing city Rocketbox driver.
    public sealed class ArrivalCast
    {
        const float K = 1.294f;
        static readonly string[] Ids = { "BRAX", "NYXA", "VEXA", "KROV", "BEAR", "NINA", "DANNY", "BOSS" };
        // Only aisle seats are occupied. Departures progress from back to front; nobody crosses a seated passenger.
        static readonly int[] SeatNumbers = { 12, 10, 8, 6, 22, 4, 20, 2 };
        static readonly Dictionary<Transform, Dictionary<string, Transform>> BoneCache = new Dictionary<Transform, Dictionary<string, Transform>>();
        readonly List<Actor> fighters = new List<Actor>();
        ArrivalDirector director;
        Actor trainer, driver;
        bool reportedFinal;
        public int Count => fighters.Count;
        public int TotalPeople => fighters.Count + 2;

        sealed class Actor
        {
            public string id;
            public Transform root, rig, hips, hand, arm, forearm, footL, footR, toeL, toeR, seat, bag;
            public AnimationClip idle, walk, seated, rise, wave;
            public Vector3[] bindP; public Quaternion[] bindQ; public Vector3[] bindS;
            public Transform[] bones;
            public float soleOffset = .055f * K;
            public void Reset()
            {
                for (int n = 0; n < bones.Length; ++n)
                { bones[n].localPosition = bindP[n]; bones[n].localRotation = bindQ[n]; bones[n].localScale = bindS[n]; }
            }
            public void Pose(AnimationClip clip, float time, bool loop = true)
            {
                if (!clip || clip.length <= 0) throw new InvalidDataException(id + " missing film pose");
                Reset(); clip.SampleAnimation(rig.gameObject, loop ? Mathf.Repeat(time, clip.length) : Mathf.Clamp(time, 0, clip.length));
            }
            public void BlendTo(AnimationClip clip, float time, float weight)
            {
                if (weight <= 0) return;
                var p = bones.Select(t => t.localPosition).ToArray();
                var q = bones.Select(t => t.localRotation).ToArray();
                var s = bones.Select(t => t.localScale).ToArray();
                Pose(clip, time);
                for (int n = 0; n < bones.Length; n++)
                {
                    bones[n].localPosition = Vector3.Lerp(p[n], bones[n].localPosition, weight);
                    bones[n].localRotation = Quaternion.Slerp(q[n], bones[n].localRotation, weight);
                    bones[n].localScale = Vector3.Lerp(s[n], bones[n].localScale, weight);
                }
            }
        }

        public static ArrivalCast Create(Transform sceneRoot, ArrivalDirector director)
        {
            if (!sceneRoot || director == null || !director.BusRoot || !director.DriverSeat)
                throw new InvalidOperationException("Arrival cast requires original bus and driver seat");
            QualitySettings.skinWeights = SkinWeights.Unlimited;
            BoneCache.Clear();
            var result = new ArrivalCast { director = director };
            Transform[] seats = director.BusRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < Ids.Length; i++)
            {
                var original = ArrivalOriginalImporter.ImportModel(Ids[i]);
                var actor = MakeActor(Ids[i], original, sceneRoot, K, false);
                actor.idle = ArrivalOriginalImporter.Motion(Ids[i], "CAMP_REST");
                actor.walk = ArrivalOriginalImporter.Motion(Ids[i], "CAMP_WALK");
                actor.seated = ArrivalOriginalImporter.Motion(Ids[i], "ARRIVAL_SEATED");
                actor.rise = ArrivalOriginalImporter.Motion(Ids[i], "ARRIVAL_RISE");
                string prefix = "Seat " + SeatNumbers[i].ToString("00") + " ";
                actor.seat = seats.SingleOrDefault(t => t.name.StartsWith(prefix, StringComparison.Ordinal));
                if (!actor.seat) throw new InvalidOperationException("Original BX10006 seat missing: " + prefix);
                var luggage = ArrivalLuggage.Create(i);
                if (!luggage) throw new InvalidOperationException("Film luggage creation failed");
                actor.bag = luggage.transform;
                actor.bag.SetParent(sceneRoot, false); actor.bag.localScale = Vector3.one * K;
                result.fighters.Add(actor);
                Debug.Log("ARRIVAL_CAST original=" + actor.id + " seat=" + actor.seat.name + " clips=4 start=" + (26 + i * 2.5f));
            }
            result.trainer = MakeTrainer(sceneRoot);
            result.driver = MakeDriver(sceneRoot);
            result.Sample(0);
            Debug.Log("ARRIVAL_CAST_READY league=8 trainer=original-V4 driver=original-Business_Male_01 people=10 original_game_loaded=false");
            return result;
        }

        public void Sample(float seconds)
        {
            SampleDriver(seconds);
            Vector3 greetingDirection = Vector3.Slerp(Flat(director.DoorGround - director.TrainerPoint), Flat(new Vector3(-.6f, 0, -2.325f)), Smooth((seconds - 39) / 3f));
            trainer.root.SetPositionAndRotation(director.TrainerPoint, Quaternion.LookRotation(greetingDirection));
            trainer.Pose(seconds >= 49 ? trainer.wave : trainer.idle, seconds >= 49 ? seconds - 49 : seconds);
            Ground(trainer, director.TrainerPoint.y);
            Face(trainer, seconds);
            for (int i = 0; i < fighters.Count; ++i) SampleFighter(fighters[i], i, seconds);
            if (!reportedFinal && seconds >= 53)
            {
                reportedFinal = true;
                foreach (var a in fighters)
                    Debug.Log("ARRIVAL_CAST_FINAL " + a.id + " position=" + a.root.position.ToString("F3") + " luggage=" + a.bag.position.ToString("F3"));
                Debug.Log("ARRIVAL_CAST_PREVIEW_ONLY rendered pose contacts and source appearance require visual review");
            }
        }

        void SampleFighter(Actor a, int i, float time)
        {
            float start = 26 + i * 2.5f, elapsed = time - start;
            Vector3 forward = Flat(director.BusRoot.forward), right = Flat(director.BusRoot.right);
            float floor = a.seat.position.y - .326f * K;
            Vector3 atSeat = a.seat.position; atSeat.y = floor;
            a.root.SetPositionAndRotation(atSeat, Quaternion.LookRotation(forward));
            if (elapsed < 0)
            {
                a.Pose(a.seated, time + i * .41f);
                SnapPelvis(a, a.seat.position + Vector3.up * (.225f * K) + forward * (.025f * K));
                a.bag.position = a.seat.position + right * (.10f * K) + forward * (.32f * K);
                a.bag.position = new Vector3(a.bag.position.x, floor + .16f * K, a.bag.position.z);
                a.bag.rotation = Quaternion.LookRotation(forward);
                RestHandsOnLap(a);
                return;
            }
            if (elapsed < 1.2f)
            {
                // The donor rise is a non-looping action. Camp's retarget blends only its final 18%;
                // sample the original rising portion, then blend to the walk start.
                float u = Mathf.Clamp01(elapsed / 1.2f);
                a.Pose(a.rise, u * .79f * a.rise.length, false);
                a.BlendTo(a.walk, i * .13f, Smooth((u - .72f) / .28f));
                Ground(a, floor);
                if (u < .25f)
                {
                    Vector3 expected = a.seat.position + Vector3.up * (.225f * K) + forward * (.025f * K);
                    a.root.position += (expected - a.hips.position) * (1 - Smooth(u / .25f));
                }
                Carry(a, i, time, Smooth(u));
                return;
            }
            Vector3 target = GroupPoint(i);
            Vector3 aisle = atSeat - right * Vector3.Dot(atSeat - director.BusRoot.position, right);
            aisle += forward * (.35f * K);
            Vector3 frontAisle = director.DoorThreshold - right * Vector3.Dot(director.DoorThreshold - director.BusRoot.position, right);
            var points = new[] { atSeat + forward * (.30f * K), aisle, frontAisle, director.DoorThreshold, director.DoorGround, target };
            float length = 0;
            for (int p = 1; p < points.Length; p++) length += Vector3.Distance(points[p - 1], points[p]);
            // Natural 1.25 m/s. Slightly quicker (max1.55) only when needed for the final 52s group shot.
            float available = Mathf.Max(1, 52 - start - 1.2f);
            float speed = Mathf.Clamp(length / available, 1.25f * K, 1.55f * K);
            float distance = Mathf.Max(0, elapsed - 1.2f) * speed;
            if (distance < length)
            {
                Path(points, distance, out var position, out var facing);
                a.root.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
                a.Pose(a.walk, (elapsed - 1.2f) * (speed / (1.25f * K)) + i * .13f);
                Ground(a, position.y);
            }
            else
            {
                a.root.SetPositionAndRotation(target, Quaternion.LookRotation(Flat(director.TrainerPoint - target)));
                a.Pose(a.idle, time + i * .53f); Ground(a, target.y);
            }
            Carry(a, i, time, 1);
        }

        Vector3 GroupPoint(int i)
        {
            // Two rows, 1.25m centre spacing; clear of the bus and shelter, with room for carried bags.
            int row = i / 4, col = i % 4;
            return director.TrainerPoint + new Vector3(-.6f + (col - 1.5f) * 1.25f, 0, -1.7f - row * 1.25f) * K;
        }

        void SampleDriver(float time)
        {
            driver.root.SetPositionAndRotation(director.DriverSeat.position, Quaternion.LookRotation(Flat(director.BusRoot.forward)));
            driver.Pose(driver.seated, time);
            SnapPelvis(driver, director.DriverSeat.position + Vector3.up * (.225f * K));
            // Original seated-table take already holds both arms forward. Match the existing cab,
            // not the fighter rig; the detailed wheel geometry remains untouched.
            var left = Bone(driver.rig, "Bip01 L Hand");
            Vector3 centre = director.DriverSeat.position + director.BusRoot.forward * (.52f * K) + Vector3.up * (.44f * K);
            TwoBone(Bone(driver.rig, "Bip01 R UpperArm"), Bone(driver.rig, "Bip01 R Forearm"), driver.hand,
                centre + director.BusRoot.right * (.16f * K), director.BusRoot.right);
            TwoBone(Bone(driver.rig, "Bip01 L UpperArm"), Bone(driver.rig, "Bip01 L Forearm"), left,
                centre - director.BusRoot.right * (.16f * K), -director.BusRoot.right);
            if (time == 0) Debug.Log("ARRIVAL_DRIVER seat=" + director.DriverSeat.name + " seatOrigin=" + director.DriverSeat.position.ToString("F3") + " pelvis=" + driver.hips.position.ToString("F3"));
        }

        static void Carry(Actor a, int index, float time, float weight)
        {
            Vector3 right = a.root.right, forward = a.root.forward;
            Vector3 target = a.hips.position + right * (.32f * K) - Vector3.up * (.16f * K) + forward * (.06f * K);
            if (a.arm) target += right * Mathf.Max(0, Vector3.Dot(a.arm.position - a.hips.position, right) - .22f * K);
            target = Vector3.Lerp(a.hand.position, target, weight);
            TwoBone(a.arm, a.forearm, a.hand, target, right + forward * .35f);
            CurlGrip(a);
            var palm = Bone(a.rig, "mixamorigRightHandMiddle1");
            Vector3 grip = palm ? Vector3.Lerp(a.hand.position, palm.position, .62f) : a.hand.position;
            a.bag.rotation = a.root.rotation * Quaternion.Euler(0, 0, Mathf.Sin(time * 3 + index) * 3f * weight);
            Vector3 carried = grip - a.bag.rotation * (new Vector3(0, .40f, 0) * K);
            Vector3 seatedBag = a.seat.position + right * (.10f * K) + forward * (.32f * K);
            seatedBag.y = a.seat.position.y - .326f * K + .16f * K;
            a.bag.position = Vector3.Lerp(seatedBag, carried, weight);
        }

        static void RestHandsOnLap(Actor a)
        {
            TwoBone(a.arm, a.forearm, a.hand, a.hips.position + a.root.right * (.20f * K) + a.root.forward * (.29f * K), a.root.right);
            TwoBone(Bone(a.rig, "mixamorigLeftArm"), Bone(a.rig, "mixamorigLeftForeArm"), Bone(a.rig, "mixamorigLeftHand"),
                a.hips.position - a.root.right * (.20f * K) + a.root.forward * (.29f * K), -a.root.right);
        }

        static void CurlGrip(Actor a)
        {
            var first = Bone(a.rig, "mixamorigRightHandIndex1");
            var pinky = Bone(a.rig, "mixamorigRightHandPinky1");
            var middle = Bone(a.rig, "mixamorigRightHandMiddle1");
            if (!first || !pinky || !middle) return;
            Vector3 normal = Vector3.Cross(middle.position - a.hand.position, first.position - pinky.position).normalized;
            foreach (string finger in new[] { "Index", "Middle", "Ring", "Pinky" })
                for (int j = 1; j <= 3; j++)
                {
                    var bone = Bone(a.rig, "mixamorigRightHand" + finger + j);
                    if (bone) bone.rotation = Quaternion.AngleAxis(j == 1 ? 25 : 35, normal) * bone.rotation;
                }
        }

        static void TwoBone(Transform upper, Transform lower, Transform tip, Vector3 target, Vector3 pole)
        {
            if (!upper || !lower || !tip) return;
            Vector3 origin = upper.position, delta = target - origin;
            float l1 = Vector3.Distance(origin, lower.position), l2 = Vector3.Distance(lower.position, tip.position);
            if (l1 < .00001f || l2 < .00001f || delta.sqrMagnitude < .000001f) return;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(l1 - l2) + .001f, (l1 + l2) * .995f);
            Vector3 axis = delta.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            if (bend.sqrMagnitude < .1f) bend = Vector3.ProjectOnPlane(Vector3.forward, axis).normalized;
            float along = (l1 * l1 - l2 * l2 + d * d) / (2 * d);
            Vector3 elbow = origin + axis * along + bend * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - origin, elbow - origin) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(tip.position - lower.position, origin + axis * d - lower.position) * lower.rotation;
        }

        static void SnapPelvis(Actor a, Vector3 target) { a.root.position += target - a.hips.position; }
        static void Ground(Actor a, float y)
        {
            float lowest = new[] { a.footL, a.footR, a.toeL, a.toeR }.Where(t => t).Min(t => t.position.y);
            a.root.position += Vector3.up * (y - lowest + a.soleOffset);
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > .0001f ? v.normalized : Vector3.forward; }
        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }
        static void Path(Vector3[] points, float distance, out Vector3 position, out Vector3 facing)
        {
            for (int i = 1; i < points.Length; i++)
            {
                float d = Vector3.Distance(points[i - 1], points[i]);
                if (distance <= d || i == points.Length - 1)
                {
                    float u = d > .0001f ? Mathf.Clamp01(distance / d) : 1;
                    position = Vector3.Lerp(points[i - 1], points[i], u);
                    Vector3 direction = Flat(points[i] - points[i - 1]);
                    Vector3 next = i < points.Length - 1 ? Flat(points[i + 1] - points[i]) : direction;
                    facing = Vector3.Slerp(direction, next, Smooth((u - .65f) / .35f));
                    return;
                }
                distance -= d;
            }
            position = points[points.Length - 1]; facing = Vector3.forward;
        }

        static Transform Bone(Transform root, string name)
        {
            if (!BoneCache.TryGetValue(root, out var bones))
            {
                bones = new Dictionary<string, Transform>(StringComparer.Ordinal);
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    string key = t.name.Replace(":", "");
                    if (!bones.ContainsKey(key)) bones.Add(key, t);
                }
                BoneCache[root] = bones;
            }
            bones.TryGetValue(name, out var found); return found;
        }

        static Actor MakeActor(string id, GameObject rig, Transform parent, float scale, bool biped)
        {
            var root = new GameObject(id + " film actor").transform;
            root.SetParent(parent, false); rig.transform.SetParent(root, false);
            rig.transform.localScale *= scale;
            foreach (var animator in rig.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var animation in rig.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
            var a = new Actor { id = id, root = root, rig = rig.transform };
            a.hips = Bone(a.rig, biped ? "Bip01 Pelvis" : "mixamorigHips");
            if (!a.hips && biped) a.hips = Bone(a.rig, "Bip01");
            a.hand = Bone(a.rig, biped ? "Bip01 R Hand" : "mixamorigRightHand");
            a.arm = Bone(a.rig, biped ? "Bip01 R UpperArm" : "mixamorigRightArm");
            a.forearm = Bone(a.rig, biped ? "Bip01 R Forearm" : "mixamorigRightForeArm");
            a.footL = Bone(a.rig, biped ? "Bip01 L Foot" : "mixamorigLeftFoot");
            a.footR = Bone(a.rig, biped ? "Bip01 R Foot" : "mixamorigRightFoot");
            a.toeL = Bone(a.rig, biped ? "Bip01 L Toe0" : "mixamorigLeftToeBase");
            a.toeR = Bone(a.rig, biped ? "Bip01 R Toe0" : "mixamorigRightToeBase");
            if (!a.hips || !a.hand || !a.footL || !a.footR) throw new InvalidDataException(id + " original skeleton incomplete");
            a.bones = rig.GetComponentsInChildren<Transform>(true);
            a.bindP = a.bones.Select(t => t.localPosition).ToArray(); a.bindQ = a.bones.Select(t => t.localRotation).ToArray(); a.bindS = a.bones.Select(t => t.localScale).ToArray();
            foreach (var r in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            { r.updateWhenOffscreen = true; r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; }
            return a;
        }

        static Actor MakeDriver(Transform parent)
        {
            const string source = "Assets/ArrivalSource/Driver/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source + "Model/Business_Male_01.fbx");
            if (!prefab) throw new FileNotFoundException("Original city driver FBX missing");
            var model = Object.Instantiate(prefab);
            NormalizeOriginalNpc(model, 1.8f * K, true);
            var result = MakeActor("DRIVER Business_Male_01", model, parent, 1, true);
            result.seated = FbxClip(source + "Animations/m_sit_table_breathe_01.fbx");
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string name = mats[i] ? mats[i].name.ToLowerInvariant() : "m005_body";
                    string part = name.Contains("opacity") ? "opacity" : name.Contains("head") ? "head" : "body";
                    var mat = new Material(Shader.Find("Standard")) { name = "Original driver " + part, color = Color.white };
                    mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(source + "Textures/m005_" + part + "_color.tga");
                    if (!mat.mainTexture) throw new InvalidDataException("Original driver colour missing " + part);
                    var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(source + "Textures/m005_" + part + "_normal.tga");
                    if (normal) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
                    mat.SetFloat("_Metallic", 0); mat.SetFloat("_Glossiness", .1f);
                    if (part == "opacity")
                    { mat.SetFloat("_Mode", 1); mat.SetOverrideTag("RenderType", "TransparentCutout"); mat.EnableKeyword("_ALPHATEST_ON"); mat.SetFloat("_Cutoff", .45f); mat.renderQueue = 2450; }
                    mats[i] = mat;
                }
                smr.sharedMaterials = mats;
            }
            return result;
        }

        static Actor MakeTrainer(Transform parent)
        {
            const string source = "Assets/ArrivalSource/Trainer/";
            string modelPath = source + "Model/trener_mimika_v4.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            if (!prefab || !avatar || !avatar.isValid || !avatar.isHuman) throw new InvalidDataException("Original trainer V4 avatar unavailable");
            var model = Object.Instantiate(prefab);
            var idle = BakeTrainer(model, avatar, source + "Animations/TrainerCamp_Idle_fb2ab37c561a.fbx", "Trainer Idle", true, 16);
            var wave = BakeTrainer(model, avatar, source + "Animations/TrainerCamp_Wave_a461701d1ac0.fbx", "Trainer Wave", false, 12);
            NormalizeOriginalNpc(model, 1.8f * K, false);
            var result = MakeActor("TRAINER original V4", model, parent, 1, false);
            result.idle = idle; result.wave = wave;
            var mat = new Material(Shader.Find("Braxhorn/ObozCharacter")) { name = "Original trainer V4 maps" };
            string[] props = { "_MainTex", "_BumpMap", "_RoughnessTex", "_MetallicTex" };
            string[] names = { "basecolor", "normal", "roughness", "metallic" };
            for (int i = 0; i < names.Length; i++)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(source + "Textures/trainer_character_3d_model_" + names[i] + ".png");
                if (!tex) throw new InvalidDataException("Trainer texture missing: " + names[i]);
                mat.SetTexture(props[i], tex);
            }
            mat.SetFloat("_MetallicScale", 0); mat.SetFloat("_RoughnessFloor", 1); mat.SetFloat("_BumpScale", 1.3f);
            Color[] mouth = { new Color(.0152f,.0048f,.0065f), new Color(.0976f,.0242f,.0262f), new Color(.6445f,.5520f,.4020f), new Color(.6105f,.5149f,.3763f), new Color(.5647f,.4678f,.3372f), new Color(.5029f,.3968f,.2961f), new Color(.1500f,.0307f,.0343f) };
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = Enumerable.Repeat(mat, r.sharedMesh.subMeshCount).ToArray();
                for (int s = 1; s < mats.Length; s++)
                {
                    var inside = new Material(Shader.Find("Braxhorn/Oboz Postac Areny")) { name = "Original trainer mouth " + s };
                    inside.color = mouth[Mathf.Min(s - 1, mouth.Length - 1)].gamma;
                    inside.SetFloat("_Gladkosc", 0); inside.SetFloat("_MetalMnoznik", 0); inside.SetFloat("_SilaNormalnych", 0);
                    mats[s] = inside;
                }
                r.sharedMaterials = mats;
            }
            return result;
        }

        static AnimationClip FbxClip(string path)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal)).OrderByDescending(c => c.length).FirstOrDefault();
            if (!clip || clip.length <= 0) throw new InvalidDataException("Original animation missing: " + path);
            return clip;
        }

        static void NormalizeOriginalNpc(GameObject model, float height, bool biped)
        {
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0) throw new InvalidDataException("Original NPC has no skinned mesh");
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            foreach (var r in renderers)
            {
                var mesh = new Mesh(); r.BakeMesh(mesh);
                foreach (var p in mesh.vertices) { float y = r.transform.TransformPoint(p).y; min = Mathf.Min(min, y); max = Mathf.Max(max, y); }
                Object.DestroyImmediate(mesh);
            }
            if (max - min < .01f) throw new InvalidDataException("Invalid original NPC units");
            model.transform.localScale *= height / (max - min);
            var lf = Bone(model.transform, biped ? "Bip01 L Foot" : "mixamorigLeftFoot");
            var lt = Bone(model.transform, biped ? "Bip01 L Toe0" : "mixamorigLeftToeBase");
            var rf = Bone(model.transform, biped ? "Bip01 R Foot" : "mixamorigRightFoot");
            var rt = Bone(model.transform, biped ? "Bip01 R Toe0" : "mixamorigRightToeBase");
            if (lf && lt && rf && rt)
            {
                var front = Flat(lt.position - lf.position + rt.position - rf.position);
                model.transform.rotation = Quaternion.FromToRotation(front, Vector3.forward) * model.transform.rotation;
            }
        }

        static AnimationClip BakeTrainer(GameObject hero, Avatar avatar, string path, string name, bool idle, float armSpread)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); var clip = FbxClip(path);
            if (!prefab || !clip.humanMotion) throw new InvalidDataException("Original trainer donor is not humanoid: " + path);
            var source = Object.Instantiate(prefab); source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = source.GetComponent<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isHuman) throw new InvalidDataException("Trainer donor avatar invalid");
            var bones = hero.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("mixamorig", StringComparison.OrdinalIgnoreCase)).ToArray();
            var rp = bones.Select(t => t.localPosition).ToArray(); var rq = bones.Select(t => t.localRotation).ToArray(); var rs = bones.Select(t => t.localScale).ToArray();
            void Reset() { for (int j = 0; j < bones.Length; j++) { bones[j].localPosition = rp[j]; bones[j].localRotation = rq[j]; bones[j].localScale = rs[j]; } }
            var hips = Bone(hero.transform, "mixamorigHips");
            var chest = Bone(hero.transform, "mixamorigSpine2"); var left = Bone(hero.transform, "mixamorigLeftArm"); var right = Bone(hero.transform, "mixamorigRightArm");
            Quaternion chestBind = chest.rotation; Vector3 leftSide = Flat(left.position - right.position);
            var graph = PlayableGraph.Create("Arrival original trainer retarget"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable = AnimationClipPlayable.Create(graph, clip); playable.SetApplyFootIK(true);
            AnimationPlayableOutput.Create(graph, "pose", animator).SetSourcePlayable(playable); graph.Play();
            var reader = new HumanPoseHandler(animator.avatar, source.transform); var writer = new HumanPoseHandler(avatar, hero.transform);
            try
            {
                float start = idle ? 36.65730337f : 0, end = idle ? 40.65628192f : clip.length;
                if (end > clip.length + .02f) throw new InvalidDataException("Truncated original trainer idle take");
                int count = Mathf.CeilToInt((end - start) * 30) + 1;
                var rotations = bones.Select(_ => new Quaternion[count]).ToArray(); var positions = new Vector3[count]; var times = new float[count];
                var pose = new HumanPose(); Vector3 first = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    float t = Mathf.Min(i / 30f, end - start); times[i] = t;
                    playable.SetTime(start + t); graph.Evaluate(0); reader.GetHumanPose(ref pose);
                    if (i == 0) first = pose.bodyPosition;
                    pose.bodyPosition = new Vector3(first.x, pose.bodyPosition.y, first.z);
                    Reset(); writer.SetHumanPose(ref pose);
                    Quaternion delta = chest.rotation * Quaternion.Inverse(chestBind);
                    Vector3 down = -(delta * Vector3.up), side = delta * leftSide;
                    left.rotation = Quaternion.AngleAxis(armSpread, Vector3.Cross(down, side).normalized) * left.rotation;
                    right.rotation = Quaternion.AngleAxis(armSpread, Vector3.Cross(down, -side).normalized) * right.rotation;
                    positions[i] = hips.localPosition;
                    for (int j = 0; j < bones.Length; j++)
                    {
                        var q = bones[j].localRotation;
                        if (i > 0 && Quaternion.Dot(q, rotations[j][i - 1]) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        rotations[j][i] = q;
                    }
                }
                var result = new AnimationClip { name = name, legacy = true, frameRate = 30 };
                for (int j = 0; j < bones.Length; j++)
                    for (int component = 0; component < 4; component++)
                        result.SetCurve(AnimationUtility.CalculateTransformPath(bones[j], hero.transform), typeof(Transform), "localRotation." + "xyzw"[component], Curve(times, rotations[j].Select(q => q[component]).ToArray()));
                for (int component = 0; component < 3; component++)
                    result.SetCurve(AnimationUtility.CalculateTransformPath(hips, hero.transform), typeof(Transform), "localPosition." + "xyz"[component], Curve(times, positions.Select(p => p[component]).ToArray()));
                result.EnsureQuaternionContinuity(); return result;
            }
            finally { Reset(); reader.Dispose(); writer.Dispose(); graph.Destroy(); Object.DestroyImmediate(source); }
        }

        static AnimationCurve Curve(float[] times, float[] values)
        {
            var curve = new AnimationCurve(times.Select((t, i) => new Keyframe(t, values[i])).ToArray());
            for (int i = 0; i < times.Length; i++)
            { AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear); }
            return curve;
        }

        static void Face(Actor actor, float time)
        {
            foreach (var r in actor.rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                for (int i = 0; i < r.sharedMesh.blendShapeCount; i++)
                {
                    string name = r.sharedMesh.GetBlendShapeName(i);
                    if (name.EndsWith("Blink_V4", StringComparison.Ordinal))
                        r.SetBlendShapeWeight(i, Mathf.Pow(Mathf.Max(0, Mathf.Sin(time * 1.4f + .8f)), 36) * 100);
                    // This trial has no authored lip-synced speech; keep original mouth closed.
                    if (name.EndsWith("MouthOpen_V4", StringComparison.Ordinal)) r.SetBlendShapeWeight(i, 0);
                }
        }
    }
}
