using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TSB_Archipelago.Archipelago;
using TSB_Archipelago.Utils;
using UnityEngine;

namespace TSB_Archipelago
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.virunas.tsbap";
        public const string PluginName = "TSB_Archipelago";
        public const string PluginVersion = "0.1.0";
        public const string ModDisplayInfo = PluginName + " v" + PluginVersion;

        private const string APDisplayInfo = "Archipelago v" + ArchipelagoClient.APVersion;

        public static ManualLogSource BepinLogger;
        public static ArchipelagoClient Client;
        public static InventoryEditorUI inventoryEditorUI;
        public static bool ShowConnectionPanel = false;
        public static bool ArchipelagoGameActive = false;

        private static readonly Queue<Action> MainThreadQueue = new Queue<Action>();
        private Harmony harmony;

        private void Awake()
        {
            BepinLogger = Logger;
            Client = new ArchipelagoClient();
            ArchipelagoConsole.Awake();

            harmony = new Harmony(PluginGUID);
            harmony.PatchAll();
            BepinLogger.LogMessage("Archipelago plugin initialized.");
        }

        private void Start()
        {
            ArchipelagoConsole.EnableUnity();
            inventoryEditorUI = gameObject.AddComponent<InventoryEditorUI>();
            gameObject.AddComponent<ArchipelagoSavePickerUI>();

            Client.Connected += OnArchipelagoConnected;
            ArchipelagoConsole.LogMessage(ModDisplayInfo + " loaded!");
        }

        private void Update()
        {
            while (true)
            {
                Action action = null;
                lock (MainThreadQueue)
                {
                    if (MainThreadQueue.Count == 0)
                        break;

                    action = MainThreadQueue.Dequeue();
                }

                try
                {
                    action();
                }
                catch (Exception e)
                {
                    BepinLogger.LogError(e);
                }
            }
        }

        public static void RunOnMainThread(Action action)
        {
            if (action == null)
                return;

            lock (MainThreadQueue)
            {
                MainThreadQueue.Enqueue(action);
            }
        }

        private void OnArchipelagoConnected()
        {
            RunOnMainThread(
                delegate
                {
                    if (!ArchipelagoSaveStore.HasActiveProfile)
                    {
                        BepinLogger.LogError("Connected without an active AP save profile.");
                        Client.Disconnect();
                        ShowConnectionPanel = true;
                        return;
                    }

                    ArchipelagoSaveStore.UpdateActiveSeed(ArchipelagoClient.ServerData.Seed);

                    // The game's launch flow requires an internal index. The Harmony path
                    // patch redirects the actual save read/write to this AP profile.
                    Persistance.SetSelectedSaveSlotIndex(0);

                    ArchipelagoGameActive = true;
                    ShowConnectionPanel = false;

                    FrontEnd_FullGame frontEnd = FrontEnd_FullGame.Get();
                    if (frontEnd == null)
                    {
                        if (SimController.Instance != null)
                        {
                            // We connected from an active game. Keep playing here.
                            ArchipelagoConsole.LogMessage(
                                "Connected in the current game; continuing without a front-end launch."
                            );
                            return;
                        }

                        BepinLogger.LogError("Could not find FrontEnd_FullGame.");
                        Client.Disconnect();
                        ArchipelagoGameActive = false;
                        ShowConnectionPanel = true;
                        return;
                    }

                    ArchipelagoConsole.LogMessage("Launching AP save...");
                    frontEnd.DoRequestLaunchGame();
                }
            );
        }

        private void OnGUI()
        {
            ArchipelagoConsole.OnGUI();

            if (ArchipelagoGameActive && ArchipelagoClient.Authenticated && !ShowConnectionPanel)
                DrawInGameConnectionInfo();
        }

        private void DrawInGameConnectionInfo()
        {
            string text =
                "AP: "
                + ArchipelagoClient.ServerData.SlotName
                + " @ "
                + ArchipelagoClient.ServerData.Uri;
            GUI.Label(new Rect(16, Screen.height - 30, 500, 20), text);
        }

        public static void ReturnToMainMenu()
        {
            if (Client != null && ArchipelagoClient.Authenticated)
                Client.Disconnect();

            ShowConnectionPanel = false;
            ArchipelagoGameActive = false;
            ArchipelagoSaveStore.ClearActiveProfile();
            Persistance.SetSelectedSaveSlotIndex(0);
            BepinLogger.LogMessage("Returned to the vanilla main menu.");
        }

        private void OnDestroy()
        {
            if (Client != null)
            {
                Client.Connected -= OnArchipelagoConnected;
                Client.Disconnect();
            }

            if (harmony != null)
                harmony.UnpatchSelf();
        }
    }
}
