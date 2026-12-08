using RoR2;
using RoR2.SurvivorMannequins;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ShadowTheHedgehog.Components
{
    // Shadow's voice lines from Sonic X Shadow Generations (SEGA), packed in ShadowGensVoice.bnk next to the DLL.
    // Each moment has one or more clips (events "Play_ShadowVO_<line>_<n>"); one is picked at random, never the same twice in a row.
    // Every line is played locally on each client from things everyone sees, so no networking is needed.
    public class ShadowVoice : MonoBehaviour
    {
        public const string bankFileName = "ShadowGensVoice.bnk";
        public static bool available;

        public class Line
        {
            public string name;
            public int clips;
            public float chance;     // % chance to speak when it happens
            public float cooldown;   // seconds before this line can play again
            public bool important;   // interrupts the "already talking" check
            public int last = -1;
            public Line(string name, int clips, float chance = 100f, float cooldown = 0f, bool important = false)
            { this.name = name; this.clips = clips; this.chance = chance; this.cooldown = cooldown; this.important = important; }
        }

        // ---- Values you can tune ----
        public static readonly Line select = new Line("select", 1);
        public static readonly Line spawn = new Line("spawn", 2);
        public static readonly Line attack = new Line("attack", 4, chance: 25f, cooldown: 4f);       // homing attack / Chaos Snap
        public static readonly Line spear = new Line("spear", 3, chance: 50f, cooldown: 6f);          // Chaos Spear
        public static readonly Line control = new Line("control", 2, important: true);                // Chaos Control
        public static readonly Line doom = new Line("doom", 1, cooldown: 10f, important: true);       // Doom Mode
        public static readonly Line ultimate = new Line("ultimate", 1, important: true);              // Ultimate Life Form (Limiter Release)
        public static readonly Line hurt = new Line("hurt", 1, cooldown: 2.5f);
        public static readonly Line lowHealth = new Line("lowhealth", 1, cooldown: 45f, important: true);
        public static readonly Line death = new Line("death", 2, important: true);
        public static readonly Line bossKill = new Line("bosskill", 2, cooldown: 10f, important: true);
        public static readonly Line levelUp = new Line("levelup", 3, chance: 60f, cooldown: 60f);
        public static float hurtThreshold = 0.1f;       // lose 10% of max health in one hit
        public static float lowHealthFraction = 0.3f;
        public static float talkTime = 1.3f;            // a normal line waits this long after the previous one

        private CharacterBody body;
        private readonly Dictionary<Line, float> readyAt = new Dictionary<Line, float>();
        private float quietUntil;
        private float lastHealth = -1f;
        private bool wasLow;
        private bool wasAlive = true;
        private float spawnDelay = 1f;

        private static bool Enabled => available && Modules.Config.VoiceLines().Value;

        public static void Init()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(ShadowVoice).Assembly.Location), bankFileName);
            if (!File.Exists(path))
            {
                Log.Message("[ShadowVoice] " + bankFileName + " not found, Shadow will have no voice lines.");
                return;
            }
            R2API.SoundAPI.SoundBanks.Add(File.ReadAllBytes(path));
            available = true;

            GlobalEventManager.onCharacterLevelUp += b => Say(b, levelUp);
            CharacterBody.onBodyDestroyGlobal += OnBodyDestroyed;
            ShrineChanceBehavior.onShrineChancePurchaseGlobal += (failed, interactor) =>
            {
                if (failed && interactor) Say(interactor.GetComponent<CharacterBody>(), hurt); // host only: only the host is told about shrine rolls
            };
            On.RoR2.SurvivorMannequins.SurvivorMannequinSlotController.RebuildMannequinInstance += OnMannequinRebuilt;
        }

        // Character select
        private static void OnMannequinRebuilt(On.RoR2.SurvivorMannequins.SurvivorMannequinSlotController.orig_RebuildMannequinInstance orig, SurvivorMannequinSlotController self)
        {
            orig(self);
            if (!Enabled || !self.mannequinInstanceTransform || !self.networkUser || !self.networkUser.isLocalPlayer) return;
            SurvivorDef survivor = self.currentSurvivorDef;
            if (!survivor || !survivor.bodyPrefab || !survivor.bodyPrefab.GetComponent<ShadowPowerController>()) return;
            Util.PlaySound(EventName(select, Pick(select)), self.mannequinInstanceTransform.gameObject);
        }

        // A boss went down: every Shadow comments
        private static void OnBodyDestroyed(CharacterBody dead)
        {
            if (!dead || !dead.isChampion || !dead.healthComponent || dead.healthComponent.alive) return;
            if (dead.teamComponent && dead.teamComponent.teamIndex == TeamIndex.Player) return;
            foreach (CharacterBody b in CharacterBody.readOnlyInstancesList)
            {
                if (b && b.GetComponent<ShadowVoice>()) Say(b, bossKill);
            }
        }

        public static void Say(CharacterBody b, Line line)
        {
            ShadowVoice v = b ? b.GetComponent<ShadowVoice>() : null;
            if (v) v.Say(line);
        }

        public bool Say(Line line)
        {
            if (!Enabled || !this.body || !this.body.healthComponent) return false;
            if (!this.body.healthComponent.alive && line != death) return false;
            float now = Time.time;
            if (this.readyAt.TryGetValue(line, out float t) && now < t) return false;
            if (!line.important && now < this.quietUntil) return false;
            if (!Util.CheckRoll(line.chance)) return false;
            Util.PlaySound(EventName(line, Pick(line)), base.gameObject);
            this.readyAt[line] = now + line.cooldown;
            this.quietUntil = now + talkTime;
            return true;
        }

        private static int Pick(Line line)
        {
            int i = Random.Range(0, line.clips);
            if (line.clips > 1 && i == line.last) i = (i + 1 + Random.Range(0, line.clips - 1)) % line.clips;
            line.last = i;
            return i;
        }

        private static string EventName(Line line, int index) => "Play_ShadowVO_" + line.name + "_" + (index + 1);

        private void Awake()
        {
            this.body = GetComponent<CharacterBody>();
        }

        private void FixedUpdate()
        {
            if (!this.body || !this.body.healthComponent) return;
            HealthComponent hc = this.body.healthComponent;

            if (this.spawnDelay > 0f)
            {
                this.spawnDelay -= Time.fixedDeltaTime;
                if (this.spawnDelay <= 0f) Say(spawn);
            }

            if (this.wasAlive && !hc.alive) Say(death);
            this.wasAlive = hc.alive;
            if (!hc.alive) return;

            bool low = hc.combinedHealthFraction < lowHealthFraction;
            bool saidLow = low && !this.wasLow && Say(lowHealth);
            this.wasLow = low;

            float health = hc.combinedHealth;
            float max = Mathf.Max(1f, hc.fullCombinedHealth);
            if (!saidLow && this.lastHealth >= 0f && this.lastHealth - health >= max * hurtThreshold) Say(hurt);
            this.lastHealth = health;
        }
    }
}
