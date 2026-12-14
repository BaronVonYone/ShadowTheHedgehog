using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoR2;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;
using EntityStates;

namespace ShadowTheHedgehog.Components
{
    // Shadow's own animations on top of Sonic's skeleton.
    // From CAG774's ShadowTheHedgehog mod (Apache License 2.0), adapted for this mod; see CREDITS.md.
    // It watches which of Sonic's animator clips are playing and replaces the pose with the matching Shadow clip
    // from ShadowAssets/shadowanims.bin (idle, run, sprint, boost, punches, kicks, tricks, death...).
    // Skills can also force a clip with ShadowAnimator.Play / Stop.
    public class ShadowAnimator : MonoBehaviour
    {
        private class Clip
        {
            public string name;

            public int frames;

            public float fps;

            public bool loop;

            public Quaternion[] rot;

            public Vector3[] hips;

            public float Length => (float)(frames - 1) / fps;
        }

        private class Mapping
        {
            public string clip;

            public float speed;

            public bool forceLoop;

            public string[] squash;

            public bool realTime;

            public float[] stepR;

            public float[] stepL;

            public float hitIn = -1f;

            public float hitOut;

            public Mapping(string clip, float speed = 1f, bool forceLoop = false, params string[] squash)
            {
                this.clip = clip;
                this.speed = speed;
                this.forceLoop = forceLoop;
                this.squash = squash;
            }

            public static Mapping RealTime(string clip, float speed)
            {
                return new Mapping(clip, speed, true)
                {
                    realTime = true
                };
            }
        }

        private static Dictionary<string, Clip> clips;

        private static string[] boneNames;

        private static int hipIndex;

        private static bool dataFailed;

        public const float sprintSpeed = 0.55f;

        public const float boostSpeed = 0.7f;

        public const float boostPoseSpeed = 0.8f;

        private static readonly Dictionary<string, Mapping> clipMap = new Dictionary<string, Mapping>
        {
            {
                "Armature|Idle",
                new Mapping("Shadow_Idle", 1f, false)
            },
            {
                "Armature|IdleExtra",
                new Mapping("Shadow_IdleExtra", 1f, false)
            },
            {
                "Armature|Sprint",
                new Mapping("Shadow_Sprint", 0.55f, false)
                {
                    stepR = new float[1] { 0.175f },
                    stepL = new float[1] { 0.675f }
                }
            },
            {
                "Armature|Boost",
                new Mapping("Shadow_Boost", 0.7f, false)
                {
                    stepR = new float[1] { 0.17f },
                    stepL = new float[1] { 0.68f }
                }
            },
            {
                "Armature|Brake",
                Mapping.RealTime("Shadow_Sprint", 0.48000002f)
            },
            {
                "Armature|BrakeReverse",
                Mapping.RealTime("Shadow_Sprint", 0.48000002f)
            },
            {
                "Armature|BoostIdle",
                Mapping.RealTime("Shadow_BoostIdle", 1f)
            },
            {
                "Armature|BoostIdleEnter",
                Mapping.RealTime("Shadow_BoostIdle", 1f)
            },
            {
                "Armature|BoostIdleSuper",
                Mapping.RealTime("Shadow_BoostIdle", 1f)
            },
            {
                "Armature|BoostIdleEnterSuper",
                Mapping.RealTime("Shadow_BoostIdle", 1f)
            },
            {
                "Armature|Death",
                new Mapping("Shadow_Death", 1f, false)
            },
            {
                "Armature|Descend",
                Mapping.RealTime("Shadow_Fall", 1f)
            },
            {
                "Armature|Punch",
                new Mapping("Shadow_Punch1", 1f, false, "Foot_R")
                {
                    hitIn = 0.3125f,
                    hitOut = 0.1f
                }
            },
            {
                "Armature|Kick",
                new Mapping("Shadow_Punch3", 1f, false, "Foot_L")
                {
                    hitIn = 0.3125f,
                    hitOut = 0.1f
                }
            },
            {
                "Armature|FinalKick",
                new Mapping("Shadow_Punch2", 1f, false, "Hand_L", "Hand_R")
                {
                    hitIn = 0.6875f,
                    hitOut = 0.425f
                }
            }
        };

        private const string menuClip = "Armature|Menu";

        private const string menuStart = "Shadow_MenuStart";

        private const string menuLoop = "Shadow_MenuLoop";

        private const float menuGroundOffset = 0.035f;

        private Animator animator;

        private SkinnedMeshRenderer smr;

        private CharacterBody body;

        private bool ready;

        private Transform[] bones;

        private int[] parent;

        private int[] order;

        private Quaternion[] restRot;

        private Vector3[] restScale;

        private Vector3[] restPos;

        private Vector3[] restLocalPos;

        private Vector3[] capPos;

        private Quaternion[] capRot;

        private Vector4[] accRot;

        private Vector3 accHip;

        private Quaternion[] mapRot;

        private Vector3[] mapPos;

        private Quaternion[] forRot;

        private Vector3[] forPos;

        private Quaternion[] sampleRot;

        private Vector3 sampleHip;

        private readonly List<AnimatorClipInfo> clipInfos = new List<AnimatorClipInfo>();

        private Clip forced;

        private bool forcedLoop;

        private bool forcedHold;

        private bool forcedStopOnMove;

        private float forcedTime;

        private float forcedSpeed = 1f;

        private float forcedHoldTimer;

        private bool forcedStopOnGround;

        private bool forcedStopOnAction;

        private bool forcedSawMain;

        private float airTime;

        private bool wasGrounded = true;

        private EntityStateMachine bodyMachine;

        public static readonly string[] tricks = new string[8] { "Shadow_Trick1", "Shadow_Trick2", "Shadow_Trick3", "Shadow_Trick4", "Shadow_Trick5", "Shadow_Trick6", "Shadow_Trick7", "Shadow_Trick8" };

        private static readonly Mapping kickAltMap = new Mapping("Shadow_Kick2", 1f, false, "Foot_L")
        {
            hitIn = 0.3125f,
            hitOut = 0.15f
        };

        private bool kickAlt;

        private bool deathActive;

        private bool deathStartedGrounded;

        private bool deathLanded;

        private float deathTime;

        private float deathLandTime;

        private float forcedWeight;

        private static readonly HashSet<string> groundHugClips = new HashSet<string> { "Shadow_Uninhibit", "Shadow_Reinhibit", "Shadow_DeathLand", "Shadow_GetUp", "Shadow_InjuryLoop", "Shadow_BoostIdle", "Shadow_Death" };

        private float groundHugMapped;

        private float groundHugWeight;

        private Quaternion groundTilt = Quaternion.identity;

        private bool forcedStopping;

        private float fadeIn = 0.08f;

        private float fadeOut = 0.15f;

        private int forcedLayerHash;

        private static readonly int[] companionStates = new int[4]
        {
            Animator.StringToHash("ParryEnter"),
            Animator.StringToHash("ParryHold"),
            Animator.StringToHash("ParryRelease"),
            Animator.StringToHash("BufferEmpty")
        };

        private bool forcedHashKnown;

        private float menuTime;

        private bool mirror;

        private float mirrorWeight;

        private int[] partner;

        private Quaternion[] mirRot;

        private Vector3[] mirPos;

        private Quaternion[] mirDelta;

        private Quaternion[] mapScratchRot;

        private Vector3[] mapScratchPos;

        private bool menuActive;

        private float stepWeight;

        private Mapping stepMap;

        private float stepPhase;

        private string stepClip;

        private string lastStepClip;

        private float lastStepPhase = -1f;

        public float lastOwnStepTime = -10f;

        private string lastSonicClip;

        private float squashWeight;

        private string[] squashBones;

        private Vector3[] restLocalScale;

        private Vector3[] capScale;

        private float debugTimer;

        private Quaternion debugLastHips;

        private const float ownFadeTime = 0.15f;

        private float fadeTimer;

        private Quaternion[] lastLocalRot;

        private Quaternion[] snapRot;

        private Vector3[] lastLocalPos;

        private Vector3[] snapPos;

        private bool hasLast;

        private static void LoadData()
        {
            if (clips != null || dataFailed)
            {
                return;
            }
            try
            {
                clips = new Dictionary<string, Clip>();
                using (Stream input = ShadowTheHedgehog.Modules.ShadowModel.Open("shadowanims.bin"))
                {
                    using BinaryReader binaryReader = new BinaryReader(input);
                    string text = new string(binaryReader.ReadChars(4));
                    if (text != "SHA2")
                    {
                        throw new Exception("bad animation data " + text);
                    }
                    int num = binaryReader.ReadInt32();
                    int num2 = binaryReader.ReadInt32();
                    boneNames = new string[num2];
                    for (int i = 0; i < num2; i++)
                    {
                        boneNames[i] = new string(binaryReader.ReadChars(binaryReader.ReadInt32()));
                    }
                    hipIndex = binaryReader.ReadInt32();
                    for (int j = 0; j < num; j++)
                    {
                        Clip clip = new Clip();
                        clip.name = new string(binaryReader.ReadChars(binaryReader.ReadInt32()));
                        clip.frames = binaryReader.ReadInt32();
                        clip.fps = binaryReader.ReadSingle();
                        clip.loop = binaryReader.ReadInt32() != 0;
                        clip.rot = (Quaternion[])(object)new Quaternion[clip.frames * num2];
                        for (int k = 0; k < clip.rot.Length; k++)
                        {
                            clip.rot[k] = new Quaternion(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
                        }
                        clip.hips = (Vector3[])(object)new Vector3[clip.frames];
                        for (int l = 0; l < clip.frames; l++)
                        {
                            clip.hips[l] = new Vector3(binaryReader.ReadSingle(), binaryReader.ReadSingle(), binaryReader.ReadSingle());
                        }
                        clips[clip.name] = clip;
                    }
                }
                Log.Info("[Shadow] animations loaded: " + clips.Count);
            }
            catch (Exception ex)
            {
                Log.Error("[Shadow] could not load Shadow's animations, using Sonic's: " + ex);
                clips = null;
                dataFailed = true;
            }
        }

        // Plays one of Shadow's air tricks (local only: each player picks one for what they see)
        public static void PlayRandomTrick(CharacterBody body)
        {
            if ((bool)(body) && (bool)(body.modelLocator))
            {
                PlayTrick(body.modelLocator.modelTransform, Random.Range(0, tricks.Length));
            }
        }

        public static void PlayTrick(Transform modelTransform, int trick)
        {
            ShadowAnimator shadowAnimator = Find(modelTransform);
            if ((bool)(shadowAnimator) && trick >= 0 && trick < tricks.Length)
            {
                shadowAnimator.Play(tricks[trick], loop: false, stopOnMove: false, holdAtEnd: false, 1f, restart: true);
                shadowAnimator.forcedStopOnGround = true;
                shadowAnimator.forcedStopOnAction = true;
                shadowAnimator.forcedSawMain = false;
            }
        }

        private void Start()
        {
            LoadData();
            if (clips == null)
            {
                ((Behaviour)this).enabled = false;
                return;
            }
            animator = ((Component)this).GetComponent<Animator>();
            CharacterModel componentInParent = ((Component)this).GetComponentInParent<CharacterModel>();
            body = ((bool)(componentInParent) ? componentInParent.body : null);
            SkinnedMeshRenderer[] componentsInChildren = ((Component)this).GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer val in componentsInChildren)
            {
                if (val.bones != null && val.bones.Length != 0 && (bool)(val.sharedMesh) && val.sharedMesh.bindposes.Length == val.bones.Length && Array.Exists(val.bones, (Transform b) => (bool)(b) && ((Object)b).name == "Hips"))
                {
                    smr = val;
                    break;
                }
            }
            string[] obj = new string[6]
            {
                "[Shadow anim] start on ",
                ((Object)this).name,
                " animator=",
                null,
                null,
                null
            };
            object obj2;
            if (!(bool)(animator))
            {
                obj2 = "MISSING";
            }
            else
            {
                string[] obj3 = new string[9]
                {
                    ((Behaviour)animator).enabled.ToString(),
                    " controller=",
                    (bool)(animator.runtimeAnimatorController) ? ((Object)animator.runtimeAnimatorController).name : "NONE",
                    " avatar=",
                    (bool)(animator.avatar) ? ((Object)animator.avatar).name : "NONE",
                    " cull=",
                    null,
                    null,
                    null
                };
                AnimatorCullingMode cullingMode = animator.cullingMode;
                obj3[6] = cullingMode.ToString();
                obj3[7] = " update=";
                AnimatorUpdateMode updateMode = animator.updateMode;
                obj3[8] = updateMode.ToString();
                obj2 = string.Concat(obj3);
            }
            obj[3] = (string)obj2;
            obj[4] = " smr=";
            obj[5] = ((bool)(smr) ? (((Object)smr).name + " mesh=" + ((bool)(smr.sharedMesh) ? ((Object)smr.sharedMesh).name : "null") + " bones=" + smr.bones.Length) : "MISSING");
            Log.Info(string.Concat(obj));
            if (!(bool)(animator) || !(bool)(smr))
            {
                return; // stays enabled (not ready) so the status line still shows what is missing
            }
            int num8 = boneNames.Length;
            bones = (Transform[])(object)new Transform[num8];
            parent = new int[num8];
            restRot = (Quaternion[])(object)new Quaternion[num8];
            restScale = (Vector3[])(object)new Vector3[num8];
            restPos = (Vector3[])(object)new Vector3[num8];
            restLocalPos = (Vector3[])(object)new Vector3[num8];
            Matrix4x4[] array = (Matrix4x4[])(object)new Matrix4x4[num8];
            Matrix4x4[] bindposes = smr.sharedMesh.bindposes;
            Dictionary<Transform, int> dictionary = new Dictionary<Transform, int>();
            int i2;
            for (i2 = 0; i2 < num8; i2++)
            {
                int num9 = Array.FindIndex(smr.bones, (Transform b) => (bool)(b) && ((Object)b).name == boneNames[i2]);
                if (num9 >= 0)
                {
                    bones[i2] = smr.bones[num9];
                    dictionary[bones[i2]] = i2;
                    array[i2] = bindposes[num9].inverse;
                    restRot[i2] = array[i2].rotation;
                    restScale[i2] = array[i2].lossyScale;
                    restPos[i2] = (Vector4)(array[i2].GetColumn(3));
                }
            }
            for (int k = 0; k < num8; k++)
            {
                parent[k] = -1;
                if (!(bool)(bones[k]))
                {
                    continue;
                }
                Transform val2 = bones[k].parent;
                while ((bool)(val2))
                {
                    if (dictionary.TryGetValue(val2, out var value))
                    {
                        parent[k] = value;
                        break;
                    }
                    val2 = val2.parent;
                }
                if (parent[k] >= 0)
                {
                    Vector3[] array2 = restLocalPos;
                    int num10 = k;
                    Matrix4x4 val3 = array[parent[k]].inverse * array[k];
                    array2[num10] = (Vector4)(val3.GetColumn(3));
                }
            }
            List<int> o = new List<int>();
            bool[] added = new bool[num8];
            Action<int> add = null;
            add = delegate(int num7)
            {
                if (!added[num7])
                {
                    if (parent[num7] >= 0)
                    {
                        add(parent[num7]);
                    }
                    added[num7] = true;
                    o.Add(num7);
                }
            };
            for (int l = 0; l < num8; l++)
            {
                if ((bool)(bones[l]))
                {
                    add(l);
                }
            }
            order = o.ToArray();
            capPos = (Vector3[])(object)new Vector3[num8];
            capRot = (Quaternion[])(object)new Quaternion[num8];
            capScale = (Vector3[])(object)new Vector3[num8];
            restLocalScale = (Vector3[])(object)new Vector3[num8];
            for (int m = 0; m < num8; m++)
            {
                restLocalScale[m] = ((bool)(bones[m]) ? bones[m].localScale : Vector3.one);
            }
            accRot = (Vector4[])(object)new Vector4[num8];
            mapRot = (Quaternion[])(object)new Quaternion[num8];
            mapPos = (Vector3[])(object)new Vector3[num8];
            forRot = (Quaternion[])(object)new Quaternion[num8];
            forPos = (Vector3[])(object)new Vector3[num8];
            sampleRot = (Quaternion[])(object)new Quaternion[num8];
            mirRot = (Quaternion[])(object)new Quaternion[num8];
            mirPos = (Vector3[])(object)new Vector3[num8];
            mirDelta = (Quaternion[])(object)new Quaternion[num8];
            partner = new int[num8];
            for (int n = 0; n < num8; n++)
            {
                string text = boneNames[n];
                string value2 = text;
                if (text.EndsWith("_L"))
                {
                    value2 = text.Substring(0, text.Length - 2) + "_R";
                }
                else if (text.EndsWith("_R"))
                {
                    value2 = text.Substring(0, text.Length - 2) + "_L";
                }
                partner[n] = Array.IndexOf(boneNames, value2);
                if (partner[n] < 0 || !(bool)(bones[partner[n]]))
                {
                    partner[n] = n;
                }
            }
            ready = true;
        }

        public static ShadowAnimator Find(Transform modelTransform)
        {
            if (!(bool)(modelTransform))
            {
                return null;
            }
            return ((Component)modelTransform).GetComponentInChildren<ShadowAnimator>();
        }

        public static void Play(Transform modelTransform, string clipName, bool loop, bool stopOnMove = false, bool holdAtEnd = false, float speed = 1f, bool restart = false)
        {
            ShadowAnimator shadowAnimator = Find(modelTransform);
            if ((bool)(shadowAnimator))
            {
                shadowAnimator.Play(clipName, loop, stopOnMove, holdAtEnd, speed, restart);
            }
        }

        // True while this forced clip is still playing (not cancelled by moving)
        public static bool IsPlaying(Transform modelTransform, string clipName)
        {
            ShadowAnimator shadowAnimator = Find(modelTransform);
            return (bool)(shadowAnimator) && shadowAnimator.forced != null && !shadowAnimator.forcedStopping && shadowAnimator.forced.name == clipName;
        }

        public static void Stop(Transform modelTransform)
        {
            ShadowAnimator shadowAnimator = Find(modelTransform);
            if ((bool)(shadowAnimator))
            {
                shadowAnimator.Stop();
            }
        }

        public void Play(string clipName, bool loop, bool stopOnMove = false, bool holdAtEnd = false, float speed = 1f, bool restart = false)
        {
            LoadData();
            if (clips == null || !clips.TryGetValue(clipName, out var value))
            {
                return;
            }
            forcedHold = holdAtEnd;
            forcedSpeed = speed;
            forcedStopOnGround = false;
            forcedStopOnAction = false;
            if (forced == value && !forcedStopping)
            {
                forcedLoop = loop;
                forcedStopOnMove = stopOnMove;
                if (restart)
                {
                    forcedTime = 0f;
                    forcedHoldTimer = 0f;
                }
                return;
            }
            if (forced == null || forcedStopping)
            {
                forcedWeight = ((forced == null) ? 0f : forcedWeight);
            }
            forced = value;
            forcedLoop = loop;
            forcedStopOnMove = stopOnMove;
            forcedTime = 0f;
            forcedStopping = false;
            forcedHashKnown = false;
            forcedHoldTimer = 0f;
        }

        public static void SwapClip(Transform modelTransform, string clipName)
        {
            ShadowAnimator shadowAnimator = Find(modelTransform);
            if ((bool)(shadowAnimator) && shadowAnimator.forced != null && !shadowAnimator.forcedStopping && clips != null && clips.TryGetValue(clipName, out var value) && value != shadowAnimator.forced)
            {
                shadowAnimator.forced = value;
                shadowAnimator.forcedHashKnown = false;
            }
        }

        public void Stop()
        {
            if (forced != null)
            {
                forcedStopping = true;
            }
        }

        public static void SetKickVariant(Transform modelTransform, bool alt)
        {
            ShadowAnimator shadowAnimator = Find(modelTransform);
            if ((bool)(shadowAnimator))
            {
                shadowAnimator.kickAlt = alt;
            }
        }

        public static bool IsGroundedForDeath(CharacterBody body)
        {
            if (!(bool)(body))
            {
                return true;
            }
            if ((bool)(body.characterMotor) && body.characterMotor.isGrounded)
            {
                return true;
            }
            Vector3 val = body.footPosition + Vector3.up * 0.3f;
            Vector3 down = Vector3.down;
            LayerIndex world = LayerIndex.world;
            return Physics.Raycast(val, down, 0.6f, (int)(world.mask), (QueryTriggerInteraction)1);
        }

        private void UpdateDeath()
        {
            if (!(bool)(body) || !(bool)(body.healthComponent) || body.healthComponent.alive)
            {
                deathActive = false;
            }
            else if (!deathActive)
            {
                deathActive = true;
                deathTime = 0f;
                deathLanded = false;
                deathLandTime = 0f;
                deathStartedGrounded = IsGroundedForDeath(body);
            }
            else
            {
                deathTime += Time.deltaTime;
                if (!deathStartedGrounded && !deathLanded && (IsGroundedForDeath(body) || deathTime > 4f))
                {
                    deathLanded = true;
                    deathLandTime = deathTime;
                }
            }
        }

        private bool SampleDeath()
        {
            Clip value;
            if (!deathActive || deathStartedGrounded)
            {
                if (clips.TryGetValue("Shadow_Death", out value))
                {
                    Sample(value, deathActive ? deathTime : 0f, loop: false);
                    return true;
                }
                return false;
            }
            if (!deathLanded)
            {
                if (clips.TryGetValue("Shadow_DeathFall", out value))
                {
                    Sample(value, deathTime, loop: true);
                    return true;
                }
                return false;
            }
            if (clips.TryGetValue("Shadow_DeathLand", out value))
            {
                Sample(value, deathTime - deathLandTime, loop: false);
                return true;
            }
            return false;
        }

        private bool TryMap(string sonicClip, out Mapping mapping)
        {
            if (kickAlt && sonicClip == "Armature|Kick" && clips.ContainsKey(kickAltMap.clip))
            {
                mapping = kickAltMap;
                return true;
            }
            return clipMap.TryGetValue(sonicClip, out mapping);
        }

        public static void SetMirror(Transform modelTransform, bool on)
        {
            ShadowAnimator shadowAnimator = Find(modelTransform);
            if ((bool)(shadowAnimator))
            {
                shadowAnimator.mirror = on;
            }
        }

        private void Sample(Clip c, float time, bool loop)
        {
            int num = boneNames.Length;
            float num2 = time * c.fps;
            int num4;
            int num5;
            float num6;
            if (loop && c.frames > 1)
            {
                float num3 = c.frames - 1;
                num2 %= num3;
                if (num2 < 0f)
                {
                    num2 += num3;
                }
                num4 = Mathf.FloorToInt(num2);
                num5 = num4 + 1;
                num6 = num2 - (float)num4;
                if (num5 >= c.frames)
                {
                    num5 = c.frames - 1;
                }
            }
            else
            {
                num2 = Mathf.Clamp(num2, 0f, (float)(c.frames - 1));
                num4 = Mathf.FloorToInt(num2);
                num5 = Mathf.Min(num4 + 1, c.frames - 1);
                num6 = num2 - (float)num4;
            }
            for (int i = 0; i < num; i++)
            {
                sampleRot[i] = Quaternion.Slerp(c.rot[num4 * num + i], c.rot[num5 * num + i], num6);
            }
            sampleHip = Vector3.Lerp(c.hips[num4], c.hips[num5], num6);
        }

        private void Accumulate(float w)
        {
            for (int i = 0; i < accRot.Length; i++)
            {
                Quaternion val = sampleRot[i];
                Vector4 val2 = accRot[i];
                w = ((!(val2.x * val.x + val2.y * val.y + val2.z * val.z + val2.w * val.w < 0f)) ? Mathf.Abs(w) : (0f - Mathf.Abs(w)));
                accRot[i] = val2 + new Vector4(val.x, val.y, val.z, val.w) * w;
            }
            accHip += sampleHip * Mathf.Abs(w);
        }

        private void BuildPose(Quaternion[] deltas, Vector3 hip, Quaternion[] outRot, Vector3[] outPos)
        {
            Transform transform = ((Component)smr).transform;
            Quaternion rotation = transform.rotation;
            Matrix4x4 localToWorldMatrix = transform.localToWorldMatrix;
            for (int i = 0; i < order.Length; i++)
            {
                int num = order[i];
                Quaternion val = deltas[num] * restRot[num];
                Vector3 val2;
                if (parent[num] < 0)
                {
                    val2 = restPos[num];
                }
                else
                {
                    int num2 = parent[num];
                    val2 = mapScratchPos[num2] + mapScratchRot[num2] * Vector3.Scale(restScale[num2], restLocalPos[num]);
                }
                if (num == hipIndex)
                {
                    val2 = restPos[num] + hip;
                }
                mapScratchRot[num] = val;
                mapScratchPos[num] = val2;
                outRot[num] = rotation * val;
                outPos[num] = localToWorldMatrix.MultiplyPoint3x4(val2);
            }
        }

        private float StateClipWeights(int layer, bool next, float scale, ref float mapped, out bool hasClips)
        {
            hasClips = false;
            clipInfos.Clear();
            if (next)
            {
                animator.GetNextAnimatorClipInfo(layer, clipInfos);
            }
            else
            {
                animator.GetCurrentAnimatorClipInfo(layer, clipInfos);
            }
            if (clipInfos.Count == 0)
            {
                return 0f;
            }
            hasClips = true;
            AnimatorStateInfo val = (next ? animator.GetNextAnimatorStateInfo(layer) : animator.GetCurrentAnimatorStateInfo(layer));
            float num = 0f;
            for (int i = 0; i < clipInfos.Count; i++)
            {
                AnimatorClipInfo val2 = clipInfos[i];
                float num2 = val2.weight * scale;
                num += val2.weight;
                if (num2 <= 0.0001f || !(bool)(val2.clip))
                {
                    continue;
                }
                Mapping mapping;
                Clip value3;
                if (((Object)val2.clip).name == "Armature|Menu")
                {
                    menuActive = true;
                    if (clips.TryGetValue("Shadow_MenuStart", out var value) && clips.TryGetValue("Shadow_MenuLoop", out var value2))
                    {
                        if (menuTime < value.Length)
                        {
                            Sample(value, menuTime, loop: false);
                            sampleHip.y -= 0.035f;
                        }
                        else
                        {
                            Sample(value2, menuTime - value.Length, loop: true);
                            sampleHip.y -= 0.035f;
                        }
                        Accumulate(num2);
                        mapped += num2;
                    }
                }
                else if (((Object)val2.clip).name == "Armature|Death" && SampleDeath())
                {
                    Accumulate(num2);
                    mapped += num2;
                    groundHugMapped += num2;
                }
                else if (TryMap(((Object)val2.clip).name, out mapping) && clips.TryGetValue(mapping.clip, out value3))
                {
                    bool flag = value3.loop || mapping.forceLoop;
                    float num3 = val.normalizedTime * mapping.speed;
                    if (mapping.hitIn > 0f && !flag)
                    {
                        float num4 = Mathf.Clamp01(num3);
                        num3 = ((num4 < mapping.hitIn) ? (num4 * (mapping.hitOut / mapping.hitIn)) : (mapping.hitOut + (num4 - mapping.hitIn) * (1f - mapping.hitOut) / (1f - mapping.hitIn)));
                    }
                    float num5 = (flag ? ((num3 - Mathf.Floor(num3)) * value3.Length) : (Mathf.Clamp01(num3) * value3.Length));
                    if (mapping.realTime)
                    {
                        num5 = val.normalizedTime * val2.clip.length * mapping.speed;
                    }
                    Sample(value3, num5, flag);
                    Accumulate(num2);
                    mapped += num2;
                    if (groundHugClips.Contains(mapping.clip))
                    {
                        groundHugMapped += num2;
                    }
                    if (mapping.stepR != null && num2 > stepWeight)
                    {
                        stepWeight = num2;
                        stepMap = mapping;
                        stepPhase = ((value3.Length > 0f) ? (num5 / value3.Length) : 0f);
                        stepClip = ((Object)val2.clip).name;
                    }
                    if (mapping.squash != null && mapping.squash.Length != 0 && num2 > squashWeight)
                    {
                        squashWeight = num2;
                        squashBones = mapping.squash;
                    }
                }
            }
            return num;
        }

        private void UpdateSteps()
        {
            if (stepMap == null || stepWeight < 0.5f)
            {
                lastStepClip = null;
                lastStepPhase = -1f;
                return;
            }
            lastOwnStepTime = Time.time;
            if (stepClip == lastStepClip && lastStepPhase >= 0f)
            {
                StepCheck(stepMap.stepR, "Play_Shadow_skate_R");
                StepCheck(stepMap.stepL, "Play_shadow_skate_L");
            }
            lastStepClip = stepClip;
            lastStepPhase = stepPhase;
        }

        private void StepCheck(float[] marks, string sound)
        {
            foreach (float num in marks)
            {
                bool flag;
                if (!(stepPhase >= lastStepPhase))
                {
                    if (num > lastStepPhase)
                    {
                        goto IL_004f;
                    }
                    flag = num <= stepPhase;
                }
                else
                {
                    if (!(num > lastStepPhase))
                    {
                        continue;
                    }
                    flag = num <= stepPhase;
                }
                if (!flag)
                {
                    continue;
                }
                goto IL_004f;
                IL_004f:
                if (!(bool)(body))
                {
                    body = ((bool)(((Component)this).GetComponentInParent<CharacterModel>()) ? ((Component)this).GetComponentInParent<CharacterModel>().body : null);
                }
                if ((bool)(body) && (bool)(body.characterMotor) && body.characterMotor.isGrounded)
                {
                    Util.PlaySound(sound, ((Component)body).gameObject);
                }
            }
        }

        private float LayerContribution(int layer, float layerScale, ref float mapped, out float coverage)
        {
            coverage = 0f;
            float num = 0f;
            bool flag = animator.IsInTransition(layer);
            if (flag)
            {
                AnimatorTransitionInfo animatorTransitionInfo = animator.GetAnimatorTransitionInfo(layer);
                num = Mathf.Clamp01(animatorTransitionInfo.normalizedTime);
            }
            bool hasClips;
            float num2 = StateClipWeights(layer, next: false, layerScale * (1f - num), ref mapped, out hasClips);
            bool hasClips2;
            float num3 = (flag ? StateClipWeights(layer, next: true, layerScale * num, ref mapped, out hasClips2) : 0f);
            coverage = (hasClips ? ((1f - num) * Mathf.Min(1f, num2)) : 0f) + ((flag && num3 > 0f) ? (num * Mathf.Min(1f, num3)) : 0f);
            return coverage;
        }

        private void DebugLog(float mapped)
        {
            debugTimer += Time.deltaTime;
            if (debugTimer < 2f)
            {
                return;
            }
            debugTimer = 0f;
            string text = "[Shadow anim] " + ((Object)this).name + " ctrl=" + ((bool)(animator.runtimeAnimatorController) ? ((Object)animator.runtimeAnimatorController).name : "NONE") + " enabled=" + ((Behaviour)animator).enabled + " layers=" + animator.layerCount;
            for (int i = 0; i < animator.layerCount; i++)
            {
                clipInfos.Clear();
                animator.GetCurrentAnimatorClipInfo(i, clipInfos);
                text = text + " | L" + i + " w=" + ((i == 0) ? 1f : animator.GetLayerWeight(i)).ToString("0.00") + ":";
                foreach (AnimatorClipInfo clipInfo in clipInfos)
                {
                    AnimatorClipInfo current = clipInfo;
                    text = text + " " + ((bool)(current.clip) ? ((Object)current.clip).name : "?") + "(" + current.weight.ToString("0.00") + ")";
                }
            }
            Transform val = bones[hipIndex];
            text = text + " | mapped=" + mapped.ToString("0.00") + " forced=" + forcedWeight.ToString("0.00") + ((forced != null) ? forced.name : "");
            if ((bool)(val))
            {
                string[] obj = new string[5] { text, " hipsLocalRot=", null, null, null };
                Quaternion localRotation = val.localRotation;
                Vector3 eulerAngles = localRotation.eulerAngles;
                obj[2] = eulerAngles.ToString();
                obj[3] = " changed=";
                obj[4] = (Quaternion.Angle(val.localRotation, debugLastHips) > 0.01f).ToString();
                text = string.Concat(obj);
                debugLastHips = val.localRotation;
            }
            text = text + " smrMesh=" + ((bool)(smr.sharedMesh) ? ((Object)smr.sharedMesh).name : "null") + " visible=" + ((Renderer)smr).isVisible;
            Log.Info(text);
        }

        private bool HasMappedClip(int layer, bool next)
        {
            clipInfos.Clear();
            if (next)
            {
                animator.GetNextAnimatorClipInfo(layer, clipInfos);
            }
            else
            {
                animator.GetCurrentAnimatorClipInfo(layer, clipInfos);
            }
            for (int i = 0; i < clipInfos.Count; i++)
            {
                AnimatorClipInfo val = clipInfos[i];
                if ((bool)(val.clip) && val.weight > 0.05f && clipMap.ContainsKey(((Object)val.clip).name))
                {
                    return true;
                }
            }
            return false;
        }

        private void SkipMixedTransitions()
        {
            for (int i = 0; i < animator.layerCount; i++)
            {
                if (animator.IsInTransition(i) && HasMappedClip(i, next: false) != HasMappedClip(i, next: true))
                {
                    AnimatorStateInfo nextAnimatorStateInfo = animator.GetNextAnimatorStateInfo(i);
                    animator.Play(nextAnimatorStateInfo.fullPathHash, i, nextAnimatorStateInfo.normalizedTime);
                    animator.Update(0f);
                    StartOwnFade();
                }
            }
        }

        private void StartOwnFade()
        {
            if (hasLast)
            {
                for (int i = 0; i < lastLocalRot.Length; i++)
                {
                    snapRot[i] = lastLocalRot[i];
                    snapPos[i] = lastLocalPos[i];
                }
                fadeTimer = 0.15f;
            }
        }

        private float statusTimer = 3f;
        private float retryTimer;
        private int retries;

        // multiplayer check: every few seconds, one line per Shadow (yours and other players') in the log
        private void Status()
        {
            statusTimer += Time.deltaTime;
            if (statusTimer < 5f) return;
            statusTimer = 0f;
            string clip = "none";
            if ((bool)(animator) && ((Behaviour)animator).isActiveAndEnabled && animator.layerCount > 0)
            {
                animator.GetCurrentAnimatorClipInfo(0, clipInfos);
                if (clipInfos.Count > 0 && (bool)(clipInfos[0].clip)) clip = ((Object)clipInfos[0].clip).name;
            }
            string mine = (bool)(body) ? (body.hasEffectiveAuthority ? "mine" : "other player") : "no body";
            string rend = "";
            if ((bool)(animator))
                foreach (SkinnedMeshRenderer r in ((Component)animator).GetComponentsInChildren<SkinnedMeshRenderer>(false))
                    rend += " [" + ((Object)r).name + " on=" + ((Renderer)r).enabled + " mesh=" + ((bool)(r.sharedMesh) ? ((Object)r.sharedMesh).name : "null") + " bones=" + (r.bones != null ? r.bones.Length : 0) + " root=" + ((bool)(r.rootBone) ? ((Object)r.rootBone).name : "null") + "]";
            if (statusCount++ % 2 == 0) ScanScene();
            Log.Info("[Shadow anim] status " + mine + ": ready=" + ready + " animator=" + ((bool)(animator) ? ((Behaviour)animator).enabled + "/" + ((Behaviour)animator).isActiveAndEnabled + " cull=" + animator.cullingMode : "MISSING") +
                " clip=" + clip + " forced=" + (forced != null ? forced.name : "none") + " smr=" + ((bool)(smr) ? ((Object)smr).name : "MISSING") + rend);
        }

        private int statusCount;
        private static float lastScan = -100f;
        private static readonly Dictionary<SkinnedMeshRenderer, Quaternion[]> lastScanRot = new Dictionary<SkinnedMeshRenderer, Quaternion[]>();

        // Every Shadow body drawn anywhere in the scene: where it sits, whether its bones moved since the last check,
        // and how far it is from the T-pose (0 degrees = exactly the T-pose)
        private static void ScanScene()
        {
            if (Time.unscaledTime - lastScan < 4f) return;
            lastScan = Time.unscaledTime;
            Mesh shadowMesh = ShadowTheHedgehog.Modules.ShadowModel.mesh;
            if (!(bool)(shadowMesh)) return;
            foreach (SkinnedMeshRenderer r in Object.FindObjectsOfType<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh != shadowMesh || r.bones == null) continue;
                string path = ((Object)r).name;
                for (Transform t = ((Component)r).transform.parent; (bool)(t); t = t.parent) path = ((Object)t).name + "/" + path;
                Matrix4x4[] bind = r.sharedMesh.bindposes;
                Matrix4x4 toWorld = ((Component)r).transform.localToWorldMatrix;
                float fromRest = 0f;
                int n = Mathf.Min(bind.Length, r.bones.Length);
                Quaternion[] now = new Quaternion[n];
                for (int i = 0; i < n; i++)
                {
                    if (!(bool)(r.bones[i])) continue;
                    now[i] = r.bones[i].localRotation;
                    Quaternion rest = (toWorld * bind[i].inverse).rotation;
                    fromRest = Mathf.Max(fromRest, Quaternion.Angle(rest, r.bones[i].rotation));
                }
                float moved = -1f;
                if (lastScanRot.TryGetValue(r, out Quaternion[] before) && before.Length == n)
                {
                    moved = 0f;
                    for (int i = 0; i < n; i++) moved = Mathf.Max(moved, Quaternion.Angle(before[i], now[i]));
                }
                lastScanRot[r] = now;
                Animator a = ((Component)r).GetComponentInParent<Animator>();
                ShadowAnimator sa = (bool)(a) ? ((Component)a).GetComponent<ShadowAnimator>() : null;
                Log.Info("[Shadow anim] scan " + path + " on=" + ((Renderer)r).enabled + " seen=" + ((Renderer)r).isVisible + " active=" + ((Component)r).gameObject.activeInHierarchy +
                    " animator=" + ((bool)(a) ? ((Object)a).name + "/" + ((Behaviour)a).isActiveAndEnabled : "NONE") + " shadowAnim=" + ((bool)(sa) ? (sa.ready ? "ready" : "not ready") : "NONE") +
                    " root=" + ((bool)(r.rootBone) ? ((Object)r.rootBone).name : "null") + " moved=" + moved.ToString("0") + " fromTpose=" + fromRest.ToString("0"));
            }
        }

        private void LateUpdate()
        {
            Status();
            if (!ready && retries < 20 && (bool)(this))
            {
                retryTimer += Time.deltaTime;
                if (retryTimer > 1f) { retryTimer = 0f; retries++; Start(); } // the model may finish setting up a moment later on other players' games
            }
            if (!ready || !(bool)(smr) || !(bool)(animator) || !((Behaviour)animator).isActiveAndEnabled)
            {
                return;
            }
            int num = boneNames.Length;
            if (lastLocalRot == null)
            {
                lastLocalRot = (Quaternion[])(object)new Quaternion[num];
                snapRot = (Quaternion[])(object)new Quaternion[num];
                lastLocalPos = (Vector3[])(object)new Vector3[num];
                snapPos = (Vector3[])(object)new Vector3[num];
            }
            SkipMixedTransitions();
            ApplyPose();
            UpdateSteps();
            if (fadeTimer > 0f)
            {
                fadeTimer -= Time.deltaTime;
                float num2 = 1f - Mathf.Clamp01(fadeTimer / 0.15f);
                num2 = num2 * num2 * (3f - 2f * num2);
                for (int i = 0; i < order.Length; i++)
                {
                    int num3 = order[i];
                    bones[num3].localRotation = Quaternion.Slerp(snapRot[num3], bones[num3].localRotation, num2);
                    bones[num3].localPosition = Vector3.Lerp(snapPos[num3], bones[num3].localPosition, num2);
                }
            }
            for (int j = 0; j < num; j++)
            {
                if ((bool)(bones[j]))
                {
                    lastLocalRot[j] = bones[j].localRotation;
                    lastLocalPos[j] = bones[j].localPosition;
                }
            }
            hasLast = true;
            LeanWithGround();
        }

        private void LeanWithGround()
        {
            float num = Mathf.Clamp01(groundHugMapped) * (1f - forcedWeight);
            if (forced != null && groundHugClips.Contains(forced.name))
            {
                num += forcedWeight;
            }
            float deltaTime = Time.deltaTime;
            groundHugWeight = Mathf.MoveTowards(groundHugWeight, Mathf.Clamp01(num), deltaTime * 4f);
            if (groundHugWeight <= 0.001f || hipIndex < 0 || hipIndex >= bones.Length || !(bool)(bones[hipIndex]))
            {
                groundTilt = Quaternion.identity;
                return;
            }
            Vector3 position = ((Component)this).transform.position;
            Quaternion val = Quaternion.identity;
            Vector3 val2 = position + Vector3.up * 0.6f;
            Vector3 down = Vector3.down;
            LayerIndex world = LayerIndex.world;
            RaycastHit val3 = default(RaycastHit);
            if (Physics.Raycast(val2, down, out val3, 1.6f, (int)(world.mask), (QueryTriggerInteraction)1) && Vector3.Angle(val3.normal, Vector3.up) < 45f)
            {
                val = Quaternion.FromToRotation(Vector3.up, val3.normal);
            }
            groundTilt = Quaternion.Slerp(groundTilt, val, 1f - Mathf.Exp(-10f * deltaTime));
            Quaternion val4 = Quaternion.Slerp(Quaternion.identity, groundTilt, groundHugWeight);
            Transform val5 = bones[hipIndex];
            val5.position = position + val4 * (val5.position - position);
            val5.rotation = val4 * val5.rotation;
        }

        private void ApplyPose()
        {
            int num = boneNames.Length;
            if (mapScratchRot == null)
            {
                mapScratchRot = (Quaternion[])(object)new Quaternion[num];
                mapScratchPos = (Vector3[])(object)new Vector3[num];
            }
            for (int i = 0; i < num; i++)
            {
                accRot[i] = Vector4.zero;
            }
            accHip = Vector3.zero;
            float mapped = 0f;
            groundHugMapped = 0f;
            menuActive = false;
            squashWeight = 0f;
            squashBones = null;
            stepWeight = 0f;
            stepMap = null;
            UpdateDeath();
            int layerCount = animator.layerCount;
            float num2 = 1f;
            int num3 = layerCount - 1;
            while (num3 >= 0 && num2 > 0.001f)
            {
                float num4 = ((num3 == 0) ? 1f : animator.GetLayerWeight(num3));
                if (!(num4 <= 0.001f))
                {
                    LayerContribution(num3, num4 * num2, ref mapped, out var coverage);
                    num2 *= 1f - Mathf.Clamp01(coverage * num4);
                }
                num3--;
            }
            if (menuActive)
            {
                menuTime += Time.deltaTime;
            }
            else
            {
                menuTime = 0f;
            }
            UpdateForced();
            mirrorWeight = Mathf.MoveTowards(mirrorWeight, mirror ? 1f : 0f, Time.deltaTime / 0.1f);
            if (mapped <= 0.001f && forcedWeight <= 0.001f && mirrorWeight <= 0.001f)
            {
                return;
            }
            for (int j = 0; j < num; j++)
            {
                if ((bool)(bones[j]))
                {
                    capPos[j] = bones[j].position;
                    capRot[j] = bones[j].rotation;
                    capScale[j] = bones[j].localScale;
                }
            }
            if (mirrorWeight > 0.001f)
            {
                Quaternion val = Quaternion.Inverse(((Component)smr).transform.rotation);
                for (int k = 0; k < num; k++)
                {
                    if (!(bool)(bones[k]))
                    {
                        mirDelta[k] = Quaternion.identity;
                    }
                    else
                    {
                        mirRot[k] = val * capRot[k] * Quaternion.Inverse(restRot[k]);
                    }
                }
                for (int l = 0; l < num; l++)
                {
                    Quaternion val2 = mirRot[partner[l]];
                    mirDelta[l] = new Quaternion(val2.x, 0f - val2.y, 0f - val2.z, val2.w);
                }
                Vector3 val3 = ((Component)smr).transform.InverseTransformPoint(capPos[hipIndex]) - restPos[hipIndex];
                val3.x = 0f - val3.x;
                BuildPose(mirDelta, val3, mirRot, mirPos);
                for (int m = 0; m < num; m++)
                {
                    if ((bool)(bones[m]))
                    {
                        capPos[m] = Vector3.Lerp(capPos[m], mirPos[m], mirrorWeight);
                        capRot[m] = Quaternion.Slerp(capRot[m], mirRot[m], mirrorWeight);
                    }
                }
            }
            float num5 = Mathf.Clamp01(mapped);
            ApplyScales(Mathf.Max(num5, (forced != null) ? forcedWeight : 0f));
            if (mapped > 0.001f)
            {
                Quaternion[] array = sampleRot;
                for (int n = 0; n < num; n++)
                {
                    Vector4 val4 = accRot[n];
                    float num6 = Mathf.Sqrt(val4.x * val4.x + val4.y * val4.y + val4.z * val4.z + val4.w * val4.w);
                    array[n] = (Quaternion)((num6 > 1E-06f) ? new Quaternion(val4.x / num6, val4.y / num6, val4.z / num6, val4.w / num6) : Quaternion.identity);
                }
                BuildPose(array, accHip / mapped, mapRot, mapPos);
            }
            if (forcedWeight > 0.001f && forced != null)
            {
                Sample(forced, forcedTime, forcedLoop);
                BuildPose(sampleRot, sampleHip, forRot, forPos);
            }
            for (int num7 = 0; num7 < order.Length; num7++)
            {
                int num8 = order[num7];
                Vector3 val5 = capPos[num8];
                Quaternion val6 = capRot[num8];
                if (mapped > 0.001f)
                {
                    val5 = Vector3.Lerp(val5, mapPos[num8], num5);
                    val6 = Quaternion.Slerp(val6, mapRot[num8], num5);
                }
                if (forcedWeight > 0.001f && forced != null)
                {
                    val5 = Vector3.Lerp(val5, forPos[num8], forcedWeight);
                    val6 = Quaternion.Slerp(val6, forRot[num8], forcedWeight);
                }
                bones[num8].SetPositionAndRotation(val5, val6);
            }
        }

        private void ApplyScales(float w)
        {
            if (w <= 0.001f)
            {
                return;
            }
            float num = 1f;
            for (int i = 0; i < bones.Length; i++)
            {
                if ((bool)(bones[i]))
                {
                    Vector3 val = restLocalScale[i];
                    Vector3 val2 = capScale[i];
                    float num2 = Mathf.Max(new float[3]
                    {
                        val2.x / Mathf.Max(val.x, 1E-05f),
                        val2.y / Mathf.Max(val.y, 1E-05f),
                        val2.z / Mathf.Max(val.z, 1E-05f)
                    });
                    if (num2 > num)
                    {
                        num = num2;
                    }
                }
            }
            num = Mathf.Min(1f + (num - 1f) * 0.7f, 2f);
            for (int j = 0; j < order.Length; j++)
            {
                int num3 = order[j];
                bones[num3].localScale = Vector3.Lerp(capScale[num3], restLocalScale[num3], w);
            }
            if (squashBones == null || !(squashWeight > 0.001f) || !(num > 1.001f))
            {
                return;
            }
            float num4 = Mathf.Lerp(1f, num, Mathf.Clamp01(squashWeight));
            string[] array = squashBones;
            foreach (string value in array)
            {
                int num5 = Array.IndexOf(boneNames, value);
                if (num5 >= 0 && (bool)(bones[num5]))
                {
                    bones[num5].localScale = restLocalScale[num5] * num4;
                }
            }
        }

        private bool InMainState()
        {
            if (!(bool)(bodyMachine) && (bool)(body))
            {
                bodyMachine = EntityStateMachine.FindByCustomName(((Component)body).gameObject, "Body");
            }
            if ((bool)(bodyMachine))
            {
                return bodyMachine.state is GenericCharacterMain;
            }
            return false;
        }

        private void UpdateLanding()
        {
            if (!(bool)(body) || !(bool)(body.characterMotor))
            {
                return;
            }
            if (!body.characterMotor.isGrounded)
            {
                airTime += Time.deltaTime;
                wasGrounded = false;
                return;
            }
            if (!wasGrounded)
            {
                if (airTime > 0.35f && (forced == null || forcedStopping || forcedStopOnGround) && InMainState() && !body.isSprinting && (bool)(body.inputBank) && body.inputBank.moveVector.sqrMagnitude < 0.04f)
                {
                    Play("Shadow_Land", loop: false, stopOnMove: true, holdAtEnd: false, 1f, restart: true);
                }
                else if (forced != null && forcedStopOnGround)
                {
                    forcedStopping = true;
                }
            }
            wasGrounded = true;
            airTime = 0f;
        }

        private void UpdateForced()
        {
            UpdateLanding();
            if (forced == null)
            {
                forcedWeight = 0f;
                return;
            }
            float deltaTime = Time.deltaTime;
            forcedTime += deltaTime * forcedSpeed;
            if (animator.layerCount > 1)
            {
                AnimatorStateInfo currentAnimatorStateInfo = animator.GetCurrentAnimatorStateInfo(1);
                if (!forcedHashKnown)
                {
                    forcedLayerHash = currentAnimatorStateInfo.fullPathHash;
                    forcedHashKnown = true;
                }
                else if (currentAnimatorStateInfo.fullPathHash != forcedLayerHash)
                {
                    clipInfos.Clear();
                    animator.GetCurrentAnimatorClipInfo(1, clipInfos);
                    if (clipInfos.Count > 0 && Array.IndexOf(companionStates, currentAnimatorStateInfo.shortNameHash) < 0)
                    {
                        forcedStopping = true;
                    }
                    forcedLayerHash = currentAnimatorStateInfo.fullPathHash;
                }
            }
            if (!forcedLoop && !forcedHold && forcedTime >= forced.Length)
            {
                forcedStopping = true;
            }
            if (forcedHold)
            {
                forcedHoldTimer += deltaTime;
                if (forcedHoldTimer >= forced.Length + 8f)
                {
                    forcedStopping = true;
                }
            }
            if (forcedStopOnGround && (bool)(body) && (bool)(body.characterMotor) && body.characterMotor.isGrounded && forcedTime > 0.1f)
            {
                forcedStopping = true;
            }
            if (forcedStopOnAction && (bool)(body))
            {
                if (InMainState())
                {
                    forcedSawMain = true;
                }
                else if (forcedSawMain)
                {
                    forcedStopping = true;
                }
                InputBankTest inputBank = body.inputBank;
                if (forcedSawMain && (bool)(inputBank) && (inputBank.skill1.justPressed || inputBank.skill2.justPressed || inputBank.skill3.justPressed || inputBank.skill4.justPressed || inputBank.jump.justPressed))
                {
                    forcedStopping = true;
                }
            }
            if (forcedStopOnMove && (bool)(body) && (bool)(body.inputBank) && body.inputBank.moveVector.sqrMagnitude > 0.04f)
            {
                forcedStopping = true;
            }
            if ((bool)(body) && (bool)(body.healthComponent) && !body.healthComponent.alive)
            {
                forcedStopping = true;
            }
            if (forcedStopping)
            {
                forcedWeight -= deltaTime / fadeOut;
                if (forcedWeight <= 0f)
                {
                    forcedWeight = 0f;
                    forced = null;
                    forcedStopping = false;
                }
            }
            else
            {
                forcedWeight = Mathf.Min(1f, forcedWeight + deltaTime / fadeIn);
            }
        }
    }
}
