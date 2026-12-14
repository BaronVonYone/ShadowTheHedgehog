using EntityStates;
using RoR2;
using RoR2.Skills;
using ShadowTheHedgehog.Modules;
using ShadowTheHedgehog.SkillStates;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.Components
{
    // Limiter gauge + Limiter Release on its own key (default X, set in the config / Risk of Options).
    // The gauge (0-100) fills from damage you deal and is shown as the number on the gauge buff icon.
    // X from 25% gauge: limiters off (gauge drains). X again: turn back with a shockwave from what's left.
    // Letting the gauge run out leaves you exhausted for a few seconds.
    public class ShadowPowerController : MonoBehaviour
    {
        // ---- Values you can tune ----
        public static float gaugePerDamageCoefficient = 1f; // +1 gauge per 100% damage dealt
        public static float releasedGaugeFraction = 0.25f;  // with the rings off, hits still give back a quarter of that
        public static int minGaugeToActivate = 25;
        public static float gaugeDrainPerSecond = 7f;        // Ultimate Life Form drain at level 1 (about 14s from a full gauge)...
        public static float drainReductionPerLevel = 0.06f;  // ...drains slower every level (level 30: about 2.5/s, ~40s)
        public static float minGaugeDrainPerSecond = 1.5f;

        // ---- Doom Mode stats (tap the special): weak at the start, grow with level and items ----
        // Ultimate Life Form (limiters off) gets the same, times ultimateMultiplier
        public static float ultimateMultiplier = 1.5f;
        public static float doomDamage = 0.2f, doomDamagePerLevel = 0.03f;         // +20% damage, +3% per level
        public static float doomAttackSpeed = 0.2f, doomAttackSpeedPerLevel = 0.03f;
        public static float doomMoveSpeed = 0.15f, doomMoveSpeedPerLevel = 0.01f, doomMaxMoveSpeed = 0.5f;
        public static float doomArmor = 5f, doomArmorPerLevel = 1f;
        public static float doomRegen = 1f, doomRegenPerLevel = 0.3f;
        public static float doomLifesteal = 0.01f, doomLifestealPerLevel = 0.001f; // heal 1% of damage dealt, +0.1% per level (level 30: ~3.9%)

        // Doom Mode lifesteal (Ultimate Life Form: 1.5x). 0 when not in either mode.
        public static float LifestealFraction(CharacterBody body)
        {
            if (!HasDoomPowers(body)) return 0f;
            float fraction = doomLifesteal + doomLifestealPerLevel * Mathf.Max(0f, body.level - 1f);
            return body.HasBuff(Buffs.limiterBuff) ? fraction * ultimateMultiplier : fraction;
        }

        public static float DrainPerSecond(CharacterBody body)
        {
            float level = body ? Mathf.Max(0f, body.level - 1f) : 0f;
            return Mathf.Max(minGaugeDrainPerSecond, gaugeDrainPerSecond / (1f + drainReductionPerLevel * level));
        }

        public static void DoomModeStats(CharacterBody self, R2API.RecalculateStatsAPI.StatHookEventArgs stats, float multiplier = 1f)
        {
            float level = Mathf.Max(0f, self.level - 1f);
            int items = CountItems(self);
            stats.damageMultAdd += (doomDamage + doomDamagePerLevel * level + bonusPerItem * items) * multiplier;
            stats.attackSpeedMultAdd += (doomAttackSpeed + doomAttackSpeedPerLevel * level + bonusPerItem * items) * multiplier;
            stats.moveSpeedMultAdd += Mathf.Min(doomMaxMoveSpeed, doomMoveSpeed + doomMoveSpeedPerLevel * level) * multiplier;
            stats.armorAdd += (doomArmor + doomArmorPerLevel * level + armorPerItem * items) * multiplier;
            stats.baseRegenAdd += (doomRegen + doomRegenPerLevel * level) * multiplier;
        }

        // Doom Mode or Ultimate Life Form: Doom Spears and Doom Blast
        public static bool HasDoomPowers(CharacterBody body) => body && (body.HasBuff(Buffs.chaosModeBuff) || body.HasBuff(Buffs.limiterBuff));
        public static float exhaustedDuration = 6f;
        public static float ultimateCooldown = 30f; // after the Ultimate Life Form ends, however it ends
        public static float tiredDuration = 5f;     // after it ends: Shadow is tired (no Chaos skills, short air dash)
        public const int maxGauge = 100;

        // ---- Ultimate Life Form (limiters off) ----
        public static int gaugePerKill = 1;          // kills refill the gauge while in Ultimate Life Form...
        public static int gaugePerEliteKill = 3;
        public static int gaugePerBossKill = 15;
        public static float bonusPerItem = 0.01f;    // +1% damage and attack speed per item held
        public static float armorPerItem = 0.5f;     // +0.5 armor per item held
        public static int maxItemsCounted = 150;

        // Every item Shadow holds makes Doom Mode / Ultimate Life Form stronger
        public static int CountItems(CharacterBody body)
        {
            Inventory inventory = body ? body.inventory : null;
            if (!inventory) return 0;
            int total = 0;
            foreach (ItemTier tier in new[] { ItemTier.Tier1, ItemTier.Tier2, ItemTier.Tier3, ItemTier.Boss, ItemTier.Lunar,
                ItemTier.VoidTier1, ItemTier.VoidTier2, ItemTier.VoidTier3, ItemTier.VoidBoss })
            {
                total += inventory.GetTotalItemCountOfTier(tier);
            }
            return Mathf.Min(total, maxItemsCounted);
        }

        // Server: a kill while in Ultimate Life Form feeds the gauge, so the mode lasts longer in big fights
        public void AddGaugeFromKill(CharacterBody victim)
        {
            if (!NetworkServer.active || !LimitersOff || !victim || this.blastLock) return;
            int amount = victim.isChampion || victim.isBoss ? gaugePerBossKill : victim.isElite ? gaugePerEliteKill : gaugePerKill;
            SetGauge(Mathf.Min(maxGauge, Gauge + amount));
        }

        private CharacterBody body;
        private PowerBoostLogic boostLogic;
        private EntityStateMachine bodyStateMachine;
        private float gaugeRemainder; // fractions of a gauge point, server only

        // Visuals while limiters are off (runs for every player, so everyone sees it)
        private EffectManagerHelper auraHelper;
        private GameObject aura;
        private TemporaryOverlayInstance overlay;

        public int Gauge => this.body ? this.body.GetBuffCount(Buffs.limiterGaugeBuff) : 0;
        // Seconds left before the Ultimate Life Form can be used again (0 = ready)
        public float UltimateCooldown
        {
            get
            {
                if (!this.body || !this.body.HasBuff(Buffs.limiterCooldownDebuff)) return 0f;
                foreach (CharacterBody.TimedBuff t in this.body.timedBuffs)
                    if (t.buffIndex == Buffs.limiterCooldownDebuff.buffIndex) return t.timer;
                return 1f; // other players' games don't see the timer, only that it's recharging
            }
        }
        public bool LimitersOff => this.body && this.body.HasBuff(Buffs.limiterBuff);

        private void Awake()
        {
            this.body = GetComponent<CharacterBody>();
            this.boostLogic = GetComponent<PowerBoostLogic>();
        }

        private void Start()
        {
            this.bodyStateMachine = EntityStateMachine.FindByCustomName(gameObject, "Body");
            AttachShadowAnimator();
        }

        private bool spentLocked;
        private bool animatorAttached;
        private float attachTimer;
        private bool wasActive; // server: limiters were off last tick

        private void Update()
        {
            UpdateVisuals();
            UpdateDoomIcons();
            if (!this.animatorAttached)
            {
                this.attachTimer += Time.deltaTime;
                if (this.attachTimer > 1f) { this.attachTimer = 0f; AttachShadowAnimator(); } // other players' models can finish loading late
            }
            Modules.SuperShadow.UpdateLocks(this.body, ref this.spentLocked); // spent after Super Chaos Blast: no Chaos skills
            if (Modules.ShadowModel.mesh && this.body && this.body.modelLocator) Modules.ShadowModel.Enforce(this.body.modelLocator.modelTransform); // keep Shadow's mesh if anything puts Sonic's back
            if (!this.body || !this.body.hasEffectiveAuthority || !this.bodyStateMachine) return;
            if (!Config.LimiterReleaseKey().Value.IsDown()) return;

            // Don't trigger while typing in chat or in menus
            LocalUser localUser = LocalUserManager.GetFirstLocalUser();
            if (localUser != null && localUser.isUIFocused) return;
            if (!this.body.healthComponent || !this.body.healthComponent.alive) return;

            if (Modules.SuperShadow.IsSuper(this.body)) return; // Super Shadow already has the Ultimate Life Form's power
            if (LimitersOff)
            {
                this.bodyStateMachine.SetInterruptState(new LimiterEnd(), InterruptPriority.PrioritySkill);
            }
            else if (Gauge >= minGaugeToActivate && !this.body.HasBuff(Buffs.limiterCooldownDebuff))
            {
                this.bodyStateMachine.SetInterruptState(new LimiterRelease(), InterruptPriority.PrioritySkill);
            }
        }

        // Shadow's own animations (Components/ShadowAnimator.cs) go on the model's Animator
        private void AttachShadowAnimator()
        {
            Transform model = this.body && this.body.modelLocator ? this.body.modelLocator.modelTransform : null;
            Animator animator = model ? model.GetComponentInChildren<Animator>(true) : null;
            if (animator && !animator.GetComponent<ShadowAnimator>()) animator.gameObject.AddComponent<ShadowAnimator>();
            bool attached = animator && animator.GetComponent<ShadowAnimator>();
            if (attached != this.animatorAttached || !attached)
                Log.Info("[Shadow anim] attach " + (this.body && this.body.hasEffectiveAuthority ? "mine" : "other player") + ": model=" + (model ? model.name : "MISSING") + " animator=" + (animator ? animator.name : "MISSING") + " attached=" + attached);
            this.animatorAttached = attached;
            // Glowing jet-shoe trails while sprinting (Components/ShadowJetTrails.cs)
            if (model && !model.GetComponentInChildren<ShadowJetTrails>(true)) model.gameObject.AddComponent<ShadowJetTrails>();
        }

        private void FixedUpdate()
        {
            if (!NetworkServer.active || !this.body) return;

            // Super Shadow: no Doom Mode or Ultimate Life Form (their stats are built into Super)
            if (Modules.SuperShadow.IsSuper(this.body))
            {
                if (this.body.HasBuff(Buffs.chaosModeBuff)) this.body.ClearTimedBuffs(Buffs.chaosModeBuff);
                if (this.body.HasBuff(Buffs.limiterBuff)) this.body.RemoveBuff(Buffs.limiterBuff);
            }

            bool active = LimitersOff;
            if (this.wasActive && !active && !this.body.HasBuff(Buffs.limiterCooldownDebuff)) StartUltimateCooldown(); // ended some other way: recharge time
            this.wasActive = active;
            if (this.boostLogic)
            {
                this.boostLogic.alwaysMaxBoost = active; // infinite boost while limiters are off
            }

            if (active)
            {
                this.gaugeRemainder -= DrainPerSecond(this.body) * Time.fixedDeltaTime; // lasts longer as you level
                if (this.gaugeRemainder <= -1f)
                {
                    int drain = Mathf.FloorToInt(-this.gaugeRemainder);
                    this.gaugeRemainder += drain;
                    int newGauge = Mathf.Max(0, Gauge - drain);
                    SetGauge(newGauge);
                    if (newGauge <= 0 && !this.blastLock) // a Chaos Blast in progress ends it itself, without exhaustion
                    {
                        // Burned out
                        this.body.RemoveBuff(Buffs.limiterBuff);
                        this.body.AddTimedBuff(Buffs.limiterExhaustedDebuff, exhaustedDuration);
                        StartUltimateCooldown();
                        this.gaugeRemainder = 0f;
                    }
                }
            }
        }

        // 0 = nothing, 1 = Doom Mode, 2 = Ultimate Life Form / limiters off (wins if both are active)
        private int visualMode;
        public static string chaosModeOverlayMaterial = "Materials/matMercEnergized"; // fallback only; Chaos Mode uses the red glow from ChaosBlastEffects.chaosModeOverlay

        public bool ChaosModeOn => this.body && this.body.HasBuff(Buffs.chaosModeBuff);

        private void UpdateVisuals()
        {
            int wanted = LimitersOff ? 2 : (ChaosModeOn ? 1 : 0);
            if (wanted == this.visualMode) return;
            HideGlow();
            this.visualMode = wanted;
            if (wanted == 2) ShowUltimateLook();
            else if (wanted == 1)
            {
                ShowDoomLook();
            }
        }

        private void ShowUltimateLook()
        {
            // Ultimate Life Form (limiters off): golden glow
            if (Modules.ChaosBlastEffects.limiterGlowOverlay) AddOverlay(Modules.ChaosBlastEffects.limiterGlowOverlay);
            else AddOverlay("Materials/matOnHelfire");
        }

        private void ShowDoomLook()
        {
            // Doom Mode: deep crimson glow and dark red flames
            if (Modules.ChaosBlastEffects.doomModeOverlay) AddOverlay(Modules.ChaosBlastEffects.doomModeOverlay);
            else if (Modules.ChaosBlastEffects.chaosModeOverlay) AddOverlay(Modules.ChaosBlastEffects.chaosModeOverlay);
            AddChaosFire();
        }

        private void AddOverlay(string materialPath)
        {
            AddOverlay(LegacyResourcesAPI.Load<Material>(materialPath));
        }

        private void AddOverlay(Material glow)
        {
            CharacterModel model = this.body.modelLocator && this.body.modelLocator.modelTransform
                ? this.body.modelLocator.modelTransform.GetComponent<CharacterModel>() : null;
            if (glow && model)
            {
                this.overlay = TemporaryOverlayManager.AddOverlay(model.gameObject);
                this.overlay.originalMaterial = glow;
                this.overlay.animateShaderAlpha = false; // stays until we remove it
                this.overlay.destroyComponentOnEnd = false;
                this.overlay.destroyObjectOnEnd = false;
                this.overlay.inspectorCharacterModel = model;
                this.overlay.Start();
            }
        }

        // Red flames licking off the body in Chaos Mode (the game's burn effect, recolored)
        private BurnEffectController chaosFire;

        private void AddChaosFire()
        {
            Transform model = this.body.modelLocator ? this.body.modelLocator.modelTransform : null;
            BurnEffectController.EffectParams fire = Modules.ChaosBlastEffects.GetChaosModeFire();
            if (model && fire != null)
            {
                this.chaosFire = model.gameObject.AddComponent<BurnEffectController>();
                this.chaosFire.effectType = fire;
                this.chaosFire.target = model.gameObject;
            }
        }

        private void HideGlow()
        {
            if (this.chaosFire)
            {
                Destroy(this.chaosFire);
                this.chaosFire = null;
            }

            if (this.auraHelper)
            {
                EffectManager.ReturnToPoolOrDestroyInstance(this.auraHelper, ref this.aura);
            }
            else if (this.aura)
            {
                Destroy(this.aura);
            }
            this.auraHelper = null;
            this.aura = null;

            if (this.overlay != null)
            {
                this.overlay.animateShaderAlpha = false;
                this.overlay.Destroy();
                this.overlay = null;
            }
        }

        private void OnDestroy()
        {
            HideGlow();
            if (this.body && this.body.hasEffectiveAuthority) SetDoomIcons(false, -1);
        }

        // The local player's HUD shows the Doom icons for Chaos Spear and Chaos Power while Doom Mode / Ultimate Life Form is on
        // While Chaos Power is held, its icon shows what letting go does: Doom Mode -> Chaos Control -> Chaos Blast
        private static int iconState = -1;
        private static Sprite spearIcon, doomSpearIcon, powerIcon, controlIcon, blastIcon;
        private void UpdateDoomIcons()
        {
            if (!this.body || !this.body.hasEffectiveAuthority) return;
            EntityState state = this.bodyStateMachine ? this.bodyStateMachine.state : null;
            int stage = -1;   // -1 = not holding
            if (state is ChaosPower charging)
                stage = charging.HoldTime < charging.ControlHoldTime ? 0 : charging.HoldTime < charging.BlastHoldTime ? 1 : 2;
            else if (state is ChaosBlastDetonate) stage = 2;
            SetDoomIcons(HasDoomPowers(this.body), stage);
        }

        private static void SetDoomIcons(bool doom, int stage)
        {
            int wanted = (doom ? 1 : 0) + (stage + 1) * 2;
            if (wanted == iconState) return;
            SkillDef spear = Modules.Survivors.ShadowTheHedgehogCharacter.chaosSpearSkillDef;
            SkillDef power = Modules.Survivors.ShadowTheHedgehogCharacter.chaosPowerSkillDef;
            if (!spear || !power) return;
            if (!spearIcon) { spearIcon = spear.icon; powerIcon = power.icon; }
            if (!doomSpearIcon) { doomSpearIcon = ShadowModel.Icon("icoDoomSpear"); controlIcon = ShadowModel.Icon("icoChaosControl"); blastIcon = ShadowModel.Icon("icoChaosBlast"); }
            spear.icon = doom && doomSpearIcon ? doomSpearIcon : spearIcon;
            switch (stage)
            {
                case 1: power.icon = controlIcon ? controlIcon : powerIcon; break;        // Chaos Control
                case 2: power.icon = blastIcon ? blastIcon : powerIcon; break;            // Chaos Blast
                default: power.icon = powerIcon; break;                                   // Doom eye: tap = Doom Mode
            }
            iconState = wanted;
        }

        // Server: called from the damage hook
        public void AddGaugeFromDamage(float damageCoefficient)
        {
            if (!NetworkServer.active || damageCoefficient <= 0f || this.blastLock) return;
            this.gaugeRemainder += damageCoefficient * gaugePerDamageCoefficient * (LimitersOff ? releasedGaugeFraction : 1f);
            if (this.gaugeRemainder >= 1f)
            {
                int add = Mathf.FloorToInt(this.gaugeRemainder);
                this.gaugeRemainder -= add;
                SetGauge(Mathf.Min(maxGauge, Gauge + add));
            }
        }

        // Server: true while Chaos Blast is going off, so its hits and kills give no gauge
        public bool blastLock;

        // Hits with this damage type give no gauge (the shockwave when you turn back with X)
        public static R2API.DamageAPI.ModdedDamageType noGaugeDamageType;

        // Server: Chaos Blast with the rings off uses up the Ultimate Life Form (no exhaustion, gauge emptied)
        // Server: the Ultimate Life Form has ended, it needs ultimateCooldown seconds to recharge
        public void StartUltimateCooldown()
        {
            if (!NetworkServer.active || !this.body) return;
            this.body.ClearTimedBuffs(Buffs.limiterCooldownDebuff);
            this.body.AddTimedBuff(Buffs.limiterCooldownDebuff, ultimateCooldown);
            // Tired: for a few seconds no Chaos Spear / Chaos Power, and air Chaos Control is only a short dash
            if (Buffs.ultimateTiredDebuff && !Modules.SuperShadow.IsSuper(this.body))
            {
                this.body.ClearTimedBuffs(Buffs.ultimateTiredDebuff);
                this.body.AddTimedBuff(Buffs.ultimateTiredDebuff, tiredDuration);
            }
            this.wasActive = false;
        }

        public void EndUltimateByBlast()
        {
            if (!NetworkServer.active || !this.body) return;
            if (this.body.HasBuff(Buffs.limiterBuff)) this.body.RemoveBuff(Buffs.limiterBuff);
            SetGauge(0);
            this.gaugeRemainder = 0f;
            StartUltimateCooldown();
        }

        public void SetGauge(int value)
        {
            if (!NetworkServer.active || !this.body) return;
            this.body.SetBuffCount(Buffs.limiterGaugeBuff.buffIndex, Mathf.Clamp(value, 0, maxGauge));
        }
    }
}
