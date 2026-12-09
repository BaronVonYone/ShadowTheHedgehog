using RoR2;
using RoR2.UI;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowTheHedgehog.Modules
{
    // Character select: after Shadow's normal skills, list the Ultimate Life Form [X] and the
    // upgraded skills under it (Doom Spear, Chaos Control, Chaos Blast), like the Sasuke mod does.
    internal static class SkillList
    {
        private static readonly Color red = new Color(0.91f, 0.2f, 0.24f);
        private static readonly Color green = new Color(0.35f, 1f, 0.48f);

        private struct Row
        {
            public string icon, token;
            public Color color;
            public bool key;
        }

        private static readonly Row[] rows =
        {
            new Row { icon = "icoUltimateLifeForm", token = "LIST_ULTIMATE", color = red, key = true },
            new Row { icon = "icoDoomSpear", token = "LIST_DOOM_SPEAR", color = red },
            new Row { icon = "icoChaosControl", token = "LIST_CHAOS_CONTROL", color = green },
            new Row { icon = "icoChaosBlast", token = "LIST_CHAOS_BLAST", color = red },
            new Row { icon = "icoChaosEnergy", token = "LIST_SUPER", color = new Color(1f, 0.55f, 0.35f) },
        };

        private static Sprite[] sprites;

        public static void Hook()
        {
            On.RoR2.UI.CharacterSelectController.BuildSkillStripDisplayData += AddRows;
        }

        private static void AddRows(On.RoR2.UI.CharacterSelectController.orig_BuildSkillStripDisplayData orig, CharacterSelectController self,
            Loadout loadout, ref CharacterSelectController.BodyInfo bodyInfo, List<CharacterSelectController.StripDisplayData> dest)
        {
            orig(self, loadout, ref bodyInfo, dest);
            try
            {
                CharacterBody body = bodyInfo.bodyPrefabBodyComponent;
                string prefix = ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "_SONIC_THE_HEDGEHOG_BODY_";
                if (!body || body.baseNameToken != prefix + "NAME") return;

                if (sprites == null)
                {
                    sprites = new Sprite[rows.Length];
                    for (int i = 0; i < rows.Length; i++) sprites[i] = ShadowModel.Icon(rows[i].icon);
                }

                string keyName = Config.LimiterReleaseKey().Value.MainKey.ToString();
                for (int i = 0; i < rows.Length; i++)
                {
                    string title = Language.GetString(prefix + rows[i].token + "_NAME");
                    if (rows[i].key) title += $" <color=#FFFFFF>[{keyName}]</color>";
                    dest.Add(new CharacterSelectController.StripDisplayData
                    {
                        enabled = true,
                        primaryColor = rows[i].color,
                        icon = sprites[i],
                        titleString = title,
                        descriptionString = Language.GetString(prefix + rows[i].token + "_DESCRIPTION"),
                        keywordString = string.Empty,
                        actionName = string.Empty,
                    });
                }
            }
            catch (System.Exception e)
            {
                Log.Error("Shadow skill list: " + e);
            }
        }
    }
}
