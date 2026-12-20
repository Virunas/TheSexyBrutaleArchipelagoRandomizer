using HarmonyLib;
using UnityEngine.UI;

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
            /*
             * Slots 1-4 stay completely vanilla.
             */
            if (Persistance.SelectedSaveSlotIndex != Plugin.ArchipelagoLauncherSlot)
            {
                return true;
            }

            /*
             * Once the Archipelago connection has succeeded,
             * Plugin.cs calls DoRequestLaunchGame() again.
             *
             * Let that second launch request through.
             */
            if (Plugin.ArchipelagoGameActive)
            {
                Plugin.BepinLogger.LogMessage("Launching Archipelago game.");

                return true;
            }

            /*
             * First press of slot 5:
             * do NOT launch the vanilla game.
             *
             * Open our connection panel instead.
             */
            Plugin.ShowConnectionPanel = true;

            Plugin.BepinLogger.LogMessage(
                "Save slot 5 selected. " + "Opening Archipelago connection panel."
            );

            return false;
        }
    }

    /*
     * =========================================================
     * SLOT 5 DISPLAY TEXT
     * =========================================================
     *
     * Tries to rename the UI associated with native slot 5.
     *
     * Existing save:
     *
     *     Saved Game 5
     *     <area>
     *
     * becomes:
     *
     *     Archipelago
     *     Connect to a Multiworld
     *
     * Empty save:
     *
     *     Save Game 5
     *     START NEW GAME
     *
     * becomes:
     *
     *     Archipelago
     *     CONNECT TO ARCHIPELAGO
     */
    [HarmonyPatch(typeof(SaveFileDescriptor), "Update")]
    public static class SaveFileDescriptorPatch
    {
        private static void Postfix(SaveFileDescriptor __instance)
        {
            if (__instance == null)
                return;

            /*
             * Native slot index 4 = visible slot 5.
             */
            if (__instance.SaveFileID != Plugin.ArchipelagoLauncherSlot)
            {
                return;
            }

            /*
             * Existing-save fields.
             */
            if (__instance.SaveFileNameText != null)
            {
                __instance.SaveFileNameText.text = "Archipelago";
            }

            if (__instance.SaveFileAreaText != null)
            {
                __instance.SaveFileAreaText.text = "Connect to a Multiworld";
            }

            /*
             * Search the entire descriptor hierarchy
             * for any other Text components.
             */
            Text[] texts = __instance.GetComponentsInChildren<Text>(true);

            if (texts == null)
                return;

            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];

                if (text == null)
                    continue;

                if (string.IsNullOrEmpty(text.text))
                    continue;

                string current = text.text.Trim();

                /*
                 * Slot title.
                 */
                if (
                    current == "Save Game 5"
                    || current == "Saved Game 5"
                    || current == "Save Game 4"
                    || current == "Saved Game 4"
                )
                {
                    text.text = "Archipelago";

                    continue;
                }

                /*
                 * New-game action text.
                 */
                if (current == "START NEW GAME" || current == "Start New Game")
                {
                    text.text = "CONNECT TO ARCHIPELAGO";

                    continue;
                }
            }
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
            GameFlowManager.SetStartOfGameSkipState();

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

        private static string Safe(string value)
        {
            return value ?? string.Empty;
        }
    }
}
