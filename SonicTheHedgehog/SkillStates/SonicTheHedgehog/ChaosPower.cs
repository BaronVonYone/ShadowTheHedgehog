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
    //   Hold (released 2s to 4s)   -> Chaos Control: enemies are slowed by 80% and enemy projectiles can't hurt you
    //   Hold (4s)                  -> Chaos Blast:   huge explosion, uses up the whole boost meter
    // While holding you take 50% less damage.
    public class ChaosPower : BaseSkillState
    {
        // ---- Values you can tune ----
        public static float chaosControlHoldTime = 2f;
        public static float chaosBlastHoldTime = 4f;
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
        // The same total the old Chaos Blast dealt (8 bursts of 100-300% + a final 500-3000%), now in one hit
        public static float blastMinDamage = 13f;  // 1300% damage with an empty boost meter (one big hit)
        public static float blastMaxDamage = 54f;  // 5400% damage with a full boost meter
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
    // Chaos Blast: one big boom. A sphere of energy grows steadily from Shadow out to the full size of the
    // explosion; when it's full it goes off and everything inside takes one big hit. No string of explosions.
    public class ChaosBlastDetonate : BaseState
    {
        // ---- Values you can tune ----
        public static float chargeTime = 3.5f;       // the sphere grows steadily from Shadow to full size in this time, then it goes off
        public static float holdTime = 0.3f;         // the full sphere flares this long before fading
        public static float endDelay = 0.35f;
        public static float startRadius = 4f;
        public static float cameraDistance = 26f;    // camera pulls back this far while it goes off
        public static int doomBlastMarks = 8;        // Doom Blast: Doom marks each enemy gets (10 bursts them)

        private Vector3 origin;
        private bool detonated;
        private bool finished;
        private float detonateTime;
        private float detonateAge;
        private float damageCoefficient; // server only
        private bool crit;
        private float spin;
        private GameObject indicator;
        private CameraTargetParams.CameraParamsOverrideHandle cameraHandle;
        private float maxRadius;  // grows with level, bigger in Ultimate Life Form
        private bool endsUltimate; // server: blasted with the rings off
        private bool ultimate; // Ultimate Life Form: amber-gold instead of Doom's dark crimson
        private bool doom;   // Doom Mode or Ultimate Life Form: Doom Blast (adds Doom marks, heals)
        private readonly HashSet<HealthComponent> hit = new HashSet<HealthComponent>();
        private static readonly Vector3 spinAxis = new Vector3(0.25f, 1f, 0.15f).normalized;

        public override void OnEnter()
        {
            base.OnEnter();
            Components.ShadowVoice.Say(base.characterBody, Components.ShadowVoice.blast);
            this.origin = base.characterBody.corePosition;
            this.doom = ShadowPowerController.HasDoomPowers(base.characterBody) && DoomPowers.areaIndicator;
            this.ultimate = base.characterBody.HasBuff(Buffs.limiterBuff);
            this.maxRadius = ChaosPower.BlastRadiusFor(base.characterBody);
            float sizeScale = this.maxRadius / ChaosPower.blastRadius;
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.chaosChargeBuff); // keeps the +armor until it's over
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.blastChargeBuff); // 60% less damage taken while it charges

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
            if (!this.detonated)
            {
                if (base.fixedAge >= chargeTime) Detonate();
                return;
            }

            // Full: one boom, everything inside the sphere gets hit once
            float since = base.fixedAge - this.detonateTime;
            if (!this.finished)
            {
                if (NetworkServer.active) HitInside(this.maxRadius);
                Finish();
            }
            if (since >= holdTime && this.indicator) Destroy(this.indicator);
            if (base.isAuthority && since >= holdTime + endDelay) this.outer.SetNextStateToMain();
        }

        // The sphere is moved every frame (not 50 times a second), so it grows smoothly at a steady speed
        public override void Update()
        {
            base.Update();
            this.spin = (this.spin + 25f * Time.deltaTime) % 360f;
            if (!this.detonated)
            {
                // Charging: the sphere grows steadily from Shadow out to the full size of the explosion
                SetIndicator(Mathf.Lerp(startRadius * 0.5f, this.maxRadius, Mathf.Clamp01(base.age / chargeTime)));
            }
            else
            {
                float since = base.age - this.detonateAge;
                SetIndicator(this.maxRadius * (1f + 0.06f * Mathf.Clamp01(since / holdTime))); // a little flare as it goes off
            }
        }

        private void SetIndicator(float radius)
        {
            if (!this.indicator) return;
            this.indicator.transform.position = this.origin;
            this.indicator.transform.localScale = Vector3.one * radius;
            this.indicator.transform.rotation = Quaternion.AngleAxis(this.spin, spinAxis);
        }

        private void Detonate()
        {
            this.detonated = true;
            this.detonateTime = base.fixedAge;
            this.detonateAge = base.age;

            // One big boom, seen and heard by everyone (this runs on every player's game)
            Util.PlaySound("Play_shadow_chaosblast_explosion", base.gameObject);
            Util.PlaySound("Play_item_use_BFG_explode", base.gameObject);
            Color flash = this.ultimate ? new Color(1f, 0.55f, 0.1f, 0.4f)
                : this.doom ? new Color(0.45f, 0f, 0.04f, 0.4f)
                : new Color(1f, 0.1f, 0.05f, 0.35f);
            Components.ScreenFlash.Play(flash, 0.8f);
            GameObject burst = this.ultimate && DoomPowers.ultimateBurstEffect ? DoomPowers.ultimateBurstEffect
                : this.doom && DoomPowers.burstEffect ? DoomPowers.burstEffect : ChaosBlastEffects.burstEffect;
            if (burst)
            {
                EffectManager.SpawnEffect(burst, new EffectData { origin = this.origin, scale = 18f * Mathf.Sqrt(this.maxRadius / ChaosPower.blastRadius) }, false);
            }
            base.PlayAnimation("FullBody, Override", "ParryRelease", "Slash.playbackRate", holdTime + endDelay);
            if (base.isAuthority) base.AddRecoil(-3f, 3f, -1.5f, 1.5f);

            if (!NetworkServer.active) return;

            // The meter is used up as soon as it goes off; its fill decides how hard it hits
            float meterFraction = 0f;
            PowerBoostLogic boostLogic = base.GetComponent<PowerBoostLogic>();
            ShadowPowerController shadow = base.GetComponent<ShadowPowerController>();
            if (shadow) shadow.blastLock = true; // the blast's hits and kills give no gauge
            if (base.characterBody.HasBuff(Buffs.limiterBuff))
            {
                meterFraction = 1f;
                this.endsUltimate = true; // a blast with the rings off spends the Ultimate Life Form
            }
            else if (boostLogic && boostLogic.maxBoostMeter > 0f)
            {
                meterFraction = Mathf.Clamp01(boostLogic.boostMeter / boostLogic.maxBoostMeter);
                boostLogic.RemoveBoost(boostLogic.boostMeter);
            }
            this.damageCoefficient = Mathf.Lerp(ChaosPower.blastMinDamage, ChaosPower.blastMaxDamage, meterFraction);
            this.crit = base.RollCrit();
        }

        // Server: hit every enemy inside the sphere that hasn't been hit yet
        private void HitInside(float radius)
        {
            TeamMask enemies = TeamMask.GetEnemyTeams(base.GetTeam());
            foreach (Collider collider in Physics.OverlapSphere(this.origin, radius, LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Collide))
            {
                HurtBox hurtBox = collider.GetComponent<HurtBox>();
                if (!hurtBox || !hurtBox.healthComponent || !hurtBox.healthComponent.alive) continue;
                HealthComponent health = hurtBox.healthComponent;
                if (health.gameObject == base.gameObject || this.hit.Contains(health)) continue;
                CharacterBody victim = health.body;
                if (!victim || !victim.teamComponent || !enemies.HasTeam(victim.teamComponent.teamIndex)) continue;
                this.hit.Add(health);

                Vector3 push = victim.corePosition - this.origin;
                push.y = Mathf.Max(push.y, 0f);
                DamageInfo info = new DamageInfo
                {
                    attacker = base.gameObject,
                    inflictor = base.gameObject,
                    damage = this.damageCoefficient * this.damageStat,
                    crit = this.crit,
                    position = hurtBox.transform.position,
                    force = push.normalized * ChaosPower.blastForce,
                    procCoefficient = 1f,
                    damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Special),
                    damageColorIndex = DamageColorIndex.Default,
                };
                if (this.doom) R2API.DamageAPI.AddModdedDamageType(info, DoomPowers.doomDamageType); // a Doom mark and healing
                health.TakeDamage(info);
                GlobalEventManager.instance.OnHitEnemy(info, health.gameObject);
                GlobalEventManager.instance.OnHitAll(info, health.gameObject);
                if (this.doom && health.alive && doomBlastMarks > 1) DoomPowers.AddMarks(victim, base.characterBody, doomBlastMarks - 1);
            }
        }

        private void Finish()
        {
            this.finished = true;
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.chaosChargeBuff)) base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.blastChargeBuff)) base.characterBody.RemoveBuff(Buffs.blastChargeBuff);
        }

        public override void OnExit()
        {
            if (this.indicator) Destroy(this.indicator);
            base.PlayAnimation("FullBody, Override", "BufferEmpty");
            ShadowAnimator.Stop(base.GetModelTransform());
            if (base.cameraTargetParams) base.cameraTargetParams.RemoveParamsOverride(this.cameraHandle, 0.8f);
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.chaosChargeBuff)) base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.blastChargeBuff)) base.characterBody.RemoveBuff(Buffs.blastChargeBuff);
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
