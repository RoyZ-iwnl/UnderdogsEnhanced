using System.Reflection;
using GHPC;
using GHPC.Equipment.Optics;
using GHPC.Vehicle;
using GHPC.Weapons;
using GHPC.Weaponry;
using MelonLoader;

namespace UnderdogsEnhanced
{
    public static class LuchsMain
    {
        public static MelonPreferences_Entry<bool> luchs_enabled;
        public static MelonPreferences_Entry<bool> stab_luchs;

        public static void Config(MelonPreferences_Category cfg)
        {
            luchs_enabled = cfg.CreateEntry("Luchs Mod Master Switch", true);
            luchs_enabled.Description = "////////////////////////////////////Luchs Mod////////////////////////////////////";

            stab_luchs = cfg.CreateEntry("Luchs Stabilizer", true);
            stab_luchs.Comment = "Gives Luchs A1/A2 a point stabilizer (default: enabled)";
        }

        public static void Apply(Vehicle vic)
        {
            string name = vic.FriendlyName;
            if (!luchs_enabled.Value) return;
            if (!IsSupportedVariant(name)) return;
            if (!stab_luchs.Value) return;

#if DEBUG
            UnderdogsDebug.LogTiming($"[TIMING]   > 匹配 Luchs 稳定器改装");
#endif

            WeaponsManager weapons_manager = vic.GetComponent<WeaponsManager>();
            WeaponSystemInfo main_gun_info = weapons_manager?.Weapons != null && weapons_manager.Weapons.Length > 0
                ? weapons_manager.Weapons[0]
                : null;

            if (main_gun_info == null) return;

            AimablePlatform[] aimables = vic.AimablePlatforms;
            if (aimables == null || aimables.Length < 2) return;

            FieldInfo stab_mode = typeof(AimablePlatform).GetField("_stabMode", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo stab_active = typeof(AimablePlatform).GetField("_stabActive", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo stab_FCS_active = typeof(FireControlSystem).GetProperty("StabsActive", BindingFlags.Instance | BindingFlags.Public);

            stab_FCS_active.SetValue(main_gun_info.FCS, true);
            main_gun_info.FCS.CurrentStabMode = StabilizationMode.WorldPoint;

            aimables[0].Stabilized = true;
            stab_active.SetValue(aimables[0], true);
            stab_mode.SetValue(aimables[0], StabilizationMode.WorldPoint);

            aimables[1].Stabilized = true;
            stab_active.SetValue(aimables[1], true);
            stab_mode.SetValue(aimables[1], StabilizationMode.WorldPoint);
        }

        internal static bool IsSupportedVariant(string vehicleName)
        {
            return vehicleName == "Luchs A1" || vehicleName == "Luchs A2";
        }
    }
}
