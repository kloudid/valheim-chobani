using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllTheGunz
{
    [BepInPlugin(Id, "AllTheGunz", "0.6.2")]
    [BepInDependency(Jotunn.Main.ModGuid, BepInDependency.DependencyFlags.HardDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "com.chobani.allthegunz";
        internal static ConfigEntry<KeyboardShortcut> Reload;
        internal static ConfigEntry<KeyCode> Guard;
        private readonly Harmony patches = new Harmony(Id);

        private void Awake()
        {
            Reload = Config.Bind("Controls", "Reload", new KeyboardShortcut(KeyCode.Y),
                "Reload the equipped firearm. G opens the radial menu and R holsters.");
            Guard = Config.Bind("Controls", "NightguardModifier", KeyCode.LeftAlt,
                "Hold with right-click to block instead of aiming when using Nightguard and the pistol.");
            patches.PatchAll(typeof(Plugin).Assembly);
            PrefabManager.OnVanillaPrefabsAvailable += Register;
        }

        private void Register()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Register;
            try
            {
                Visuals.Load(Info.Location, Logger);
                ReloadFeedback.Initialize(Logger);
                Items.Register();
                Logger.LogInfo("Firearms ready. Hold block to aim. Reload key " + Reload.Value);
                Logger.LogInfo("Registered Pistol9mm, Ammo9mm, Ironwatch, Ammo556 and Nightguard.");
                HudArt.Prepare();
                Logger.LogInfo("Prepared textured ammo HUD and bright reserve icon.");
            }
            catch (System.Exception error) { Logger.LogError(error); }
            try
            {
                NightguardArmor.Register();
                Logger.LogInfo("Registered NightguardHelmet, NightguardChest and NightguardLegs.");
            }
            catch (System.Exception error) { Logger.LogError(error); }
        }

        private void Update()
        {
            if (Reload.Value.IsDown()) Magazine.Reload(Player.m_localPlayer);
        }

        private void LateUpdate()
        {
            AmmoHud.Update();
        }

        private void OnDestroy()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Register;
            patches.UnpatchSelf();
            AmmoHud.Clear();
            HudArt.Dispose();
            ReloadFeedback.Dispose();
        }
    }
}
