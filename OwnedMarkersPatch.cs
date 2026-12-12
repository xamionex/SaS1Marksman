using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using LootEdit;
using LootEdit.loot;
using Microsoft.Xna.Framework;
using ProjectTower.hud;
using ProjectTower.player;
using ProjectTower.player.dialog;
using ProjectTower.player.dialog.levels;

namespace SaS1Marksman
{
    [HarmonyPatch]
    internal static class OwnedMarkersPatch
    {
        private static readonly string[] Roman = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
        private static readonly StringBuilder Buffer = new StringBuilder();

        [HarmonyPostfix]
        [HarmonyPatch(typeof(InvPicker), "DrawList", new Type[]
        {
            typeof(Rectangle), typeof(Rectangle), typeof(float), typeof(List<int>), typeof(float),
            typeof(Player), typeof(float[]), typeof(int), typeof(LootDef[]), typeof(InvLoot[]),
            typeof(InvLoot), typeof(float)
        })]
        private static void DrawList_Postfix(Rectangle dRect, Rectangle backgroundBoxRect, float alpha,
            List<int> items, float scroll, Player p, float[] itemAlpha, int category,
            LootDef[] lootDefList, InvLoot[] invLootList, InvLoot compareLoot, float scale)
        {
            try
            {
                if (SaS1Marksman.OwnedShopsStyle == null || scale <= 0f || alpha <= 0f || p == null ||
                    p.playerInv?.inventory == null)
                    return;

                var mgr = p.dialog?.menuMgr;
                if (mgr == null || !mgr.active)
                    return;

                if (!TryGetStyle(mgr, out string style, out Color color))
                    return;
                if (string.IsNullOrEmpty(style) ||
                    string.Equals(style, "Off", StringComparison.OrdinalIgnoreCase))
                    return;

                var hasLootDefs = lootDefList != null;
                var itemCount = hasLootDefs ? lootDefList.Length : items?.Count ?? 0;
                if (itemCount <= 0)
                    return;

                var drawScale = 0.5f * scale;

                for (var i = 0; i < itemCount; i++)
                {
                    InvLoot invLoot;
                    if (hasLootDefs)
                    {
                        if (invLootList == null || i >= invLootList.Length)
                            continue;
                        invLoot = invLootList[i];
                    }
                    else
                    {
                        invLoot = GetInventoryLoot(p, items, i);
                    }

                    if (invLoot == null)
                        continue;

                    var owned = GetOwnedCount(p, invLoot.category, invLoot.catalogIdx);
                    if (owned <= 0)
                        continue;

                    var vector = new Vector2(
                        dRect.X + 32f * scale + (i % 4) * 56f * scale,
                        dRect.Y + 32f * scale + (i / 4) * 56f * scale - scroll * scale);
                    if ((hasLootDefs || compareLoot != null) && category != 14)
                        vector.Y += 40f * scale;

                    var fade = 1f;
                    if (vector.Y < dRect.Y + 32f * scale)
                        fade -= (dRect.Y + 32f * scale - vector.Y) * 0.1f * scale;
                    if (vector.Y > dRect.Y + 320f * scale)
                        fade -= (vector.Y - (dRect.Y + 320f * scale)) * 0.1f * scale;
                    if (fade <= 0f)
                        continue;

                    var loc = vector + new Vector2(12f, 12f) * scale;
                    var position = new Vector2(loc.X - 38f * drawScale, loc.Y + 22f * drawScale);
                    var drawAlpha = alpha * fade;
                    var drawColor = new Color(color.R / 255f, color.G / 255f, color.B / 255f,
                        color.A / 255f * drawAlpha);
                    var shadowColor = new Color(0f, 0f, 0f, color.A / 255f * drawAlpha * 0.85f);
                    var shadowOffset = new Vector2(1.5f, 1.5f) * drawScale;

                    DrawCount(owned, position + shadowOffset, shadowColor, drawScale, p, style);
                    DrawCount(owned, position, drawColor, drawScale, p, style);
                }
            }
            catch
            {
                // Owned markers must never break the menu draw.
            }
        }

        private static bool TryGetStyle(DialogMenuMgr mgr, out string style, out Color color)
        {
            style = null;
            color = default;

            if (mgr.menuLevel == null || mgr.curLev < 0 || mgr.curLev >= mgr.menuLevel.Length)
                return false;

            var menu = mgr.menuLevel[mgr.curLev];
            if (menu == null)
                return false;

            if (menu is Storefront shop)
            {
                // The sell list only contains items the player already owns.
                if (shop.storeMode != 0)
                    return false;

                style = SaS1Marksman.OwnedShopsStyle?.Value;
                color = GetConfiguredColor(SaS1Marksman.OwnedShopsColor, SaS1Marksman.DefaultOwnedShopsColor);
                return true;
            }

            if (menu is Upgrades upgrades)
            {
                if (upgrades.page != 0)
                    return false;

                if (upgrades.upgradeType == 0)
                {
                    style = SaS1Marksman.OwnedTransmutationStyle?.Value;
                    color = GetConfiguredColor(SaS1Marksman.OwnedTransmutationColor,
                        SaS1Marksman.DefaultOwnedTransmutationColor);
                }
                else
                {
                    style = SaS1Marksman.OwnedUpgradesStyle?.Value;
                    color = GetConfiguredColor(SaS1Marksman.OwnedUpgradesColor,
                        SaS1Marksman.DefaultOwnedUpgradesColor);
                }

                return true;
            }

            style = SaS1Marksman.OwnedOtherStyle?.Value;
            color = GetConfiguredColor(SaS1Marksman.OwnedOtherColor, SaS1Marksman.DefaultOwnedOtherColor);
            return true;
        }

        private static Color GetConfiguredColor(BepInEx.Configuration.ConfigEntry<string> entry, string fallback)
        {
            if (entry != null && SaS1Marksman.TryParseColor(entry.Value, out Color color))
                return color;

            SaS1Marksman.TryParseColor(fallback, out Color fallbackColor);
            return fallbackColor;
        }

        private static InvLoot GetInventoryLoot(Player p, List<int> items, int index)
        {
            if (items == null || index < 0 || index >= items.Count)
                return null;

            var invIdx = items[index];
            if (invIdx < 0 || invIdx >= p.playerInv.inventory.Length)
                return null;

            return p.playerInv.inventory[invIdx];
        }

        private static int GetOwnedCount(Player p, int category, int catalogIdx)
        {
            var inventory = p.playerInv.inventory;
            var total = 0;
            for (var i = 0; i < inventory.Length; i++)
            {
                var item = inventory[i];
                if (item != null && item.category == category && item.catalogIdx == catalogIdx &&
                    item.count > 0)
                    total += item.count;
            }

            return total;
        }

        private static void DrawCount(int count, Vector2 position, Color color, float size, Player p,
            string style)
        {
            if (string.Equals(style, "Roman", StringComparison.OrdinalIgnoreCase) &&
                count > 0 && count <= 10)
            {
                Buffer.Length = 0;
                Buffer.Append(Roman[count]);
                Text.DrawText(Buffer, position, color, size, 0, p, 1);
                return;
            }

            Text.DrawScore(count, position, color, size, 0);
        }
    }
}
