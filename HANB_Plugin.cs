using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;

namespace HandsAreNotBusy;

[BepInPlugin("com.lacyway.hanb", "HandsAreNotBusy", "2.0.0")]
internal sealed class HANB_Plugin : BasePlugin
{
    internal static ConfigEntry<KeyboardShortcut> ResetKey;
    internal static ManualLogSource HANB_Logger;

    public override void Load()
    {
        ResetKey = Config.Bind("Keybind", "Reset Key", new KeyboardShortcut(KeyCode.End), new ConfigDescription("The key to reset the broken controller with."));
        HANB_Logger = Log;

        Il2CppInjection.RegisterAll(typeof(HANB_Plugin).Assembly, Log);
        new HANB_Patch().Enable();

        HANB_Logger.LogInfo($"{nameof(HANB_Plugin)} has been loaded.");
    }
}
