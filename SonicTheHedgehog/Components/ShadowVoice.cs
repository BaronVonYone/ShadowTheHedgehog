using BepInEx;
using RoR2;
using RoR2.SurvivorMannequins;
using System.IO;
using UnityEngine;

namespace ShadowTheHedgehog.Components
{
    // Shadow's voice lines. The clips come from ShadowSoundbank.sound (ShadowVoiceMod by Dannyduartemgs),
    // found anywhere in the plugins folder. Without that file Shadow simply stays quiet.
    // Every line is played locally on each client from events everyone sees, so no networking is needed.
    public class ShadowVoice : MonoBehaviour
    {
        public const string bankFileName = "ShadowSoundbank.sound";
        public static bool available;

        // ---- Values you can tune ----
        public static float secondaryCooldown = 6.5f;   // Chaos Spear shout
        public static float secondaryChance = 50f;      // % chance per spear
        public static float specialCooldown = 15f;      // Doom Mode / Chaos Control / Chaos Blast
        public static float hurtCooldown = 2.5f;
        public static float hurtThreshold = 0.1f;       // lose 10% of max health in one hit
        public static float lowHealthCooldown = 45f;
        public static float lowHealthFraction = 0.3f;
        public static float levelUpCooldown = 60f;
        public static float lobbyAltChance = 10f;

        private CharacterBody body;
        private float secondaryTimer, specialTimer, hurtTimer, lowHealthTimer, levelUpTimer;
        private float lastHealth = -1f;
        private bool wasLow;
        private bool wasAlive = true;
        private float spawnDelay = 1f;

        private static bool Enabled => available && Modules.Config.VoiceLines().Value;

        public static void Init()
        {
            string path = FindBank();
            if (path == null)
            {
                Log.Message("[ShadowVoice] " + bankFileName + " not found, Shadow will have no voice lines.");
                return;
            }
            R2API.SoundAPI.SoundBanks.Add(File.ReadAllBytes(path));
            available = true;
            Log.Message("[ShadowVoice] Loaded voice lines from " + path);

            GlobalEventManager.onCharacterLevelUp += OnLevelUp;
            TeleporterInteraction.onTeleporterBeginChargingGlobal += _ => ForEachShadow(v => v.Say("Play_Shadow_tpstart"));
            TeleporterInteraction.onTeleporterChargedGlobal += _ => ForEachShadow(v => v.Say("Play_Shadow_tpend"));
            Run.onClientGameOverGlobal += (run, report) =>
            {
                if (report != null && report.gameEnding && report.gameEnding.isWin) ForEachShadow(v => v.Say("Play_Shadow_yay"));
            };
            ShrineChanceBehavior.onShrineChancePurchaseGlobal += (failed, interactor) =>
            {
                ShadowVoice v = interactor ? interactor.GetComponent<ShadowVoice>() : null;
                if (failed && v) v.Say("Play_Shadow_hurt"); // host only: the game tells only the host about shrine rolls
            };
            On.RoR2.SurvivorMannequins.SurvivorMannequinSlotController.RebuildMannequinInstance += OnMannequinRebuilt;
        }

        private static string FindBank()
        {
            try
            {
                string own = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(ShadowVoice).Assembly.Location), bankFileName);
                if (File.Exists(own)) return own;
                string[] found = Directory.GetFiles(Paths.PluginPath, bankFileName, SearchOption.AllDirectories);
                return found.Length > 0 ? found[0] : null;
            }
            catch { return null; }
        }

        // Character select: Shadow introduces himself (rarely the alternate line)
        private static void OnMannequinRebuilt(On.RoR2.SurvivorMannequins.SurvivorMannequinSlotController.orig_RebuildMannequinInstance orig, SurvivorMannequinSlotController self)
        {
            orig(self);
            if (!Enabled || !self.mannequinInstanceTransform || !self.networkUser || !self.networkUser.isLocalPlayer) return;
            SurvivorDef survivor = self.currentSurvivorDef;
            if (!survivor || !survivor.bodyPrefab || !survivor.bodyPrefab.GetComponent<ShadowPowerController>()) return;
            Util.PlaySound(Util.CheckRoll(lobbyAltChance) ? "Play_Shadow_select2" : "Play_Shadow_select", self.mannequinInstanceTransform.gameObject);
        }

        private static void OnLevelUp(CharacterBody levelled)
        {
            ShadowVoice v = levelled ? levelled.GetComponent<ShadowVoice>() : null;
            if (v && v.levelUpTimer <= 0f && v.Say("Play_Shadow_levelup")) v.levelUpTimer = levelUpCooldown;
        }

        private static void ForEachShadow(System.Action<ShadowVoice> action)
        {
            foreach (CharacterBody b in CharacterBody.readOnlyInstancesList)
            {
                ShadowVoice v = b ? b.GetComponent<ShadowVoice>() : null;
                if (v) action(v);
            }
        }

        // Called from the skill states (they run on every client)
        public static void Secondary(CharacterBody b)
        {
            ShadowVoice v = b ? b.GetComponent<ShadowVoice>() : null;
            if (!v || v.secondaryTimer > 0f) return;
            if (!Util.CheckRoll(secondaryChance)) return;
            if (v.Say("Play_Shadow_secondary")) v.secondaryTimer = secondaryCooldown;
        }

        public static void Special(CharacterBody b)
        {
            ShadowVoice v = b ? b.GetComponent<ShadowVoice>() : null;
            if (!v || v.specialTimer > 0f) return;
            if (v.Say("Play_Shadow_special")) v.specialTimer = specialCooldown;
        }

        public bool Say(string eventName)
        {
            if (!Enabled || !this.body || (!this.body.healthComponent.alive && eventName != "Play_Shadow_death")) return false;
            Util.PlaySound(eventName, base.gameObject);
            return true;
        }

        private void Awake()
        {
            this.body = GetComponent<CharacterBody>();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            this.secondaryTimer -= dt; this.specialTimer -= dt; this.hurtTimer -= dt; this.lowHealthTimer -= dt; this.levelUpTimer -= dt;
            if (!this.body || !this.body.healthComponent) return;
            HealthComponent hc = this.body.healthComponent;

            if (this.spawnDelay > 0f)
            {
                this.spawnDelay -= dt;
                if (this.spawnDelay <= 0f) Say("Play_Shadow_spawn");
            }

            if (this.wasAlive && !hc.alive) Say("Play_Shadow_death");
            this.wasAlive = hc.alive;
            if (!hc.alive) return;

            bool low = hc.combinedHealthFraction < lowHealthFraction;
            if (low && !this.wasLow && this.lowHealthTimer <= 0f)
            {
                if (Say("Play_Shadow_lowhealth")) { this.lowHealthTimer = lowHealthCooldown; this.hurtTimer = hurtCooldown; }
            }
            this.wasLow = low;

            float health = hc.combinedHealth;
            float max = Mathf.Max(1f, hc.fullCombinedHealth);
            if (this.lastHealth >= 0f && this.lastHealth - health >= max * hurtThreshold && this.hurtTimer <= 0f)
            {
                if (Say("Play_Shadow_hurt")) this.hurtTimer = hurtCooldown;
            }
            this.lastHealth = health;
        }
    }
}
