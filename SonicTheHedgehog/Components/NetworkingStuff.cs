using RoR2;
using R2API.Networking;
using R2API.Networking.Interfaces;
using UnityEngine.Networking;
using UnityEngine;
using ShadowTheHedgehog.SkillStates;
using EntityStates;
using ShadowTheHedgehog.Modules;
using ShadowTheHedgehog.SkillStates.Cyloop;

namespace ShadowTheHedgehog.Components
{
    public class SonicParryHit : INetMessage
    {
        NetworkInstanceId netId;
        DamageInfo damageInfo;

        public SonicParryHit()
        {

        }

        public SonicParryHit(NetworkInstanceId netId, DamageInfo damageInfo)
        {
            this.netId = netId;
            this.damageInfo = damageInfo;
        }
        
        public void OnReceived()
        {
            if (NetworkServer.active) return;
            GameObject body = Util.FindNetworkObject(netId);
            if (body)
            {
                EntityStateMachine bodyState = EntityStateMachine.FindByCustomName(body, "Body");
                if (bodyState.state is Parry parry)
                {
                    parry.OnTakeDamage(damageInfo);
                }
            }

        }

        public void Serialize(NetworkWriter writer)
        {
            writer.Write(netId);
            writer.Write(damageInfo);
        }

        public void Deserialize(NetworkReader reader)
        {
            netId = reader.ReadNetworkId();
            damageInfo = reader.ReadDamageInfo();
        }
    }
    public class NetworkSuperCyloopVFX : INetMessage
    {
        CyloopManager.SuperCyloopVFX vfx;
        public NetworkSuperCyloopVFX()
        {

        }
        public NetworkSuperCyloopVFX(CyloopManager.SuperCyloopVFX vfx)
        {
            this.vfx = vfx;
        }
        public void OnReceived()
        {
            CyloopManager.superCyloopVFX = this.vfx;
        }
        public void Serialize(NetworkWriter writer)
        {
            writer.Write((byte)vfx);
        }
        public void Deserialize(NetworkReader reader)
        {
            vfx = (CyloopManager.SuperCyloopVFX)reader.ReadByte();
        }
    }

    /*public class ScepterBoostDamage : INetMessage
    {
        HurtBox hurtbox;
        DamageInfo damageInfo;

        public ScepterBoostDamage()
        {

        }

        public ScepterBoostDamage(HurtBox hurtbox, DamageInfo damageInfo)
        {
            this.hurtbox = hurtbox;
            this.damageInfo = damageInfo;
        }

        public void OnReceived()
        {
            if (!NetworkServer.active) return;
            Log.Message("Scepter Boost Damage Received Server");
            OldScepterBoost.DealDamage(this.hurtbox, this.damageInfo);
        }

        public void Serialize(NetworkWriter writer)
        {
            writer.Write(HurtBoxReference.FromHurtBox(hurtbox));
            writer.Write(damageInfo);
        }

        public void Deserialize(NetworkReader reader)
        {
            hurtbox = reader.ReadHurtBoxReference().ResolveHurtBox();
            damageInfo = reader.ReadDamageInfo();
        }
    }*/

}