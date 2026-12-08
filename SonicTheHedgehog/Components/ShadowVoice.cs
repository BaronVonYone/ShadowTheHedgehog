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
            public bool overlap;     // plays on top of whatever he is saying instead of cutting it off
            public int last = -1;
            public Line(string name, int clips, float chance = 100f, float cooldown = 0f, bool important = false, bool overlap = false)
            { this.name = name; this.clips = clips; this.chance = chance; this.cooldown = cooldown; this.important = important; this.overlap = overlap; }
        }

        // ---- Values you can tune ----
        public static readonly Line select = new Line("select", 1);
        public static readonly Line spawn = new Line("spawn", 2);
        public static readonly Line attack = new Line("attack", 4, important: true, overlap: true); // homing attack / Chaos Snap
        public static readonly Line spear = new Line("spear", 3, important: true, overlap: true);                 // Chaos Spear
        public static readonly Line control = new Line("control", 2, important: true);                // Chaos Control
        public static readonly Line blast = new Line("blast", 2, important: true);                    // Chaos Blast
        public static readonly Line doom = new Line("doom", 3, important: true);                     // Doom Mode
        public static readonly Line ultimate = new Line("ultimate", 2, important: true);              // Ultimate Life Form (Limiter Release)
        public static readonly Line hurt = new Line("hurt", 1, cooldown: 2.5f);
        public static readonly Line lowHealth = new Line("lowhealth", 2, cooldown: 45f, important: true);
        public static readonly Line death = new Line("death", 2, important: true);
        public static readonly Line bossKill = new Line("bosskill", 4, cooldown: 10f, important: true);
        public static readonly Line levelUp = new Line("levelup", 1, chance: 60f, cooldown: 60f);
        public static readonly Line item = new Line("item", 4, chance: 15f, cooldown: 20f);           // white / green items
        public static readonly Line itemRare = new Line("itemrare", 2, cooldown: 5f, important: true); // red / yellow / lunar / void items
        public static readonly Line tpStart = new Line("tpstart", 1, important: true);
        public static readonly Line tpEnd = new Line("tpend", 1, important: true);
        public static readonly Line victory = new Line("victory", 1, important: true);
        public static float hurtThreshold = 0.1f;       // lose 10% of max health in one hit
        public static float lowHealthFraction = 0.3f;
        public static float talkTime = 1.3f;            // a normal line waits this long after the previous one

        private CharacterBody body;
        private readonly Dictionary<Line, float> readyAt = new Dictionary<Line, float>();
        private float quietUntil;
        private uint playingId;   // the line he is saying right now; a new important line cuts it off
        private float lastHealth = -1f;
        private bool wasLow;
        private bool wasAlive = true;
        private float spawnDelay = 1f;
        private Inventory watchedInventory;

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
            TeleporterInteraction.onTeleporterBeginChargingGlobal += _ => SayAll(tpStart);
            TeleporterInteraction.onTeleporterChargedGlobal += _ => SayAll(tpEnd);
            Run.onClientGameOverGlobal += (run, report) =>
            {
                if (report != null && report.gameEnding && report.gameEnding.isWin) SayAll(victory);
            };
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
            SayAll(bossKill);
        }

        private static void SayAll(Line line)
        {
            foreach (CharacterBody b in CharacterBody.readOnlyInstancesList)
            {
                if (b && b.GetComponent<ShadowVoice>()) Say(b, line);
            }
        }

        // Item pickups: rare items always get a line, common ones only sometimes
        private void OnItemAdded(ItemIndex index)
        {
            ItemDef def = ItemCatalog.GetItemDef(index);
            if (!def || def.hidden) return;
            switch (def.tier)
            {
                case ItemTier.Tier1:
                case ItemTier.Tier2:
                    Say(item); break;
                case ItemTier.Tier3:
                case ItemTier.Boss:
                case ItemTier.Lunar:
                case ItemTier.VoidTier1:
                case ItemTier.VoidTier2:
                case ItemTier.VoidTier3:
                case ItemTier.VoidBoss:
                    Say(itemRare); break;
            }
        }

        private void OnDestroy()
        {
            if (this.watchedInventory) this.watchedInventory.onItemAddedClient -= OnItemAdded;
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
            if (line.overlap)
            {
                Util.PlaySound(EventName(line, Pick(line)), base.gameObject);
            }
            else
            {
                if (this.playingId != 0) AkSoundEngine.StopPlayingID(this.playingId);
                this.playingId = Util.PlaySound(EventName(line, Pick(line)), base.gameObject);
            }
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

            if (this.body.inventory && this.body.inventory != this.watchedInventory)
            {
                if (this.watchedInventory) this.watchedInventory.onItemAddedClient -= OnItemAdded;
                this.watchedInventory = this.body.inventory;
                this.watchedInventory.onItemAddedClient += OnItemAdded;
            }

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
