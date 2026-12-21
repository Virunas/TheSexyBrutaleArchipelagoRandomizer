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

    [HarmonyPatch(typeof(FlowHandler), "BeginFlow")]
    public static class ArchipelagoFlowStartLogPatch
    {
        private static bool Prefix(FlowHandler __instance)
        {
            if (!Plugin.ArchipelagoGameActive || __instance == null)
                return true;

            string handlerName = __instance.name;

            if (
                handlerName == "Completed Flow (Selector)"
                || handlerName == "Completed Flow (1st Time)"
                || handlerName == "Ending Ceremony"
                || handlerName == "Fade In Clock"
                || handlerName == "Watch Clay See Trinity"
                || handlerName == "Rewinding Clock"
                || handlerName == "Remove Items"
            )
            {
                Plugin.BepinLogger.LogMessage(
                    "Archipelago: blocked vanilla completion/reset flow '" + handlerName + "'."
                );
                return false;
            }

            FlowStageBase stage = __instance.CurrentStage;
            if (stage == null)
                stage = __instance.StartStage;

            string stageName = stage == null ? "<null>" : stage.GetType().Name;

            Plugin.BepinLogger.LogMessage(
                "AP FLOW START: handler='"
                    + handlerName
                    + "' replay='"
                    + (__instance.ReplayUID ?? "")
                    + "' stage='"
                    + stageName
                    + "'"
            );

            return true;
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

            if (__instance == null || __instance.GameFlowManagerPrefab == null)
            {
                Plugin.BepinLogger.LogError(
                    "Archipelago: LevelLoadTest has no GameFlowManagerPrefab."
                );
                return;
            }

            GameFlowManager flowManager = __instance.GameFlowManagerPrefab;

            Plugin.BepinLogger.LogMessage(
                "Archipelago: GameFlow stage count = " + flowManager.GetNumStage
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
                        + ": UID='"
                        + Safe(stage.GameFlowStageUID)
                        + "' Zone='"
                        + Safe(stage.StartInZone)
                        + "' Short='"
                        + Safe(stage.DebugShortDescription)
                        + "' Long='"
                        + Safe(stage.DebugLongDescription)
                        + "'"
                );

                LevelDebugSetup setup = stage.GetComponentInChildren<LevelDebugSetup>();

                if (setup == null)
                    continue;

                LogList("Stage " + i + " persistent flags", setup.StartingPersistantScheduleFlags);
                LogList("Stage " + i + " triggered flows", setup.StartingFlowHandlers);
                LogList("Stage " + i + " triggered premonitions", setup.StartingPremonitions);
                LogList("Stage " + i + " starting items", setup.StartingItems);

                if (
                    i == 3
                    && setup.StartingItems != null
                    && setup.StartingItems.Remove("item_marquis_pocketwatch")
                )
                {
                    Plugin.BepinLogger.LogMessage(
                        "Archipelago: removed pocketwatch from stage 3 starting items."
                    );
                }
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

        private static void LogList(string label, System.Collections.Generic.List<string> values)
        {
            string output = label + ":";

            if (values != null)
            {
                for (int i = 0; i < values.Count; i++)
                    output += " " + values[i];
            }

            Plugin.BepinLogger.LogMessage(output);
        }
    }

    [HarmonyPatch(typeof(SimController), "UpdateDebugSetupPartI")]
    public static class ArchipelagoInitialWorldStatePatch
    {
        private const string StateList = "TSB Archipelago";
        private const string StateMarker = "baseline_v2";

        private static readonly string[] SavedCharacterFlags =
        {
            "gfs_01pc_sixpencesaved",
            "gfs_03pc_trinitysaved",
            "gfs_05pc_willowsaved",
            "gfs_07pc_tequilasaved",
            "gfs_09pc_greysonsaved",
            "gfs_11pc_aurumsaved",
        };

        private static readonly string[] TriggeredFlows =
        {
            "flow_chapel_tutorial",
            "flow_chapel_postscript",
            "flow_casino_premonition",
            "flow_willow_premonition",
            "flow_music_premonition",
            "flow_theatre_goldskull",
            "flow_hnh_premonition",
        };

        private static readonly string[] TriggeredPremonitions =
        {
            "premonition_casino",
            "premonition_willow",
            "premonition_music",
            "premonition_theatre",
            "premonition_hnh",
        };

        private static void Postfix()
        {
            if (!Plugin.ArchipelagoGameActive || !ArchipelagoSaveStore.HasActiveProfile)
                return;
            ManagedMenuConfig config = ManagedMenuConfig.Instance;
            if (config != null && config.VictimList != null)
            {
                for (int i = 0; i < config.VictimList.Count; i++)
                {
                    ManagedMenuConfig.VictimInfo victim = config.VictimList[i];
                    Plugin.BepinLogger.LogMessage(
                        "AP victim flags: "
                            + victim.VictimUID
                            + " activated='"
                            + victim.VictimActivatedScheduleFlag
                            + "' saved='"
                            + victim.VictimSavedScheduleFlag
                            + "'"
                    );
                }
            }
            if (Persistance.DoesStringListContain(StateList, StateMarker))
                return;

            for (int i = 0; i < SavedCharacterFlags.Length; i++)
                GameDirector.SetScheduleFlag(SavedCharacterFlags[i], true, true);

            for (int i = 0; i < TriggeredFlows.Length; i++)
                Persistance.SetTriggeredFlowHandler(TriggeredFlows[i]);

            for (int i = 0; i < TriggeredPremonitions.Length; i++)
                Persistance.SetTriggeredPremonition(TriggeredPremonitions[i]);

            Persistance.PlayerLosesPersistentItem("item_marquis_pocketwatch");

            ManagedMenuManager menuManager = ManagedMenuManager.GetInstance();
            if (menuManager != null)
            {
                menuManager.SetPocketWatchMenu(ManagedMenuManager.MenuType.InGamePocketWatchBroken);
            }

            Persistance.AddToStringList(StateList, StateMarker);
            Plugin.BepinLogger.LogMessage("Archipelago: initialized the AP world state.");
        }
    }

    [HarmonyPatch(typeof(BloodyGirlCutscene), "OnStartStage")]
    public static class SkipArchipelagoBloodyGirlCutsceneStartPatch
    {
        private static bool Prefix()
        {
            return !Plugin.ArchipelagoGameActive;
        }
    }

    [HarmonyPatch(typeof(BloodyGirlCutscene), "IsStageComplete")]
    public static class SkipArchipelagoBloodyGirlCutsceneCompletePatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (!Plugin.ArchipelagoGameActive)
                return true;

            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(MissionGUI), "Update")]
    public static class HideArchipelagoVanillaMissionPatch
    {
        private static bool Prefix(MissionGUI __instance)
        {
            if (!Plugin.ArchipelagoGameActive)
                return true;

            if (__instance.Sliders != null)
            {
                for (int i = 0; i < __instance.Sliders.Count; i++)
                {
                    if (__instance.Sliders[i] != null)
                        __instance.Sliders[i].SetDesiredAnimation(0f, false);
                }
            }

            if (__instance.Texts != null)
            {
                for (int i = 0; i < __instance.Texts.Count; i++)
                {
                    if (__instance.Texts[i] != null)
                        __instance.Texts[i].text = string.Empty;
                }
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(SimController), "UpdateDebugSetupPartII")]
    public static class ArchipelagoBrokenWatchPatch
    {
        private static void Postfix()
        {
            if (!Plugin.ArchipelagoGameActive)
                return;

            Inventory.SetUpgradeActive("upgrade_full_day", false);

            Persistance.PlayerLosesPersistentItem("item_marquis_pocketwatch");
            Persistance.PlayerGetsPersistentItem("item_marquis_broken_pocketwatch");

            CharacterInventory playerInventory = PopulationHandler.GetPlayerInventory();
            if (playerInventory != null)
            {
                InventoryItem repairedWatch = Inventory.GetItem("item_marquis_pocketwatch");
                if (repairedWatch != null)
                {
                    playerInventory.LoseItem(
                        repairedWatch,
                        InventoryItem.eNotificationLevel.eSilent
                    );
                }

                InventoryItem brokenWatch = Inventory.GetItem("item_marquis_broken_pocketwatch");
                if (brokenWatch != null)
                {
                    playerInventory.AcquireItem(
                        brokenWatch,
                        InventoryItem.eNotificationLevel.eSilent
                    );
                }
            }

            ManagedMenuManager menuManager = ManagedMenuManager.GetInstance();
            if (menuManager != null)
            {
                menuManager.SetPocketWatchMenu(ManagedMenuManager.MenuType.InGamePocketWatchBroken);
            }
        }
    }

    [HarmonyPatch(typeof(PopUpMessage), "ShouldShow")]
    public static class SuppressArchipelagoTutorialPopupsPatch
    {
        private static bool Prefix(PopUpMessage __instance, ref bool __result)
        {
            if (!Plugin.ArchipelagoGameActive || !(__instance is PopUpMessageTutorialPrompt))
            {
                return true;
            }

            __result = false;
            return false;
        }
    }
}
