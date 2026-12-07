using R2API.Networking;
using R2API.Networking.Interfaces;
using RoR2;
using RoR2.Skills;
using ShadowTheHedgehog.SkillStates;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ShadowTheHedgehog.Components
{
    public class ParryController : MonoBehaviour, IOnIncomingDamageServerReceiver
    {
        protected SkillLocator skillLocator;
        protected CharacterBody characterBody;

        public Parry sourceState;

        public static SkillDef followUpSkillDef;

        public SkillDef parrySkillDef;
        public SkillDef setSkillOverride;
        public int stockCountBeforeOverride;

        public float removeAttackTimer;
        
        public void Start()
        {
            skillLocator = characterBody.skillLocator;
            skillLocator.secondary.onSkillChanged += OnSkillChanged;
        }
        private void Awake()
        {
            characterBody = GetComponent<CharacterBody>();
        }
        public void EnableParry(Parry state)
        {
            characterBody.healthComponent.AddOnIncomingDamageServerReceiver(this);
            sourceState = state;
        }
        public void DisableParry()
        {
            characterBody.healthComponent.RemoveOnIncomingDamageServerReceiver(this);
        }
        public void OnIncomingDamageServer(DamageInfo damageInfo)
        {
            if (damageInfo.damage > 0 && (damageInfo.damageType.damageType & DamageType.DoT) == 0UL
                && (damageInfo.damageType.damageType & DamageType.VoidDeath) == 0UL
                && (damageInfo.damageType.damageType & DamageType.BypassArmor) == 0UL
                && (damageInfo.damageType.damageType & DamageType.BypassBlock) == 0UL
                && (damageInfo.damageType.damageType & DamageType.OutOfBounds) == 0UL
                && (damageInfo.damageType.damageType & DamageType.FallDamage) == 0UL
                && (damageInfo.damageType.damageTypeExtended & DamageTypeExtended.DamageField) == 0UL)
            {
                damageInfo.rejected = true;
                sourceState?.OnTakeDamage(damageInfo);
                new SonicParryHit(characterBody.netId, damageInfo).Send(NetworkDestination.Clients);
            }
        }

        public void FixedUpdate()
        {
            if (removeAttackTimer > 0)
            {
                removeAttackTimer -= Time.fixedDeltaTime;
                if (removeAttackTimer <= 0)
                {
                    RemoveFollowUpAttack();
                }
            }
        }
        
        public void ReadyFollowUpAttack(SkillDef parrySkillDef, SkillDef followUpSkillDef, float duration)
        {
            if (followUpSkillDef)
            {
                this.parrySkillDef = parrySkillDef;
                setSkillOverride = followUpSkillDef;
                stockCountBeforeOverride = skillLocator.secondary.stock;
                skillLocator.secondary.SetSkillOverride(this, setSkillOverride, GenericSkill.SkillOverridePriority.Contextual);
                removeAttackTimer = duration;
            }
        }

        public void RemoveFollowUpAttack()
        {
            if (setSkillOverride)
            {
                skillLocator.secondary.UnsetSkillOverride(this, setSkillOverride, GenericSkill.SkillOverridePriority.Contextual);
            }
            skillLocator.secondary.stock = stockCountBeforeOverride;
            setSkillOverride = null;
            stockCountBeforeOverride = 0;
            removeAttackTimer = 0;
        }

        private void OnSkillChanged(GenericSkill skill)
        {
            if (parrySkillDef != null && setSkillOverride != null && skill.skillDef != parrySkillDef && skill.skillDef != setSkillOverride) // On skill changed rarely ever happens because priority of follow up too high
            {
                RemoveFollowUpAttack();
            }
        }
    }
}
