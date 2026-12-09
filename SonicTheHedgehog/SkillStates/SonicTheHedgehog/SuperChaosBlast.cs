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
        public static float chargeTime = 8.5f;        // the sphere grows steadily from Shadow to full size in this time, then it goes off
        public static float radius = 250f;            // nearly the whole stage
        public static float damageCoefficient = 80f;  // 8000% damage
        public static float force = 6000f;
        public static float endDelay = 0.8f;
        public static Color warningColor = new Color(1f, 0.62f, 0.12f, 1f);  // orange-gold
        public static Color flashColor = new Color(1f, 0.45f, 0.15f, 0.9f);

        private static GameObject vagrantIndicator, vagrantExplosion;

        private Vector3 origin;
        private bool detonated;
        private float detonateTime;
        private float burstTimer;
        private GameObject indicator;
        private CameraTargetParams.CameraParamsOverrideHandle cameraHandle;
        private uint chargeSound;
        private bool expanding;
        private System.Collections.Generic.List<Material> tintMaterials = new System.Collections.Generic.List<Material>();

        public override void OnEnter()
        {
            base.OnEnter();
            LoadAssets();
            ShadowVoice.Say(base.characterBody, ShadowVoice.blast);
            this.origin = base.characterBody.corePosition;
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.chaosChargeBuff);
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.blastChargeBuff); // 60% less damage taken while it charges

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

            GameObject sphere = ChaosBlastEffects.superAreaIndicator ? ChaosBlastEffects.superAreaIndicator : vagrantIndicator;
            if (sphere)
            {
                this.indicator = Object.Instantiate(sphere, this.origin, Quaternion.identity);
                this.indicator.transform.localScale = Vector3.one * 1f;
                Tint(this.indicator, warningColor);
                foreach (Renderer renderer in this.indicator.GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in renderer.materials) if (m) this.tintMaterials.Add(m);
            }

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

        // The sphere is moved every frame (not 50 times a second), so it grows smoothly at a steady speed
        // and its glow brightens evenly, with no wobble
        public override void Update()
        {
            base.Update();
            if (this.detonated || !this.indicator) return;
            float g = Mathf.Clamp01(base.age / chargeTime);
            this.indicator.transform.position = this.origin;
            this.indicator.transform.localScale = Vector3.one * Mathf.Lerp(3f, radius, g);
            Color c = warningColor * Mathf.Lerp(1.2f, 3f, g);
            c.a = Mathf.Clamp01(warningColor.a);
            foreach (Material m in this.tintMaterials)
            {
                if (!m) continue;
                if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c);
                if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.isAuthority && base.characterMotor) base.characterMotor.velocity = Vector3.zero;

            if (!this.detonated)
            {
                // The sphere grows steadily from Shadow out to the full size of the blast, glowing brighter as it goes
                float g = Mathf.Clamp01(base.fixedAge / chargeTime);
                if (!this.expanding && g >= 0.6f)
                {
                    this.expanding = true; // the Vagrant's charge-up sound for the last part
                    this.chargeSound = Util.PlaySound("Play_vagrant_R_charge", base.gameObject);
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
            // One big golden burst on Shadow (no Wandering Vagrant lightning, no scattered explosions)
            GameObject burst = DoomPowers.ultimateBurstEffect ? DoomPowers.ultimateBurstEffect : ChaosBlastEffects.burstEffect;
            if (burst)
            {
                EffectManager.SpawnEffect(burst, new EffectData { origin = this.origin, scale = 40f }, false);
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
            if (base.characterBody.HasBuff(Buffs.blastChargeBuff)) base.characterBody.RemoveBuff(Buffs.blastChargeBuff);
            SuperShadow.SpendServer(base.characterBody); // Super form ends, Shadow is spent
        }

        public override void OnExit()
        {
            foreach (Material m in this.tintMaterials) if (m) Destroy(m);
            this.tintMaterials.Clear();
            if (this.indicator) Destroy(this.indicator);
            if (this.chargeSound != 0 && !this.detonated) AkSoundEngine.StopPlayingID(this.chargeSound);
            base.PlayAnimation("FullBody, Override", "BufferEmpty");
            ShadowAnimator.Stop(base.GetModelTransform());
            if (base.cameraTargetParams) base.cameraTargetParams.RemoveParamsOverride(this.cameraHandle, 1f);
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.chaosChargeBuff)) base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.blastChargeBuff)) base.characterBody.RemoveBuff(Buffs.blastChargeBuff);
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Frozen;
        }
    }
}
