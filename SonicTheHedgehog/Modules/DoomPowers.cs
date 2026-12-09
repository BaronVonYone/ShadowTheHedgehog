using R2API;
using RoR2;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.Modules
{
    // Doom Powers (limiters off), inspired by Shadow Generations:
    //   Doom Spear: every hit adds a Doom mark and heals Shadow a little. At 10 marks the enemy
    //               bursts for a share of its MAX health. If a marked enemy dies, the marks spread.
    //   Doom Blast: Chaos Blast turns black/crimson, tentacles drag enemies in, and every hit adds Doom marks.
    public static class DoomPowers
    {
        // ---- Values you can tune ----
        public static int marksToBurst = 10;
        public static float markDuration = 8f;
        public static float burstMaxHealthFraction = 0.20f;      // normal enemies: 20% of max health
        public static float burstBossMaxHealthFraction = 0.06f;  // bosses: 6% of max health
        public static float burstMinDamage = 3f;                 // never less than 300% of Shadow's damage
        public static float healFraction = 0.05f;                // heal 5% of Doom damage dealt...
        public static float maxHealPerHitFraction = 0.05f;       // ...but at most 5% of Shadow's max health per hit
        public static float spreadRadius = 15f;
        public static int spreadMarks = 5;                       // marks given to each enemy near a marked enemy that dies
        public static float blastPullForce = 2500f;              // Doom Blast tentacles pull enemies toward the middle

        public static Color doomColor = new Color(0.55f, 0.01f, 0.04f, 1f); // dark crimson
        public static Color[] doomRampColors =
        {
            new Color(0f, 0f, 0f, 0f),
            new Color(0.02f, 0f, 0f, 0.75f),     // mostly black smoke
            new Color(0.12f, 0f, 0.01f, 0.9f),
            new Color(0.4f, 0.01f, 0.03f, 1f),
            new Color(0.7f, 0.03f, 0.06f, 1f),   // brightest parts: deep crimson
        };

        public static DamageAPI.ModdedDamageType doomDamageType;
        public static DamageAPI.ModdedDamageType doomBurstDamageType;
        public static GameObject areaIndicator;  // dark Doom Blast sphere
        public static GameObject burstEffect;    // dark explosions (Doom Blast + mark bursts)
        // Ultimate Life Form Chaos Blast: glowing amber-gold with a red edge (brighter than Doom, warmer than Super's gold)
        public static GameObject ultimateAreaIndicator;
        public static GameObject ultimateBurstEffect;
        public static Color ultimateColor = new Color(1f, 0.55f, 0.1f, 1f);
        public static Color[] ultimateRampColors =
        {
            new Color(0f, 0f, 0f, 0f),
            new Color(0.45f, 0.02f, 0.02f, 0.6f),  // crimson edge
            new Color(1f, 0.25f, 0.05f, 0.85f),    // red-orange
            new Color(1f, 0.62f, 0.12f, 1f),       // amber gold
            new Color(1f, 0.88f, 0.55f, 1f),       // pale gold core
        };
        public static Material tendrilBlack;
        public static Material tendrilGlow;

        public static void Init()
        {
            doomDamageType = DamageAPI.ReserveDamageType();
            doomBurstDamageType = DamageAPI.ReserveDamageType();
            GlobalEventManager.onServerDamageDealt += OnDamageDealt;
            GlobalEventManager.onCharacterDeathGlobal += OnDeath;
        }

        // Called from ChaosBlastEffects.Create(), after the normal Chaos Blast effects exist
        public static void CreateEffects(GameObject baseArea, GameObject baseBurst, Material glowBase)
        {
            Texture2D ramp = ChaosBlastEffects.MakeRampTexture(doomRampColors);
            if (baseArea)
            {
                areaIndicator = PrefabAPI.InstantiateClone(baseArea, "ShadowDoomBlastArea", false);
                ChaosBlastEffects.Recolor(areaIndicator, doomColor, ramp);
                MakeDark(areaIndicator);
            }
            Texture2D ultimateRamp = ChaosBlastEffects.MakeRampTexture(ultimateRampColors);
            if (baseArea)
            {
                ultimateAreaIndicator = PrefabAPI.InstantiateClone(baseArea, "ShadowUltimateBlastArea", false);
                ChaosBlastEffects.Recolor(ultimateAreaIndicator, ultimateColor, ultimateRamp);
            }
            if (baseBurst)
            {
                ultimateBurstEffect = PrefabAPI.InstantiateClone(baseBurst, "ShadowUltimateBurst", false);
                ChaosBlastEffects.Recolor(ultimateBurstEffect, ultimateColor, ultimateRamp);
                EffectComponent ulfComponent = ultimateBurstEffect.GetComponent<EffectComponent>();
                if (ulfComponent)
                {
                    ulfComponent.applyScale = true;
                    ulfComponent.soundName = "";
                    Content.AddEffectDef(new EffectDef
                    {
                        prefab = ultimateBurstEffect,
                        prefabEffectComponent = ulfComponent,
                        prefabName = ultimateBurstEffect.name,
                        prefabVfxAttributes = ultimateBurstEffect.GetComponent<VFXAttributes>(),
                        spawnSoundEventName = ""
                    });
                }
                else ultimateBurstEffect = null;
            }
            if (baseBurst)
            {
                burstEffect = PrefabAPI.InstantiateClone(baseBurst, "ShadowDoomBurst", false);
                ChaosBlastEffects.Recolor(burstEffect, doomColor, ramp);
                MakeDark(burstEffect);
                EffectComponent component = burstEffect.GetComponent<EffectComponent>();
                if (component)
                {
                    component.applyScale = true;
                    component.soundName = "";
                    Content.AddEffectDef(new EffectDef
                    {
                        prefab = burstEffect,
                        prefabEffectComponent = component,
                        prefabName = burstEffect.name,
                        prefabVfxAttributes = burstEffect.GetComponent<VFXAttributes>(),
                        spawnSoundEventName = ""
                    });
                }
            }

            Shader sprites = Shader.Find("Sprites/Default");
            if (sprites)
            {
                tendrilBlack = new Material(sprites) { name = "matShadowDoomTendrilBlack" };
                tendrilBlack.color = new Color(0.02f, 0f, 0f, 0.92f);
            }
            tendrilGlow = glowBase;
        }

        // Switch the effect's materials from glowing (additive) to normal blending, so black shows up as black
        private static void MakeDark(GameObject effect)
        {
            foreach (Renderer renderer in effect.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in renderer.sharedMaterials)
                {
                    if (!m) continue;
                    if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                }
            }
            foreach (Light light in effect.GetComponentsInChildren<Light>(true))
            {
                light.intensity *= 0.5f;
            }
        }

        public static bool IsDoom(DamageInfo info) => info != null && DamageAPI.HasModdedDamageType(info, doomDamageType);

        // ---- Server ----

        private static void OnDamageDealt(DamageReport report)
        {
            if (!NetworkServer.active || report == null || report.damageInfo == null) return;
            CharacterBody attacker = report.attackerBody;
            if (!attacker) return;

            bool doomHit = IsDoom(report.damageInfo);
            bool burstHit = DamageAPI.HasModdedDamageType(report.damageInfo, doomBurstDamageType);
            if (!doomHit && !burstHit) return;

            Heal(attacker, report.damageDealt);

            CharacterBody victim = report.victimBody;
            if (!doomHit || !victim || !victim.healthComponent || !victim.healthComponent.alive) return;
            AddMarks(victim, attacker, 1);
        }

        private static void Heal(CharacterBody attacker, float damageDealt)
        {
            if (!attacker.healthComponent || damageDealt <= 0f) return;
            float amount = Mathf.Min(damageDealt * healFraction, attacker.healthComponent.fullHealth * maxHealPerHitFraction);
            if (amount > 0f) attacker.healthComponent.Heal(amount, default(ProcChainMask), true);
        }

        public static void AddMarks(CharacterBody victim, CharacterBody attacker, int count)
        {
            if (!victim || !Buffs.doomMarkBuff) return;
            DoomMarkOwner owner = victim.GetComponent<DoomMarkOwner>();
            if (!owner) owner = victim.gameObject.AddComponent<DoomMarkOwner>();
            owner.attacker = attacker ? attacker.gameObject : owner.attacker;

            for (int i = 0; i < count; i++) victim.AddTimedBuff(Buffs.doomMarkBuff, markDuration);
            if (victim.GetBuffCount(Buffs.doomMarkBuff) >= marksToBurst) Burst(victim, attacker);
        }

        private static void Burst(CharacterBody victim, CharacterBody attacker)
        {
            victim.ClearTimedBuffs(Buffs.doomMarkBuff);
            HealthComponent health = victim.healthComponent;
            if (!health || !health.alive) return;

            float fraction = victim.isChampion || victim.isBoss ? burstBossMaxHealthFraction : burstMaxHealthFraction;
            float damage = health.fullCombinedHealth * fraction;
            if (attacker) damage = Mathf.Max(damage, attacker.damage * burstMinDamage);

            DamageInfo info = new DamageInfo
            {
                attacker = attacker ? attacker.gameObject : null,
                inflictor = attacker ? attacker.gameObject : null,
                damage = damage,
                position = victim.corePosition,
                crit = false,
                procCoefficient = 0f,
                damageColorIndex = DamageColorIndex.SuperBleed,
                damageType = new DamageTypeCombo(DamageType.BypassArmor, DamageTypeExtended.Generic, DamageSource.Secondary),
                force = Vector3.zero,
                procChainMask = default(ProcChainMask)
            };
            DamageAPI.AddModdedDamageType(info, doomBurstDamageType);
            health.TakeDamage(info);

            if (burstEffect)
            {
                EffectManager.SpawnEffect(burstEffect, new EffectData
                {
                    origin = victim.corePosition,
                    scale = Mathf.Max(4f, victim.radius * 3f)
                }, true);
            }
        }

        // A marked enemy dies: its Doom spreads to enemies around it
        private static void OnDeath(DamageReport report)
        {
            if (!NetworkServer.active || report == null) return;
            CharacterBody victim = report.victimBody;
            if (!victim || !Buffs.doomMarkBuff) return;
            bool marked = victim.GetBuffCount(Buffs.doomMarkBuff) > 0
                || (report.damageInfo != null && DamageAPI.HasModdedDamageType(report.damageInfo, doomBurstDamageType));
            if (!marked) return;

            DoomMarkOwner owner = victim.GetComponent<DoomMarkOwner>();
            CharacterBody attacker = owner && owner.attacker ? owner.attacker.GetComponent<CharacterBody>() : report.attackerBody;
            if (!attacker) return;

            foreach (HurtBox hurtBox in FindEnemies(victim.corePosition, spreadRadius, attacker.teamComponent ? attacker.teamComponent.teamIndex : TeamIndex.Player))
            {
                CharacterBody body = hurtBox.healthComponent ? hurtBox.healthComponent.body : null;
                if (body && body != victim && body.healthComponent.alive) AddMarks(body, attacker, spreadMarks);
            }
        }

        public static List<HurtBox> FindEnemies(Vector3 position, float radius, TeamIndex team)
        {
            List<HurtBox> results = new List<HurtBox>();
            new SphereSearch
            {
                origin = position,
                radius = radius,
                mask = LayerIndex.entityPrecise.mask,
                queryTriggerInteraction = QueryTriggerInteraction.UseGlobal
            }.RefreshCandidates()
             .FilterCandidatesByHurtBoxTeam(TeamMask.GetEnemyTeams(team))
             .FilterCandidatesByDistinctHurtBoxEntities()
             .GetHurtBoxes(results);
            return results;
        }

        // ---- Tentacles (visual only, made on every player's game) ----

        public static void SpawnTendrils(Vector3 origin, float radius, TeamIndex team, int max)
        {
            List<HurtBox> enemies = FindEnemies(origin, radius, team);
            int count = 0;
            foreach (HurtBox hurtBox in enemies)
            {
                if (!hurtBox || count >= max) break;
                count++;
                GameObject tendril = new GameObject("ShadowDoomTendril");
                tendril.transform.position = origin;
                tendril.AddComponent<DoomTendril>().Setup(origin, hurtBox.transform);
            }
        }
    }

    // Remembers which Shadow marked this enemy (so spread marks and bursts count as his)
    public class DoomMarkOwner : MonoBehaviour
    {
        public GameObject attacker;
    }

    // A wavy black tentacle with a crimson glowing core: whips out to an enemy, wriggles, then pulls back
    public class DoomTendril : MonoBehaviour
    {
        public static int points = 16;
        public static float reachTime = 0.15f;
        public static float holdTime = 0.35f;
        public static float retractTime = 0.2f;
        public static float wave = 1.1f;       // how far the tentacle curls sideways
        public static float width = 0.45f;

        private Vector3 origin;
        private Transform target;
        private Vector3 lastTargetPos;
        private LineRenderer outer;
        private LineRenderer inner;
        private float age;
        private float seed;
        private Vector3 side;

        public void Setup(Vector3 origin, Transform target)
        {
            this.origin = origin;
            this.target = target;
            this.lastTargetPos = target ? target.position : origin;
            this.seed = Random.Range(0f, 100f);
            Vector3 dir = (this.lastTargetPos - origin).normalized;
            this.side = Vector3.Cross(dir, Random.onUnitSphere).normalized;
            if (this.side.sqrMagnitude < 0.01f) this.side = Vector3.up;

            this.outer = MakeLine("Outer", DoomPowers.tendrilBlack, width, new Color(0.02f, 0f, 0f, 0.95f));
            this.inner = MakeLine("Inner", DoomPowers.tendrilGlow, width * 0.3f, DoomPowers.doomColor);
            Update();
        }

        private LineRenderer MakeLine(string name, Material material, float lineWidth, Color color)
        {
            if (!material) return null;
            GameObject child = new GameObject(name);
            child.transform.SetParent(transform, false);
            LineRenderer line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = points;
            line.useWorldSpace = true;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, lineWidth), new Keyframe(0.7f, lineWidth * 0.6f), new Keyframe(1f, 0f));
            line.startColor = color;
            line.endColor = color;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void Update()
        {
            this.age += Time.deltaTime;
            float total = reachTime + holdTime + retractTime;
            if (this.age >= total)
            {
                Destroy(gameObject);
                return;
            }
            if (this.target) this.lastTargetPos = this.target.position;

            // How far along the way to the enemy the tip is
            float reach = this.age < reachTime ? this.age / reachTime
                : this.age < reachTime + holdTime ? 1f
                : 1f - (this.age - reachTime - holdTime) / retractTime;
            reach = Mathf.SmoothStep(0f, 1f, reach);

            Vector3 tip = Vector3.Lerp(this.origin, this.lastTargetPos, reach);
            float time = Time.time * 14f + this.seed;
            for (int i = 0; i < points; i++)
            {
                float t = i / (points - 1f);
                Vector3 p = Vector3.Lerp(this.origin, tip, t);
                // Curls more in the middle, none at the ends
                float bend = Mathf.Sin(t * Mathf.PI) * wave;
                Vector3 up = Vector3.Cross(this.side, (tip - this.origin).normalized);
                p += this.side * Mathf.Sin(t * 9f - time) * bend + up * Mathf.Cos(t * 7f - time * 0.8f) * bend * 0.5f;
                if (this.outer) this.outer.SetPosition(i, p);
                if (this.inner) this.inner.SetPosition(i, p);
            }
        }
    }
}
