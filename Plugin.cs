using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Timers;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace SaS1Marksman
{
    [BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
    [BepInDependency("amione.SaS1ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
    public class SaS1Marksman : BasePlugin
    {
        internal static SaS1Marksman Instance;

        internal const string DefaultRankColor = "255,217,77,1";
        internal const string DefaultOwnedShopsColor = "102,255,102,1";
        internal const string DefaultOwnedTransmutationColor = "102,255,255,1";
        internal const string DefaultOwnedUpgradesColor = "255,217,77,1";
        internal const string DefaultOwnedOtherColor = "255,255,255,1";

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ShowZero;
        internal static ConfigEntry<string> RankColorEntry;
        internal static ConfigEntry<float> RankSize;
        internal static ConfigEntry<string> RankStyle;

        internal static ConfigEntry<string> OwnedShopsStyle;
        internal static ConfigEntry<string> OwnedShopsColor;
        internal static ConfigEntry<string> OwnedTransmutationStyle;
        internal static ConfigEntry<string> OwnedTransmutationColor;
        internal static ConfigEntry<string> OwnedUpgradesStyle;
        internal static ConfigEntry<string> OwnedUpgradesColor;
        internal static ConfigEntry<string> OwnedOtherStyle;
        internal static ConfigEntry<string> OwnedOtherColor;

        private FileSystemWatcher _configWatcher;
        private Timer _debounceTimer;

        public override void Load()
        {
            Instance = this;

            Enabled = Config.Bind("Inventory Ranks", "Enabled", true,
                "Draw the item upgrade rank on inventory icons.");
            ShowZero = Config.Bind("Inventory Ranks", "ShowZero", false,
                "Draw a rank number for items that are not upgraded.");
            RankColorEntry = Config.Bind("Inventory Ranks", "Color", DefaultRankColor,
                "Color of the rank number in R,G,B,A format. R, G and B are 0-255, A is 0-1. Default is gold.");
            RankSize = Config.Bind("Inventory Ranks", "Size", 1.0f,
                new ConfigDescription("Text size of the rank number relative to the game's item stack counter. 1 matches the counter.",
                    new AcceptableValueRange<float>(0.1f, 1.5f)));
            RankStyle = Config.Bind("Inventory Ranks", "Style", "Number",
                new ConfigDescription("Rank label style.",
                    new AcceptableValueList<string>("Number", "Roman")));

            OwnedShopsStyle = Config.Bind("Owned Markers", "Shops Style", "Number",
                new ConfigDescription("Owned count style in shops.",
                    new AcceptableValueList<string>("Off", "Number", "Roman")));
            OwnedShopsColor = Config.Bind("Owned Markers", "Shops Color", DefaultOwnedShopsColor,
                "Owned count color in shops. R, G and B are 0-255, A is 0-1.");

            OwnedTransmutationStyle = Config.Bind("Owned Markers", "Transmutation Style", "Number",
                new ConfigDescription("Owned count style in the transmutation menu.",
                    new AcceptableValueList<string>("Off", "Number", "Roman")));
            OwnedTransmutationColor = Config.Bind("Owned Markers", "Transmutation Color",
                DefaultOwnedTransmutationColor,
                "Owned count color in the transmutation menu. R, G and B are 0-255, A is 0-1.");

            OwnedUpgradesStyle = Config.Bind("Owned Markers", "Upgrades Style", "Off",
                new ConfigDescription("Owned count style in the upgrade menu.",
                    new AcceptableValueList<string>("Off", "Number", "Roman")));
            OwnedUpgradesColor = Config.Bind("Owned Markers", "Upgrades Color", DefaultOwnedUpgradesColor,
                "Owned count color in the upgrade menu. R, G and B are 0-255, A is 0-1.");

            OwnedOtherStyle = Config.Bind("Owned Markers", "Other Menus Style", "Off",
                new ConfigDescription("Owned count style in other item lists.",
                    new AcceptableValueList<string>("Off", "Number", "Roman")));
            OwnedOtherColor = Config.Bind("Owned Markers", "Other Menus Color", DefaultOwnedOtherColor,
                "Owned count color in other item lists. R, G and B are 0-255, A is 0-1.");

            NormalizeOwnedColor(OwnedShopsColor, DefaultOwnedShopsColor);
            NormalizeOwnedColor(OwnedTransmutationColor, DefaultOwnedTransmutationColor);
            NormalizeOwnedColor(OwnedUpgradesColor, DefaultOwnedUpgradesColor);
            NormalizeOwnedColor(OwnedOtherColor, DefaultOwnedOtherColor);

            MigrateLegacyColor();
            if (!TryParseColor(RankColorEntry.Value, out _))
            {
                RankColorEntry.Value = DefaultRankColor;
                Config.Save();
            }

            DropLegacyEntry("Inventory Ranks", "HideInMenus", true);
            Config.Save();

            // The old default was 0.40, which rendered much smaller than the game's stack count.
            // Migrate the untouched default to the stack-counter size.
            if (Math.Abs(RankSize.Value - 0.40f) < 0.001f)
            {
                RankSize.Value = 1f;
                Config.Save();
            }

            StartConfigWatcher();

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

        private void MigrateLegacyColor()
        {
            string value = RankColorEntry.Value;
            if (string.IsNullOrWhiteSpace(value) || TryParseColor(value, out _))
                return;

            if (!Enum.TryParse<RankColor>(value, true, out RankColor legacy))
                return;

            string migrated = legacy switch
            {
                RankColor.White => "255,255,255,1",
                RankColor.Gold => DefaultRankColor,
                RankColor.Yellow => "255,255,77,1",
                RankColor.Red => "255,89,89,1",
                RankColor.Cyan => "102,255,255,1",
                RankColor.Green => "102,255,102,1",
                RankColor.Magenta => "255,102,255,1",
                _ => DefaultRankColor
            };

            RankColorEntry.Value = migrated;
            Config.Save();
            Log.LogInfo("Migrated rank color from " + value + " to " + migrated + ".");
        }

        internal static bool TryParseColor(string text, out Color color)
        {
            color = default;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string[] parts = text.Split(',');
            if (parts.Length != 4)
                return false;

            if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float r) ||
                !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float g) ||
                !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float b) ||
                !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float a))
                return false;

            if (r is < 0f or > 255f || g is < 0f or > 255f ||
                b is < 0f or > 255f || a is < 0f or > 1f)
                return false;

            color = new Color(r / 255f, g / 255f, b / 255f, a);
            return true;
        }

        private void NormalizeOwnedColor(ConfigEntry<string> entry, string fallback)
        {
            if (entry == null || TryParseColor(entry.Value, out _))
                return;

            entry.Value = fallback;
            Config.Save();
        }

        private void DropLegacyEntry<T>(string section, string key, T fallback)
        {
            var definition = new ConfigDefinition(section, key);
            if (!Config.ContainsKey(definition))
                Config.Bind(definition, fallback);
            Config.Remove(definition);
        }

        private void StartConfigWatcher()
        {
            var configDirectory = Path.GetDirectoryName(Config.ConfigFilePath);
            var configFileName = Path.GetFileName(Config.ConfigFilePath);
            if (string.IsNullOrEmpty(configDirectory) || string.IsNullOrEmpty(configFileName))
                return;

            _configWatcher = new FileSystemWatcher(configDirectory, configFileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _configWatcher.Changed += OnConfigFileChanged;

            _debounceTimer = new Timer(1000.0) { AutoReset = false };
            _debounceTimer.Elapsed += OnConfigReload;
        }

        private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
        {
            if (_debounceTimer == null)
                return;

            _debounceTimer.Stop();
            _debounceTimer.Start();
        }

        private void OnConfigReload(object sender, ElapsedEventArgs e)
        {
            try
            {
                Config.Reload();
                Log.LogInfo("Configuration reloaded.");
            }
            catch (Exception ex)
            {
                Log.LogError("Configuration reload failed: " + ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryRegisterModOptions()
        {
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(Enabled, "Marksman", "Rank Markers", "Enabled", 1);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(ShowZero, "Marksman", "Rank Markers", "Show Zero", 2);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(RankColorEntry, "Marksman", "Rank Markers", "Rank Color", 3);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(RankSize, "Marksman", "Rank Markers", "Rank Size", 4);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(RankStyle, "Marksman", "Rank Markers", "Rank Style", 5,
                false, new[] { "Number", "Roman" });

            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedShopsStyle, "Marksman", "Owned Markers",
                "Shops Style", 1, false, new[] { "Off", "Number", "Roman" });
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedShopsColor, "Marksman", "Owned Markers",
                "Shops Color", 2);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedTransmutationStyle, "Marksman", "Owned Markers",
                "Transmutation Style", 3, false, new[] { "Off", "Number", "Roman" });
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedTransmutationColor, "Marksman", "Owned Markers",
                "Transmutation Color", 4);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedUpgradesStyle, "Marksman", "Owned Markers",
                "Upgrades Style", 5, false, new[] { "Off", "Number", "Roman" });
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedUpgradesColor, "Marksman", "Owned Markers",
                "Upgrades Color", 6);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedOtherStyle, "Marksman", "Owned Markers",
                "Other Menus Style", 7, false, new[] { "Off", "Number", "Roman" });
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(OwnedOtherColor, "Marksman", "Owned Markers",
                "Other Menus Color", 8);
        }

        public override bool Unload()
        {
            if (_configWatcher != null)
            {
                _configWatcher.Dispose();
                _configWatcher = null;
            }

            if (_debounceTimer != null)
            {
                _debounceTimer.Dispose();
                _debounceTimer = null;
            }

            HarmonyInstance.UnpatchSelf();
            return true;
        }
    }
}
