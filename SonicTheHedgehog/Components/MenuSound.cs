using RoR2;
using UnityEngine;

namespace ShadowTheHedgehog.Components
{
    // Character select entrance: Shadow isn't there for a split second, then appears with a
    // green Chaos Control flash and the Chaos Snap sound (like Huntress blinking in).
    public class MenuSound : MonoBehaviour
    {
        public static float hiddenTime = 0.18f;   // how long he's gone before he appears
        public static float effectScale = 1.6f;

        private uint playID;
        private Vector3 scale;
        private bool hidden;

        private void OnEnable()
        {
            this.scale = base.transform.localScale;
            if (this.scale == Vector3.zero) this.scale = Vector3.one;
            base.transform.localScale = Vector3.zero;
            this.hidden = true;
            this.Invoke("Appear", hiddenTime);
        }

        private void Appear()
        {
            if (!this.hidden) return;
            this.hidden = false;
            base.transform.localScale = this.scale;
            this.playID = Util.PlaySound("Play_shadow_chaossnap", base.gameObject);

            GameObject effect = Modules.ChaosBlastEffects.menuEntranceEffect;
            if (!effect) return;
            Vector3 center = base.transform.position + Vector3.up;
            SkinnedMeshRenderer body = base.GetComponentInChildren<SkinnedMeshRenderer>();
            if (body) center = body.bounds.center;
            try
            {
                EffectManager.SpawnEffect(effect, new EffectData { origin = center, rotation = Quaternion.identity, scale = effectScale }, false);
            }
            catch (System.Exception e)
            {
                Log.Warning("Shadow menu entrance effect: " + e.Message);
            }
        }

        private void OnDisable()
        {
            this.CancelInvoke();
            if (this.hidden) { base.transform.localScale = this.scale; this.hidden = false; }
        }

        private void OnDestroy()
        {
            if (this.playID != 0) AkSoundEngine.StopPlayingID(this.playID);
        }
    }
}
