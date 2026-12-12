using System;
using System.Text;
using HarmonyLib;
using Microsoft.Xna.Framework;
using ProjectTower.character;
using ProjectTower.hud;
using ProjectTower.particles;
using ProjectTower.player;
using ProjectTower.texturesheet;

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

                // The shared DrawItem overload is also used by HUD consumables, pickup messages
                // and upgrade previews. Ranks belong on the open inventory and equipment icons.
                if (p?.playerInv == null || !p.playerInv.active)
                    return;

                var rank = loot.upgrade;
                if (rank <= 0 && (SaS1Marksman.ShowZero == null || !SaS1Marksman.ShowZero.Value))
                    return;

                const float tolerance = 0.001f;
                var drawScale = Math.Abs(scale - -1f) < tolerance ? 0.45f : scale;
                var size = SaS1Marksman.RankSize.Value * drawScale;
                if (size <= 0f)
                    return;

                var shadowPosition = new Vector2(loc.X + 34f * drawScale, loc.Y + 22f * drawScale);
                var position = new Vector2(loc.X + 38f * drawScale, loc.Y + 22f * drawScale);
                var color = GetColor(alpha);

                // Same drop shadow the game draws behind an item stack counter.
                Textures.tex[ParticleManager.spritesTexIdx].Draw(
                    shadowPosition,
                    0,
                    drawScale * new Vector2(1.2f, 0.8f),
                    0f,
                    0f,
                    0f,
                    0f,
                    0.65f * alpha);

                bool roman = SaS1Marksman.RankStyle != null &&
                             SaS1Marksman.RankStyle.Value == "Roman" &&
                             rank > 0 && rank <= 10;
                if (roman)
                {
                    Buffer.Length = 0;
                    Buffer.Append(Roman[rank]);
                    Text.DrawText(Buffer, position, color, size, 2, p, 1);
                }
                else
                {
                    // Same glyph path and size as the game's stack counter.
                    Text.DrawScore(rank, position, color, size, 2);
                }
            }
            catch
            {
                // A rank marker must never break the inventory draw.
            }
        }

        private static Color GetColor(float alpha)
        {
            if (SaS1Marksman.RankColorEntry == null ||
                !SaS1Marksman.TryParseColor(SaS1Marksman.RankColorEntry.Value, out Color color))
                color = new Color(1f, 0.85f, 0.3f, 1f);

            return new Color(color.R / 255f, color.G / 255f, color.B / 255f,
                color.A / 255f * alpha);
        }
    }
}
