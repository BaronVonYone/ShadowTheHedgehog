using System.Collections.Generic;
using EntityStates;
using RoR2;
using RoR2.Projectile;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates
{
    // Special. What happens depends on how long you hold the button:
    //   Tap  (released before 2s)  -> Chaos Mode:    buffs for a while (regen, speed, attack speed, damage, damage reduction)
    //   Hold (released 2s to 5s)   -> Chaos Control: enemies are slowed by 80% and enemy projectiles can't hurt you
    //   Hold (5s)                  -> Chaos Blast:   huge explosion, uses up the whole boost meter
    // While holding you take 50% less damage.
    public class ChaosPower : BaseSkillState
    {
        // ---- Values you can tune ----
        public static float chaosControlHoldTime = 2f;
        public static float chaosBlastHoldTime = 5f;
        public static float holdMoveSpeedMultiplier = 0.5f;

        public static float chaosModeDuration = 10f;           // Doom Mode length at level 1...
        public static float chaosModeDurationPerLevel = 0.7f;  // ...+0.7s per level (level 15: ~20s, level 30: ~30s)

        public static float chaosControlDuration = 11f;
        // Time slows down gradually: enemies are this much slower at these moments after activation
        public static float[] slowStageTimes = { 0f, 0.6f, 1.3f, 2f };
        public static float[] slowStageAmounts = { 0.1f, 0.3f, 0.6f, 0.8f };
        public static float chaosControlRange = 100f;
        public static float projectileSlowMultiplier = 0.2f;   // projectiles already in the air fly at 20% speed

        public static float blastRadius = 40f;
        public static float blastRadiusPerLevel = 0.025f;  // +2.5% size per level (level 30: about 1.7x)
        public static float doomRadiusMultiplier = 1.5f; // Ultimate Life Form (limiters off): 50% bigger again
        public static float maxBlastRadius = 150f;

        public static float BlastRadiusFor(CharacterBody body)
        {
            if (!body) return blastRadius;
            float radius = blastRadius * (1f + blastRadiusPerLevel * Mathf.Max(0f, body.level - 1f));
            if (body.HasBuff(Buffs.limiterBuff)) radius *= doomRadiusMultiplier;
            return Mathf.Min(radius, maxBlastRadius);
        }
        public static float blastMinDamage = 5f;   // 500% damage with an empty boost meter
        public static float blastMaxDamage = 30f;  // 3000% damage with a full boost meter
        public static float blastForce = 3000f;

        // Limiters off: faster holds, and Chaos Blast is free and always at full power
        public static float limiterControlHoldTime = 1.25f;
        public static float limiterBlastHoldTime = 2.5f;

        // Read by the HUD to show which power you'd get if you let go now
        public float HoldTime => base.fixedAge;
        public float ControlHoldTime => this.controlHoldTime;
        public float BlastHoldTime => this.blastHoldTime;

        private bool reachedControl;
        private float controlHoldTime;
        private float blastHoldTime;
        private bool finished;

        public override void OnEnter()
        {
            base.OnEnter();
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.chaosChargeBuff);
            bool limitersOff = base.characterBody.HasBuff(Buffs.limiterBuff);
            this.controlHoldTime = limitersOff ? limiterControlHoldTime : chaosControlHoldTime;
            this.blastHoldTime = limitersOff ? limiterBlastHoldTime : chaosBlastHoldTime;
            Util.PlaySound("Play_mage_m2_charge", base.gameObject);
            base.PlayAnimation("FullBody, Override", "ParryEnter", "Slash.playbackRate", 0.3f);
            // Shadow's Chaos Blast charge pose, held on its first frame while you decide
            ShadowAnimator.Play(base.GetModelTransform(), "Shadow_ChaosBlastCharge", loop: false, stopOnMove: false, holdAtEnd: true, speed: 0f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.characterMotor && base.inputBank) base.characterMotor.moveDirection = base.inputBank.moveVector * holdMoveSpeedMultiplier; // walk slowly while holding
            base.characterBody.isSprinting = false;
            ChaosSpear.Hover(base.characterMotor);

            if (!this.reachedControl && base.fixedAge >= this.controlHoldTime)
            {
                this.reachedControl = true;
                Util.PlaySound("Play_hedgehogutils_lockon", base.gameObject); // "ding": Chaos Control is ready
                // ...and a quick flash on the player's own screen: green (golden while Super)
                if (base.isAuthority)
                    Components.ScreenFlash.Play(Modules.SuperShadow.IsSuper(base.characterBody) ? new Color(1f, 0.8f, 0.25f, 0.35f) : new Color(0.12f, 0.55f, 0.22f, 0.22f), 0.6f);
            }

            if (!base.isAuthority || this.finished) return;

            if (base.fixedAge >= this.blastHoldTime)
            {
                Finish(2);
            }
            else if (!base.inputBank.skill4.down)
            {
                Finish(base.fixedAge >= this.controlHoldTime ? 1 : 0);
            }
        }

        // 0 = Chaos Mode, 1 = Chaos Control, 2 = Chaos Blast. Runs on the player's own game;
        // the effect is sent to the server through a short follow-up state.
        // Extra cooldown on top of the 18s base: Chaos Control 24s, Chaos Blast 30s (cooldown items shrink it too)
        public static float chaosControlExtraCooldown = 6f;
        public static float chaosBlastExtraCooldown = 12f;

        private void Finish(int power)
        {
            this.finished = true;
            float extra = power == 2 ? chaosBlastExtraCooldown : power == 1 ? chaosControlExtraCooldown : 0f;
            GenericSkill special = base.skillLocator ? base.skillLocator.special : null;
            if (special && extra > 0f) special.rechargeStopwatch = -extra * special.cooldownScale;
            if (power == 2) this.outer.SetNextState(Modules.SuperShadow.IsSuper(base.characterBody) ? (EntityState)new SuperChaosBlast() : new ChaosBlastDetonate());
            else this.outer.SetNextState(new ChaosPowerRelease { power = power });
        }

        public override void OnExit()
        {
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.chaosChargeBuff))
            {
                base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            }
            if (!this.finished) base.PlayAnimation("FullBody, Override", "BufferEmpty"); // interrupted: drop the pose
            if (!this.finished) ShadowAnimator.Stop(base.GetModelTransform());
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }

    public class ChaosPowerRelease : BaseState
    {
        public int power;
        private const float duration = 0.3f;

        public override void OnEnter()
        {
            base.OnEnter();
            base.PlayAnimation("FullBody, Override", "ParryRelease", "Slash.playbackRate", duration);
            if (!(this.power == 0 && Modules.SuperShadow.IsSuper(base.characterBody))) // no Doom Mode while Super
                Components.ShadowVoice.Say(base.characterBody, this.power == 0 ? Components.ShadowVoice.doom : Components.ShadowVoice.control);
            if (this.power == 0)
            {
                // Chaos Mode: Shadow's activation pose; moving cancels it
                ShadowAnimator.Play(base.GetModelTransform(), "Shadow_ChaosModeActivate", loop: false, stopOnMove: true, restart: true);
            }
            else
            {
                ShadowAnimator.Stop(base.GetModelTransform());
            }
            if (NetworkServer.active)
            {
                switch (this.power)
                {
                    case 0: ChaosMode(); break;
                    case 1: ChaosControlTime(); break;
                }
            }
        }

        private void ChaosMode()
        {
            if (Modules.SuperShadow.IsSuper(base.characterBody)) return; // no Doom Mode while Super
            Util.PlaySound("Play_shadow_chaosmode_start", base.gameObject);
            float duration = ChaosPower.chaosModeDuration + ChaosPower.chaosModeDurationPerLevel * Mathf.Max(0f, base.characterBody.level - 1f);
            base.characterBody.AddTimedBuff(Buffs.chaosModeBuff, duration); // Doom Mode
        }

        private void ChaosControlTime()
        {
            Util.PlaySound("Play_shadow_chaossnap", base.gameObject);
            base.characterBody.AddTimedBuff(Buffs.chaosControlBuff, ChaosPower.chaosControlDuration);

            Vector3 center = base.characterBody.corePosition;
            float rangeSqr = ChaosPower.chaosControlRange * ChaosPower.chaosControlRange;
            TeamIndex myTeam = base.GetTeam();

            // Enemies and enemy projectiles in range; ChaosControlRamp slows them down step by step
            List<CharacterBody> enemies = new List<CharacterBody>();
            foreach (CharacterBody body in CharacterBody.readOnlyInstancesList)
            {
                if (!body || !body.healthComponent || !body.healthComponent.alive) continue;
                if (!FriendlyFireManager.ShouldDirectHitProceed(body.healthComponent, myTeam)) continue;
                if (body.teamComponent && body.teamComponent.teamIndex == myTeam) continue;
                if ((body.corePosition - center).sqrMagnitude > rangeSqr) continue;
                enemies.Add(body);
            }
            List<ProjectileController> projectiles = new List<ProjectileController>();
            foreach (ProjectileController projectile in InstanceTracker.GetInstancesList<ProjectileController>())
            {
                if (!projectile || projectile.teamFilter.teamIndex == myTeam) continue;
                if ((projectile.transform.position - center).sqrMagnitude > rangeSqr) continue;
                projectiles.Add(projectile);
            }
            ChaosControlRamp ramp = base.gameObject.AddComponent<ChaosControlRamp>();
            ramp.enemies = enemies;
            ramp.projectiles = projectiles;
            ramp.golden = Modules.SuperShadow.IsSuper(base.characterBody);
            ramp.center = center;
            ramp.rangeSqr = rangeSqr;
            ramp.team = myTeam;
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            ChaosSpear.Hover(base.characterMotor);
            if (base.isAuthority && base.fixedAge >= duration) this.outer.SetNextStateToMain();
        }

        public override void OnExit()
        {
            base.PlayAnimation("FullBody, Override", "BufferEmpty");
            base.OnExit();
        }

        public override void OnSerialize(NetworkWriter writer)
        {
            base.OnSerialize(writer);
            writer.Write(this.power);
        }

        public override void OnDeserialize(NetworkReader reader)
        {
            base.OnDeserialize(reader);
            this.power = reader.ReadInt32();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }

    // Chaos Blast: a short red/black charge, then the sphere grows while smaller hits tick inside it,
    // and it ends with one big explosion.
    //   Ticks:  8 hits over 4s of 100-300% (based on the boost meter)
    //   Finale: 500-3000% (based on the boost meter). Limiters off: free and always full power.
    public class ChaosBlastDetonate : BaseState
    {
        // ---- Values you can tune ----
        public static float chargeTime = 0.5f;       // freeze + gathering before it goes off
        public static float expandTime = 0.35f;      // how fast the sphere grows to full size
        public static float tickPhaseDuration = 4f;  // explosions keep going for this long before the big final explosion
        public static int tickCount = 8;             // smaller hits during that time (one every 0.5s)
        public static float tickMinDamage = 1f;      // 100% per tick with an empty meter
        public static float tickMaxDamage = 3f;      // 300% per tick with a full meter
        public static float tickProcCoefficient = 0.5f;
        public static float burstInterval = 0.15f;
        public static int burstsPerTick = 3;
        public static float endDelay = 0.4f;
        public static float startRadius = 4f;
        public static float cameraDistance = 26f;    // camera pulls back this far while it goes off

        private Vector3 origin;
        private bool detonated;
        private bool finished;
        private float detonateTime;
        private float burstTimer;
        private int ticksDone;
        private float meterFraction; // server only
        private float spin;
        private GameObject indicator;
        private CameraTargetParams.CameraParamsOverrideHandle cameraHandle;
        private float maxRadius;  // grows with level, bigger in Ultimate Life Form
        private bool endsUltimate; // server: blasted with the rings off
        private bool ultimate; // Ultimate Life Form: amber-gold instead of Doom's dark crimson
        private bool doom;   // limiters off: Doom Blast (black/crimson, tentacles pull enemies in, adds Doom marks)
        public static int doomTendrilsPerTick = 8;
        private static readonly Vector3 spinAxis = new Vector3(0.25f, 1f, 0.15f).normalized;

        public override void OnEnter()
        {
            base.OnEnter();
            Components.ShadowVoice.Say(base.characterBody, Components.ShadowVoice.blast);
            this.origin = base.characterBody.corePosition;
            this.doom = ShadowPowerController.HasDoomPowers(base.characterBody) && DoomPowers.areaIndicator; // Doom Mode or Ultimate Life Form
            this.ultimate = base.characterBody.HasBuff(Buffs.limiterBuff);
            this.maxRadius = ChaosPower.BlastRadiusFor(base.characterBody);
            float sizeScale = this.maxRadius / ChaosPower.blastRadius;
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.chaosChargeBuff); // keeps the +armor until the finale

            if (base.cameraTargetParams)
            {
                this.cameraHandle = base.cameraTargetParams.AddParamsOverride(new CameraTargetParams.CameraParamsOverrideRequest
                {
                    cameraParamsData = new CharacterCameraParamsData
                    {
                        idealLocalCameraPos = new Vector3(0f, 2f, -Mathf.Min(cameraDistance * Mathf.Sqrt(sizeScale), 60f)), // pull back further for a bigger blast
                        pivotVerticalOffset = 1.1f
                    },
                    priority = 2f
                }, 0.5f);
            }

            GameObject sphere = this.ultimate && DoomPowers.ultimateAreaIndicator ? DoomPowers.ultimateAreaIndicator
                : this.doom ? DoomPowers.areaIndicator : ChaosBlastEffects.areaIndicator;
            if (sphere)
            {
                this.indicator = Object.Instantiate(sphere, this.origin, Quaternion.identity);
                this.indicator.transform.localScale = Vector3.one * startRadius;
            }
            Util.PlaySound("Play_shadow_chaosblast_chargeup", base.gameObject);
            base.PlayAnimation("FullBody, Override", "ParryEnter", "Slash.playbackRate", 0.3f);
            ShadowAnimator.Play(base.GetModelTransform(), "Shadow_ChaosBlastCharge", loop: false, stopOnMove: false, holdAtEnd: true, speed: 1f, restart: true);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.isAuthority && base.characterMotor) base.characterMotor.velocity = Vector3.zero;
            this.spin = (this.spin + 25f * Time.fixedDeltaTime) % 360f;

            if (!this.detonated)
            {
                // Gathering: the sphere throbs at a small size
                float pulse = 1f + 0.25f * Mathf.Sin(base.fixedAge * 25f);
                SetIndicator(startRadius * pulse);
                if (base.fixedAge >= chargeTime) Detonate();
                return;
            }

            float since = base.fixedAge - this.detonateTime;
            float radius = Mathf.Lerp(startRadius, this.maxRadius, Mathf.Clamp01(since / expandTime));

            if (!this.finished)
            {
                SetIndicator(radius);

                this.burstTimer -= Time.fixedDeltaTime;
                if (this.burstTimer <= 0f)
                {
                    this.burstTimer += burstInterval;
                    float s = this.maxRadius / ChaosPower.blastRadius;
                    SpawnBursts(radius, Mathf.Min(6, Mathf.RoundToInt(burstsPerTick * Mathf.Max(1f, s))), 6f * s, 12f * s); // capped so huge blasts stay smooth
                }

                // Smaller hits spread over the tick phase
                float tickInterval = tickPhaseDuration / Mathf.Max(1, tickCount);
                while (this.ticksDone < tickCount && since >= this.ticksDone * tickInterval)
                {
                    this.ticksDone++;
                    if (this.doom) DoomPowers.SpawnTendrils(this.origin, radius, base.GetTeam(), doomTendrilsPerTick);
                    if (NetworkServer.active)
                    {
                        // Doom Blast: tentacles drag enemies toward the middle (negative force pulls inward)
                        Fire(radius, Mathf.Lerp(tickMinDamage, tickMaxDamage, this.meterFraction), tickProcCoefficient, this.doom ? -DoomPowers.blastPullForce : 0f);
                    }
                }

                if (since >= tickPhaseDuration) Finale();
            }

            if (base.isAuthority && since >= tickPhaseDuration + endDelay) this.outer.SetNextStateToMain();
        }

        private void SetIndicator(float radius)
        {
            if (!this.indicator) return;
            this.indicator.transform.position = this.origin;
            this.indicator.transform.localScale = Vector3.one * radius;
            this.indicator.transform.rotation = Quaternion.AngleAxis(this.spin, spinAxis);
        }

        // Runs on every player's game, so the bursts don't need to be sent over the network
        private void SpawnBursts(float radius, int count, float minScale, float maxScale)
        {
            GameObject burst = this.ultimate && DoomPowers.ultimateBurstEffect ? DoomPowers.ultimateBurstEffect
                : this.doom && DoomPowers.burstEffect ? DoomPowers.burstEffect : ChaosBlastEffects.burstEffect;
            if (!burst) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = this.origin;
                if (i > 0)
                {
                    Vector2 flat = Random.insideUnitCircle * radius * 0.85f;
                    pos += new Vector3(flat.x, Random.Range(-0.25f, 0.4f) * radius * 0.5f, flat.y);
                }
                EffectManager.SpawnEffect(burst, new EffectData
                {
                    origin = pos,
                    scale = Random.Range(minScale, maxScale)
                }, false);
            }
        }

        private void Detonate()
        {
            this.detonated = true;
            this.detonateTime = base.fixedAge;
            this.burstTimer = 0f;
            Util.PlaySound("Play_shadow_chaosblast_explosion", base.gameObject);
            if (base.isAuthority) base.AddRecoil(-1f, 1f, -0.5f, 0.5f);

            if (!NetworkServer.active) return;

            // The meter is used up as soon as it goes off; its fill decides the power of every hit
            PowerBoostLogic boostLogic = base.GetComponent<PowerBoostLogic>();
            ShadowPowerController shadow = base.GetComponent<ShadowPowerController>();
            if (shadow) shadow.blastLock = true; // the blast's hits and kills give no gauge
            if (base.characterBody.HasBuff(Buffs.limiterBuff))
            {
                this.meterFraction = 1f;
                this.endsUltimate = true; // a blast with the rings off spends the Ultimate Life Form
            }
            else if (boostLogic && boostLogic.maxBoostMeter > 0f)
            {
                this.meterFraction = Mathf.Clamp01(boostLogic.boostMeter / boostLogic.maxBoostMeter);
                boostLogic.RemoveBoost(boostLogic.boostMeter);
            }
        }

        private void Finale()
        {
            this.finished = true;
            if (this.indicator) Destroy(this.indicator);
            base.PlayAnimation("FullBody, Override", "ParryRelease", "Slash.playbackRate", endDelay);
            float scale = this.maxRadius / ChaosPower.blastRadius;
            SpawnBursts(this.maxRadius * 0.6f, Mathf.Min(16, Mathf.RoundToInt(8 * Mathf.Max(1f, scale))), 14f * scale, 22f * scale);
            Util.PlaySound("Play_shadow_chaosblast_explosion", base.gameObject);
            Util.PlaySound("Play_item_use_BFG_explode", base.gameObject);
            if (base.isAuthority) base.AddRecoil(-3f, 3f, -1.5f, 1.5f);

            if (!NetworkServer.active) return;
            Fire(this.maxRadius, Mathf.Lerp(ChaosPower.blastMinDamage, ChaosPower.blastMaxDamage, this.meterFraction), 1f, ChaosPower.blastForce);
            if (base.characterBody.HasBuff(Buffs.chaosChargeBuff)) base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
        }

        private void Fire(float radius, float damageCoefficient, float procCoefficient, float force)
        {
            BlastAttack blast = new BlastAttack
            {
                attacker = base.gameObject,
                inflictor = base.gameObject,
                teamIndex = base.GetTeam(),
                position = this.origin,
                radius = radius,
                falloffModel = BlastAttack.FalloffModel.None,
                baseDamage = damageCoefficient * this.damageStat,
                baseForce = force,
                procCoefficient = procCoefficient,
                crit = base.RollCrit(),
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Special),
                attackerFiltering = AttackerFiltering.NeverHitSelf,
            };
            if (this.doom) R2API.DamageAPI.AddModdedDamageType(blast, DoomPowers.doomDamageType); // every Doom Blast hit adds a Doom mark
            blast.Fire();
        }

        public override void OnExit()
        {
            if (this.indicator) Destroy(this.indicator);
            base.PlayAnimation("FullBody, Override", "BufferEmpty");
            ShadowAnimator.Stop(base.GetModelTransform());
            if (base.cameraTargetParams) base.cameraTargetParams.RemoveParamsOverride(this.cameraHandle, 0.8f);
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.chaosChargeBuff)) base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            if (NetworkServer.active)
            {
                ShadowPowerController shadow = base.GetComponent<ShadowPowerController>();
                if (shadow)
                {
                    shadow.blastLock = false;
                    if (this.endsUltimate) shadow.EndUltimateByBlast();
                }
            }
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Frozen;
        }
    }

    // Server: slows Chaos Control's targets in steps (10% -> 30% -> 60% -> 80%) instead of all at once.
    // Each step adds one stack of the slow debuff; all stacks end together.
    public class ChaosControlRamp : MonoBehaviour
    {
        public List<CharacterBody> enemies;
        public List<ProjectileController> projectiles;
        public bool golden;   // Super Shadow: golden Chaos Control
        public Vector3 center;
        public float rangeSqr;
        public TeamIndex team;
        private float age;
        private int stage;
        private float speed = 1f;      // current projectile speed fraction (1 = normal)
        private float scanTimer;

        private class Slowed
        {
            public ProjectileSimple simple;
            public ProjectileImpactExplosion impact;
            public Rigidbody body;
            public float originalSpeed;
            public float appliedSpeed = 1f; // fraction last applied to a rigidbody without ProjectileSimple
        }
        private readonly Dictionary<ProjectileController, Slowed> slowed = new Dictionary<ProjectileController, Slowed>();

        private void Start()
        {
            if (this.projectiles != null) foreach (ProjectileController p in this.projectiles) Track(p);
        }

        private void Track(ProjectileController projectile)
        {
            if (!projectile || this.slowed.ContainsKey(projectile)) return;
            Slowed s = new Slowed
            {
                simple = projectile.GetComponent<ProjectileSimple>(),
                impact = projectile.GetComponent<ProjectileImpactExplosion>(),
                body = projectile.GetComponent<Rigidbody>(),
            };
            if (s.simple) s.originalSpeed = s.simple.desiredForwardSpeed;
            this.slowed[projectile] = s;
            Apply(s);
        }

        private void Apply(Slowed s)
        {
            if (s.simple) s.simple.desiredForwardSpeed = s.originalSpeed * this.speed;
            else if (s.body && !s.body.isKinematic && s.appliedSpeed > 0f)
            {
                s.body.velocity *= this.speed / s.appliedSpeed;
                s.appliedSpeed = this.speed;
            }
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            this.age += dt;
            while (this.stage < ChaosPower.slowStageTimes.Length && this.age >= ChaosPower.slowStageTimes[this.stage])
            {
                float remaining = ChaosPower.chaosControlDuration - ChaosPower.slowStageTimes[this.stage];
                if (this.enemies != null)
                {
                    foreach (CharacterBody body in this.enemies)
                    {
                        if (body && body.healthComponent && body.healthComponent.alive)
                        {
                            body.AddTimedBuff(Buffs.chaosControlSlowDebuff, remaining);
                            if (this.golden && this.stage == 0) body.AddTimedBuff(Buffs.goldenTimeDebuff, ChaosPower.chaosControlDuration); // Super: +15% damage taken
                        }
                    }
                }
                this.speed = Mathf.Max(0.05f, 1f - ChaosPower.slowStageAmounts[this.stage]);
                foreach (Slowed s in this.slowed.Values) Apply(s);
                this.stage++;
            }

            if (this.age >= ChaosPower.chaosControlDuration)
            {
                // Time flows again: projectiles go back to normal speed
                this.speed = 1f;
                foreach (Slowed s in this.slowed.Values) Apply(s);
                Destroy(this);
                return;
            }

            // Projectiles fired during Chaos Control are caught too
            this.scanTimer -= dt;
            if (this.scanTimer <= 0f)
            {
                this.scanTimer = 0.1f;
                foreach (ProjectileController projectile in InstanceTracker.GetInstancesList<ProjectileController>())
                {
                    if (!projectile || this.slowed.ContainsKey(projectile)) continue;
                    if (projectile.teamFilter && projectile.teamFilter.teamIndex == this.team) continue;
                    if ((projectile.transform.position - this.center).sqrMagnitude > this.rangeSqr) continue;
                    Track(projectile);
                }
            }

            // Slowed projectiles also live longer, so they still reach their target instead of fizzling out mid-air
            float lost = dt * (1f - this.speed);
            List<ProjectileController> gone = null;
            foreach (KeyValuePair<ProjectileController, Slowed> pair in this.slowed)
            {
                if (!pair.Key) { (gone ?? (gone = new List<ProjectileController>())).Add(pair.Key); continue; }
                if (lost <= 0f) continue;
                if (pair.Value.simple) pair.Value.simple.stopwatch -= lost;
                if (pair.Value.impact) pair.Value.impact.stopwatch -= lost;
            }
            if (gone != null) foreach (ProjectileController p in gone) this.slowed.Remove(p);
        }
    }
}
