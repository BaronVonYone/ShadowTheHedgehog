using EntityStates;
using RoR2;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates
{
    // Super Shadow's Chaos Blast. Like the Wandering Vagrant's nova: Shadow gathers all his energy while a huge
    // warning zone grows around him, then everything inside it explodes in a red-gold flash.
    // It's meant to be overkill (the Super form costs all 7 emeralds), so it ends the Super form and leaves
    // Shadow spent for a few seconds (see Modules/SuperShadow.cs).
    public class SuperChaosBlast : BaseState
    {
        // ---- Values you can tune ----
        public static float chargeTime = 3f;          // warning time before it goes off
        public static float radius = 180f;            // most of a stage
        public static float damageCoefficient = 80f;  // 8000% damage
        public static float force = 6000f;
        public static float endDelay = 0.8f;
        public static Color warningColor = new Color(1f, 0.3f, 0.08f, 1f);  // red-gold
        public static Color flashColor = new Color(1f, 0.45f, 0.15f, 0.9f);

        private static GameObject vagrantIndicator, vagrantExplosion;

        private Vector3 origin;
        private bool detonated;
        private float detonateTime;
        private float burstTimer;
        private GameObject indicator;
        private CameraTargetParams.CameraParamsOverrideHandle cameraHandle;
        private uint chargeSound;

        public override void OnEnter()
        {
            base.OnEnter();
            LoadAssets();
            ShadowVoice.Say(base.characterBody, ShadowVoice.blast);
            this.origin = base.characterBody.corePosition;
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.chaosChargeBuff);

            if (base.cameraTargetParams)
            {
                this.cameraHandle = base.cameraTargetParams.AddParamsOverride(new CameraTargetParams.CameraParamsOverrideRequest
                {
                    cameraParamsData = new CharacterCameraParamsData
                    {
                        idealLocalCameraPos = new Vector3(0f, 4f, -40f),
                        pivotVerticalOffset = 1.5f
                    },
                    priority = 2f
                }, chargeTime);
            }

            GameObject sphere = vagrantIndicator ? vagrantIndicator : ChaosBlastEffects.areaIndicator;
            if (sphere)
            {
                this.indicator = Object.Instantiate(sphere, this.origin, Quaternion.identity);
                this.indicator.transform.localScale = Vector3.one * 1f;
                Tint(this.indicator, warningColor);
            }

            this.chargeSound = Util.PlaySound("Play_vagrant_R_charge", base.gameObject);
            Util.PlaySound("Play_shadow_chaosblast_chargeup", base.gameObject);
            base.PlayAnimation("FullBody, Override", "ParryEnter", "Slash.playbackRate", 0.3f);
            ShadowAnimator.Play(base.GetModelTransform(), "Shadow_ChaosBlastCharge", loop: false, stopOnMove: false, holdAtEnd: true, speed: 0.5f, restart: true);
        }

        private static void LoadAssets()
        {
            if (!vagrantIndicator) vagrantIndicator = Load(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Vagrant.VagrantNovaAreaIndicator_prefab);
            if (!vagrantExplosion) vagrantExplosion = Load(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Vagrant.VagrantNovaExplosion_prefab);
        }

        private static GameObject Load(string key)
        {
            try { return Addressables.LoadAssetAsync<GameObject>(key).WaitForCompletion(); }
            catch { return null; }
        }

        // Turn the warning zone red-gold (this instance only)
        private static void Tint(GameObject target, Color color)
        {
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in renderer.materials)
                {
                    if (!m) continue;
                    if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", color);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", color);
                }
            }
            foreach (ParticleSystem ps in target.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                main.startColor = color;
            }
            foreach (Light light in target.GetComponentsInChildren<Light>(true)) light.color = color;
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.isAuthority && base.characterMotor) base.characterMotor.velocity = Vector3.zero;

            if (!this.detonated)
            {
                // The warning zone grows to its full size during the first half of the charge, then throbs
                float t = Mathf.Clamp01(base.fixedAge / (chargeTime * 0.5f));
                float size = Mathf.Lerp(4f, radius, 1f - (1f - t) * (1f - t));
                if (t >= 1f) size *= 1f + 0.015f * Mathf.Sin(base.fixedAge * 18f);
                if (this.indicator)
                {
                    this.indicator.transform.position = this.origin;
                    this.indicator.transform.localScale = Vector3.one * size;
                }

                // Energy gathering around Shadow
                this.burstTimer -= Time.fixedDeltaTime;
                if (this.burstTimer <= 0f && ChaosBlastEffects.burstEffect)
                {
                    this.burstTimer = 0.2f;
                    EffectManager.SpawnEffect(ChaosBlastEffects.burstEffect, new EffectData
                    {
                        origin = this.origin + Random.insideUnitSphere * 3f,
                        scale = Random.Range(2f, 4f) * (0.5f + base.fixedAge / chargeTime)
                    }, false);
                }

                if (base.fixedAge >= chargeTime) Detonate();
                return;
            }

            if (base.isAuthority && base.fixedAge - this.detonateTime >= endDelay) this.outer.SetNextStateToMain();
        }

        private void Detonate()
        {
            this.detonated = true;
            this.detonateTime = base.fixedAge;
            if (this.indicator) Destroy(this.indicator);
            if (this.chargeSound != 0) AkSoundEngine.StopPlayingID(this.chargeSound);

            // Everyone sees and hears it (this runs on every player's game)
            Util.PlaySound("Play_vagrant_R_explode", base.gameObject);
            Util.PlaySound("Play_shadow_chaosblast_explosion", base.gameObject);
            Util.PlaySound("Play_item_use_BFG_explode", base.gameObject);
            ScreenFlash.Play(flashColor, 1.6f);
            if (vagrantExplosion)
            {
                EffectManager.SpawnEffect(vagrantExplosion, new EffectData { origin = this.origin, scale = radius }, false);
            }
            if (ChaosBlastEffects.burstEffect)
            {
                for (int i = 0; i < 24; i++)
                {
                    Vector2 flat = Random.insideUnitCircle * radius * 0.8f;
                    EffectManager.SpawnEffect(ChaosBlastEffects.burstEffect, new EffectData
                    {
                        origin = this.origin + new Vector3(flat.x, Random.Range(-5f, 15f), flat.y),
                        scale = Random.Range(15f, 30f)
                    }, false);
                }
            }
            base.PlayAnimation("FullBody, Override", "ParryRelease", "Slash.playbackRate", endDelay);
            if (base.isAuthority) base.AddRecoil(-4f, 4f, -2f, 2f);

            if (!NetworkServer.active) return;
            new BlastAttack
            {
                attacker = base.gameObject,
                inflictor = base.gameObject,
                teamIndex = base.GetTeam(),
                position = this.origin,
                radius = radius,
                falloffModel = BlastAttack.FalloffModel.None,
                baseDamage = damageCoefficient * this.damageStat,
                baseForce = force,
                procCoefficient = 1f,
                crit = base.RollCrit(),
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Special),
                attackerFiltering = AttackerFiltering.NeverHitSelf,
            }.Fire();
            if (base.characterBody.HasBuff(Buffs.chaosChargeBuff)) base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            SuperShadow.SpendServer(base.characterBody); // Super form ends, Shadow is spent
        }

        public override void OnExit()
        {
            if (this.indicator) Destroy(this.indicator);
            if (this.chargeSound != 0 && !this.detonated) AkSoundEngine.StopPlayingID(this.chargeSound);
            base.PlayAnimation("FullBody, Override", "BufferEmpty");
            ShadowAnimator.Stop(base.GetModelTransform());
            if (base.cameraTargetParams) base.cameraTargetParams.RemoveParamsOverride(this.cameraHandle, 1f);
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.chaosChargeBuff)) base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Frozen;
        }
    }
}
