using System;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using HarmonyLib;

namespace SaS1Marksman
{
    [BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
    [BepInDependency("amione.SaS1ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
    public class SaS1Marksman : BasePlugin
    {
        internal static SaS1Marksman Instance;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ShowZero;
        internal static ConfigEntry<RankColor> RankColorEntry;
        internal static ConfigEntry<float> RankSize;
        internal static ConfigEntry<string> RankStyle;
        internal static ConfigEntry<bool> HideInMenus;

        public override void Load()
        {
            Instance = this;

            Enabled = Config.Bind("Inventory Ranks", "Enabled", true,
                "Draw the item upgrade rank on inventory icons.");
            ShowZero = Config.Bind("Inventory Ranks", "ShowZero", false,
                "Draw a rank number for items that are not upgraded.");
            RankColorEntry = Config.Bind("Inventory Ranks", "Color", RankColor.Gold,
                "Color of the rank number.");
            RankSize = Config.Bind("Inventory Ranks", "Size", 0.40f,
                new ConfigDescription("Text size of the rank number relative to the icon scale.",
                    new AcceptableValueRange<float>(0.1f, 1.5f)));
            RankStyle = Config.Bind("Inventory Ranks", "Style", "Number",
                new ConfigDescription("Rank label style.",
                    new AcceptableValueList<string>("Number", "Roman")));
            HideInMenus = Config.Bind("Inventory Ranks", "HideInMenus", true,
                "Hide rank labels while a mod menu (Mod Options or Dev Tools) is open.");

            var modOptionsType = Type.GetType("SaS1ModOptions.SaS1ModOptions, amione.SaS1ModOptions");
            if (modOptionsType != null)
            {
                TryRegisterModOptions();
                Log.LogInfo("Registered configs with SaS1ModOptions.");
            }
            else
            {
                Log.LogInfo("SaS1ModOptions not present, config file only.");
            }

            HarmonyInstance.PatchAll();
            Log.LogInfo(PluginInfo.PluginName + " v" + PluginInfo.PluginVersion + " loaded.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryRegisterModOptions()
        {
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(Enabled, "Marksman", "Inventory Ranks", "Enabled", 1);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(ShowZero, "Marksman", "Inventory Ranks", "Show Zero", 2);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(RankColorEntry, "Marksman", "Inventory Ranks", "Rank Color", 3);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(RankSize, "Marksman", "Inventory Ranks", "Rank Size", 4);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(RankStyle, "Marksman", "Inventory Ranks", "Rank Style", 5,
                false, new[] { "Number", "Roman" });
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(HideInMenus, "Marksman", "Inventory Ranks", "Hide In Menus", 6);
        }

        public override bool Unload()
        {
            HarmonyInstance.UnpatchSelf();
            return true;
        }
    }
}
