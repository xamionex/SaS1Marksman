using System;
using System.Text;
using HarmonyLib;
using Microsoft.Xna.Framework;
using ProjectTower.character;
using ProjectTower.hud;
using ProjectTower.player;

namespace SaS1Marksman
{
    [HarmonyPatch]
    internal static class MarksmanPatch
    {
        private static readonly StringBuilder Buffer = new StringBuilder();
        private static readonly string[] Roman = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };

        [HarmonyPatch(typeof(InterfaceRender), "DrawItem", new Type[]
        {
            typeof(Vector2), typeof(InvLoot), typeof(float), typeof(float), typeof(Player),
            typeof(Character), typeof(bool), typeof(int)
        })]
        [HarmonyPostfix]
        private static void DrawItem_Postfix(Vector2 loc, InvLoot loot, float alpha, float scale,
            Player p)
        {
            try
            {
                if (SaS1Marksman.Enabled == null || !SaS1Marksman.Enabled.Value || loot == null ||
                    alpha <= 0f || scale <= 0f)
                    return;

                if (SaS1Marksman.HideInMenus != null && SaS1Marksman.HideInMenus.Value &&
                    IsOverlayMenuOpen(p))
                    return;

                var rank = loot.upgrade;
                if (rank <= 0 && (SaS1Marksman.ShowZero == null || !SaS1Marksman.ShowZero.Value))
                    return;

                const float tolerance = 0.001f;
                var drawScale = Math.Abs(scale - -1f) < tolerance ? 0.45f : scale;
                var size = SaS1Marksman.RankSize.Value * drawScale;
                if (size <= 0f)
                    return;

                Buffer.Length = 0;
                if (SaS1Marksman.RankStyle != null && SaS1Marksman.RankStyle.Value == "Roman" &&
                    rank > 0 && rank <= 10)
                    Buffer.Append(Roman[rank]);
                else
                    Buffer.Append(rank);

                var position = new Vector2(loc.X + 40f * drawScale, loc.Y + 42f * drawScale);
                Text.DrawText(Buffer, position, GetColor(alpha), size, 2, p, 1);
            }
            catch
            {
                // A rank marker must never break the inventory draw.
            }
        }

        private static bool IsOverlayMenuOpen(Player p)
        {
            var mgr = p?.menuMgr;
            if (mgr?.menuLevel == null)
                return false;

            var index = mgr.curLev;
            if (index < 0 || index >= mgr.menuLevel.Length)
                return false;

            var level = mgr.menuLevel[index];
            return level != null && level.GetType().Assembly != typeof(Player).Assembly;
        }

        private static Color GetColor(float alpha)
        {
            return SaS1Marksman.RankColorEntry.Value switch
            {
                RankColor.White => new Color(1f, 1f, 1f, alpha),
                RankColor.Gold => new Color(1f, 0.85f, 0.3f, alpha),
                RankColor.Yellow => new Color(1f, 1f, 0.3f, alpha),
                RankColor.Red => new Color(1f, 0.35f, 0.35f, alpha),
                RankColor.Cyan => new Color(0.4f, 1f, 1f, alpha),
                RankColor.Green => new Color(0.4f, 1f, 0.4f, alpha),
                RankColor.Magenta => new Color(1f, 0.4f, 1f, alpha),
                _ => new Color(1f, 1f, 1f, alpha)
            };
        }
    }
}
