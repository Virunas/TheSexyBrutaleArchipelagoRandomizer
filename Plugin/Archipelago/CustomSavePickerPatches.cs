using HarmonyLib;
using TSB_Archipelago.Archipelago;

namespace TSB_Archipelago
{
    // Open the custom AP picker when the front-end menu is ready.
    [HarmonyPatch(typeof(ManagedMenuManager), "PostInit")]
    public static class OpenArchipelagoSavePickerPatch
    {
        private static void Postfix()
        {
            if (!Plugin.ArchipelagoGameActive)
                Plugin.ShowConnectionPanel = true;
        }
    }

    [HarmonyPatch(typeof(CloudExtras), "UseCloudStorage", MethodType.Getter)]
    public static class ArchipelagoUseLocalSavePatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (!Plugin.ArchipelagoGameActive || !ArchipelagoSaveStore.HasActiveProfile)
                return true;

            Plugin.BepinLogger.LogMessage(
                "Archipelago: using the local AP save path instead of cloud storage."
            );

            __result = false;
            return false;
        }
    }

    // The vanilla menu remains underneath the custom picker but cannot receive input.
    [HarmonyPatch(typeof(ManagedMenuManager), "Tick")]
    public static class BlockVanillaMenuDuringArchipelagoPickerPatch
    {
        private static bool Prefix()
        {
            return !Plugin.ShowConnectionPanel;
        }
    }

    // Persistance uses this path for local reads and writes. AP saves therefore stay outside
    // all five vanilla SaveFileN.gd files.
    [HarmonyPatch(typeof(Persistance), "GetGameSaveFilePath")]
    public static class ArchipelagoSavePathPatch
    {
        private static bool Prefix(ref string __result)
        {
            Plugin.BepinLogger.LogMessage(
                "Save-path Prefix called. AP active="
                    + Plugin.ArchipelagoGameActive
                    + ", profile active="
                    + ArchipelagoSaveStore.HasActiveProfile
            );
            if (!Plugin.ArchipelagoGameActive || !ArchipelagoSaveStore.HasActiveProfile)
                return true;

            string apPath = ArchipelagoSaveStore.GetActiveGameSavePath();
            Plugin.BepinLogger.LogMessage("Redirecting game save path to: " + apPath);

            __result = apPath;
            return false;
        }
    }

    [HarmonyPatch(typeof(SimController), "DoExitGameToFrontEnd")]
    public static class ArchipelagoReturnToPickerPatch
    {
        private static void Postfix()
        {
            if (!Plugin.ArchipelagoGameActive)
                return;

            if (Plugin.Client != null)
                Plugin.Client.Disconnect();

            Plugin.ArchipelagoGameActive = false;
            ArchipelagoSaveStore.ClearActiveProfile();
            Plugin.ShowConnectionPanel = true;

            Plugin.BepinLogger.LogMessage("Returned to the AP connection picker.");
        }
    }
}
