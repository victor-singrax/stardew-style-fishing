using BepInEx;
using BepInEx.Bootstrap;

namespace StardewStyleFishing;

[ModMenuIgnore]
[BepInPlugin("StardewStyleFishing.ModMenu", "Stardew-Style Fishing Settings", "1.1.1")]
[BepInDependency(FishingDiagnostics.PluginId, "1.1.1")]
[BepInDependency("org.silksong-modding.modmenu")]
public sealed class MenuPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        // Edit the live configuration owned by the fishing plugin.
        var fishing = Chainloader.PluginInfos[FishingDiagnostics.PluginId].Instance;
        FishingConfigMenu.Register(fishing.Config);
        Logger.LogInfo("Registered title-screen fishing settings with ModMenu.");
    }
}
