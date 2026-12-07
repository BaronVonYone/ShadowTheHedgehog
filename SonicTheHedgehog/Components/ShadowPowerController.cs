using EntityStates;
using RoR2;
using SonicTheHedgehog.Modules;
using SonicTheHedgehog.SkillStates;
using UnityEngine;
using UnityEngine.Networking;

namespace SonicTheHedgehog.Components
{
    // Extra ability on its own key (default X, set in the config / Risk of Options):
    // Limiter Release. Also keeps the boost meter full while limiters are off.
    public class ShadowPowerController : MonoBehaviour
    {
        private CharacterBody body;
        private PowerBoostLogic boostLogic;
        private EntityStateMachine bodyStateMachine;

        private void Awake()
        {
            this.body = GetComponent<CharacterBody>();
            this.boostLogic = GetComponent<PowerBoostLogic>();
        }

        private void Start()
        {
            this.bodyStateMachine = EntityStateMachine.FindByCustomName(gameObject, "Body");
        }

        private void Update()
        {
            if (!this.body || !this.body.hasEffectiveAuthority || !this.bodyStateMachine) return;
            if (!Config.LimiterReleaseKey().Value.IsDown()) return;

            // Don't trigger while typing in chat or in menus
            LocalUser localUser = LocalUserManager.GetFirstLocalUser();
            if (localUser != null && localUser.isUIFocused) return;

            if (this.body.HasBuff(Buffs.limiterBuff) || this.body.HasBuff(Buffs.limiterCooldownDebuff)) return;
            if (!this.body.healthComponent || !this.body.healthComponent.alive) return;

            this.bodyStateMachine.SetInterruptState(new LimiterRelease(), InterruptPriority.PrioritySkill);
        }

        private void FixedUpdate()
        {
            if (NetworkServer.active && this.boostLogic && this.body)
            {
                // Infinite boost while limiters are off
                this.boostLogic.alwaysMaxBoost = this.body.HasBuff(Buffs.limiterBuff);
            }
        }
    }
}
