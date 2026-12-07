using EntityStates;
using HedgehogUtils.Voicelines;
using HG;
using RoR2;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates
{
    public class Parry : BaseSkillState
    {
        public static float minDuration = Modules.StaticValues.parryMinimumDuration;
        public static float baseMaxDuration = Modules.StaticValues.parryMaximumDuration;

        public static float baseEnterAnimationPercent = 1f;
        public static float superEnterAnimationPercent = 0.8f;
        protected float enterAnimationPercent;

        protected float maxDuration;

        private bool canParry { get { return _canParry; }
            set 
            {
                _canParry = value;
                if (!parryController) parryController = gameObject.EnsureComponent<ParryController>();
                if (value)
                { 
                    parryController.EnableParry(this);
                }
                else 
                { 
                    parryController.DisableParry();
                }
            }
        }
        private bool _canParry;
        private bool parrySuccess;

        private string muzzleString="SwingCenter";
        private Vector3 targetVelocity;

        private ParryController parryController;
        private CapsuleCollider collider;
        private float originalHeight;
        private float originalRadius;

        public override void OnEnter()
        {
            base.OnEnter();
            this.maxDuration = baseMaxDuration;
            base.characterMotor.disableAirControlUntilCollision = false;
            base.modelLocator.normalizeToFloor = true;
            this.enterAnimationPercent = baseEnterAnimationPercent;
            base.PlayAnimation("FullBody, Override", "ParryEnter", "Slash.playbackRate", minDuration * enterAnimationPercent);
            Util.PlaySound("Play_sonicthehedgehog_swing", base.gameObject);
            this.collider = (CapsuleCollider)base.characterBody.mainHurtBox.collider;
            this.originalHeight = collider.height;
            this.originalRadius = collider.radius;
            this.collider.radius = this.originalRadius * 4f;
            this.collider.height = this.originalHeight * 2.5f;
            canParry = true;
        }

        public override void OnExit()
        {
            canParry = false;
            base.PlayAnimation("FullBody, Override", "BufferEmpty");
            base.modelLocator.normalizeToFloor = false;
            this.collider.radius = this.originalRadius;
            this.collider.height = this.originalHeight;
            base.OnExit();
        }


        public void OnTakeDamage(DamageInfo damage)
        {
            if (!parrySuccess && canParry)
            {
                parrySuccess = true;
                if (base.isAuthority)
                {
                    SetNextState(true);
                }
            }    
        }

        protected virtual void SetNextState(bool success)
        {
            this.outer.SetNextState(new ParryExit
            {
                parrySuccess = success
            });
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            targetVelocity = Vector3.zero;
            base.characterMotor.velocity = Vector3.Lerp(base.characterMotor.velocity, targetVelocity, base.fixedAge/baseMaxDuration);

            if (canParry && base.isAuthority && ((base.fixedAge >= minDuration && !base.inputBank.skill2.down) || (base.fixedAge >= maxDuration)))
            {
                SetNextState(false);
            }
            /*if (base.isAuthority && base.inputBank.skill3.justPressed && base.skillLocator.utility.IsReady()) // Cancel into boost
            {
                base.skillLocator.utility.OnExecute();
                return;
            }
            */
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Pain;
        }
    }
}