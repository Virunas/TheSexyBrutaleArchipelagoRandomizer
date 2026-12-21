using HarmonyLib;

namespace TSB_Archipelago.Archipelago
{
    /*
     * =========================================================
     * SLOT 5 -> ARCHIPELAGO CONNECTION PANEL
     * =========================================================
     */
    [HarmonyPatch(typeof(FrontEnd_FullGame), "DoRequestLaunchGame")]
    public static class FrontEndLaunchPatch
    {
        private static bool Prefix()
        {
            // Do not let a vanilla menu action launch while the AP picker is covering it.
            return !Plugin.ShowConnectionPanel;
        }
    }

    /*
     * =========================================================
     * ARCHIPELAGO POST-TUTORIAL START
     * =========================================================
     *
     * LevelLoadTest.Awake() is where Sexy Brutale actually
     * consumes GameFlowManager's debug skip state.
     *
     * The original game does:
     *
     *     GetDebugSkipState(...)
     *
     * and if one exists:
     *
     *     LaunchLevels.Clear();
     *     LaunchLevels.Add(
     *         SkipState.StartInZone.ToLower()
     *     );
     *
     * Therefore we force the game's built-in
     * StartOfGameSkipState immediately before Awake()
     * reads it.
     *
     * This means every Archipelago run skips the tutorial,
     * regardless of whether its AP save is new or existing.
     */
    [HarmonyPatch(typeof(LevelLoadTest), "Awake")]
    public static class ArchipelagoLevelLoadPatch
    {
        private static void Prefix(LevelLoadTest __instance)
        {
            if (!Plugin.ArchipelagoGameActive)
                return;

            Plugin.BepinLogger.LogMessage(
                "Archipelago: forcing post-tutorial " + "game-flow state."
            );

            /*
             * Vanilla StartOfGameSkipStateIndex is 1.
             */
            if (!ArchipelagoSaveStore.HasActiveGameSave)
            {
                GameFlowManager.SetDebugSkipState(true, 3);
            }
            else
            {
                Plugin.BepinLogger.LogMessage(
                    "Existing AP save: keeping its saved start position."
                );
            }

            /*
             * Log the game-flow stages so we can identify
             * exactly which zone corresponds to the mansion
             * front entrance.
             */
            if (__instance == null || __instance.GameFlowManagerPrefab == null)
            {
                Plugin.BepinLogger.LogError(
                    "Archipelago: " + "LevelLoadTest has no " + "GameFlowManagerPrefab."
                );

                return;
            }

            GameFlowManager flowManager = __instance.GameFlowManagerPrefab;

            Plugin.BepinLogger.LogMessage(
                "Archipelago: " + "GameFlow stage count = " + flowManager.GetNumStage
            );

            for (int i = 0; i < flowManager.GetNumStage; i++)
            {
                GameFlowStageData stage = flowManager.GetStage(i);

                if (stage == null)
                {
                    Plugin.BepinLogger.LogMessage("GameFlow Stage " + i + ": <null>");

                    continue;
                }

                Plugin.BepinLogger.LogMessage(
                    "GameFlow Stage "
                        + i
                        + ":"
                        + " UID='"
                        + Safe(stage.GameFlowStageUID)
                        + "'"
                        + " Zone='"
                        + Safe(stage.StartInZone)
                        + "'"
                        + " Short='"
                        + Safe(stage.DebugShortDescription)
                        + "'"
                        + " Long='"
                        + Safe(stage.DebugLongDescription)
                        + "'"
                );
            }

            /*
             * Log the exact stage we're currently asking
             * Sexy Brutale to start from.
             */
            int startIndex = GameFlowManager.StartOfGameSkipStateIndex;

            GameFlowStageData startStage = flowManager.GetStage(startIndex);

            if (startStage != null)
            {
                Plugin.BepinLogger.LogMessage(
                    "ARCHIPELAGO START STAGE:"
                        + " Index="
                        + startIndex
                        + " UID='"
                        + Safe(startStage.GameFlowStageUID)
                        + "'"
                        + " Zone='"
                        + Safe(startStage.StartInZone)
                        + "'"
                        + " Description='"
                        + Safe(startStage.DebugShortDescription)
                        + "'"
                );
            }
            else
            {
                Plugin.BepinLogger.LogError(
                    "Archipelago: could not obtain "
                        + "StartOfGameSkipStateIndex "
                        + startIndex
                        + "."
                );
            }
        }

        private static void Postfix()
        {
            if (Plugin.ArchipelagoGameActive)
                GameFlowManager.SetDebugSkipState(false, -1);
        }

        private static string Safe(string value)
        {
            return value ?? string.Empty;
        }
    }
}
