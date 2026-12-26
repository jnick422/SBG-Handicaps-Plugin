using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Handicaps.Network;

namespace Handicaps;

[BepInPlugin(PluginInfo.PLUGIN_IDENTIFIER, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInProcess("Super Battle Golf.exe")]
public class HandicapPlugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    private Harmony _harmony;
        
    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;

        _harmony = new Harmony(PluginInfo.PLUGIN_IDENTIFIER);
        _harmony.PatchAll(typeof(HandicapPlugin).Assembly);

        HandicapNetwork.RegisterHandlers();
        
        Logger.LogInfo($"Plugin {PluginInfo.PLUGIN_NAME} version {PluginInfo.PLUGIN_VERSION} is loaded!");
    }
}
