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

        public const int ArchipelagoLauncherSlot = 4;

        public static ManualLogSource BepinLogger;
        public static ArchipelagoClient ArchipelagoClient;
        public static InventoryEditorUI inventoryEditorUI;

        public static bool ShowConnectionPanel = false;

        /*
         * Tells our Harmony patch that the second call to
         * DoRequestLaunchGame is intentional.
         */
        public static bool ArchipelagoGameActive = false;

        private static readonly Queue<Action> MainThreadQueue = new Queue<Action>();

        private Harmony harmony;

        private void Awake()
        {
            BepinLogger = Logger;

            ArchipelagoClient = new ArchipelagoClient();

            ArchipelagoConsole.Awake();

            harmony = new Harmony(PluginGUID);

            harmony.PatchAll();

            BepinLogger.LogMessage("NEW BUILD: Plugin.Awake reached");
        }

        private void Start()
        {
            ArchipelagoConsole.EnableUnity();

            inventoryEditorUI = gameObject.AddComponent<InventoryEditorUI>();

            ArchipelagoClient.Connected += OnArchipelagoConnected;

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
                    BepinLogger.LogMessage("Preparing Archipelago game...");

                    /*
                     * For now create a fresh native SaveFile.
                     *
                     * Next step is replacing this with our
                     * unlimited AP profile loader.
                     */
                    Persistance.CurrentSaveFile = new SaveFile();

                    /*
                     * Mark it as an AP run.
                     */
                    Persistance.CurrentSaveFile.AddToStringList("Archipelago", "enabled");

                    Persistance.CurrentSaveFile.AddToStringList(
                        "Archipelago",
                        "slot=" + ArchipelagoClient.ServerData.SlotName
                    );

                    if (!string.IsNullOrEmpty(ArchipelagoClient.ServerData.Seed))
                    {
                        Persistance.CurrentSaveFile.AddToStringList(
                            "Archipelago",
                            "seed=" + ArchipelagoClient.ServerData.Seed
                        );
                    }

                    ArchipelagoGameActive = true;
                    ShowConnectionPanel = false;

                    FrontEnd_FullGame frontEnd = FrontEnd_FullGame.Get();

                    if (frontEnd == null)
                    {
                        BepinLogger.LogError("Could not find FrontEnd_FullGame.");

                        return;
                    }

                    ArchipelagoConsole.LogMessage("Launching Archipelago game...");

                    frontEnd.DoRequestLaunchGame();
                }
            );
        }

        private void OnGUI()
        {
            ArchipelagoConsole.OnGUI();

            /*
             * Small status display once we're actually in
             * Archipelago mode.
             */
            if (ArchipelagoGameActive && ArchipelagoClient.Authenticated && !ShowConnectionPanel)
            {
                DrawInGameConnectionInfo();
            }

            if (!ShowConnectionPanel)
                return;

            GUI.Box(new Rect(8, 8, 330, 205), "Archipelago");

            GUI.Label(new Rect(16, 35, 300, 20), ModDisplayInfo);

            string statusMessage = ArchipelagoClient.Authenticated
                ? "Status: Connected"
                : "Status: Disconnected";

            GUI.Label(new Rect(16, 55, 300, 20), APDisplayInfo + " - " + statusMessage);

            if (ArchipelagoClient.Authenticated)
            {
                DrawConnectedPanel();
                return;
            }

            DrawConnectionPanel();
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

        private void DrawConnectionPanel()
        {
            GUI.Label(new Rect(16, 85, 130, 20), "Host:");

            GUI.Label(new Rect(16, 110, 130, 20), "Player Name:");

            GUI.Label(new Rect(16, 135, 130, 20), "Password:");

            ArchipelagoClient.ServerData.Uri = GUI.TextField(
                new Rect(150, 85, 170, 20),
                ArchipelagoClient.ServerData.Uri ?? string.Empty
            );

            ArchipelagoClient.ServerData.SlotName = GUI.TextField(
                new Rect(150, 110, 170, 20),
                ArchipelagoClient.ServerData.SlotName ?? string.Empty
            );

            ArchipelagoClient.ServerData.Password = GUI.TextField(
                new Rect(150, 135, 170, 20),
                ArchipelagoClient.ServerData.Password ?? string.Empty
            );

            if (
                GUI.Button(new Rect(16, 170, 100, 25), "Connect")
                && !IsNullOrWhiteSpaceCompat(ArchipelagoClient.ServerData.SlotName)
            )
            {
                ArchipelagoClient.Connect();
            }

            if (GUI.Button(new Rect(125, 170, 100, 25), "Cancel"))
            {
                ReturnToMainMenu();
            }
        }

        private void DrawConnectedPanel()
        {
            GUI.Label(
                new Rect(16, 90, 300, 20),
                "Connected as: " + ArchipelagoClient.ServerData.SlotName
            );

            GUI.Label(new Rect(16, 115, 300, 20), "Server: " + ArchipelagoClient.ServerData.Uri);

            if (GUI.Button(new Rect(16, 155, 110, 25), "Disconnect"))
            {
                ArchipelagoClient.Disconnect();

                ReturnToMainMenu();
            }
        }

        public static void ReturnToMainMenu()
        {
            ShowConnectionPanel = false;
            ArchipelagoGameActive = false;

            Persistance.SetSelectedSaveSlotIndex(0);

            BepinLogger.LogMessage("Returned to main menu.");
        }

        private static bool IsNullOrWhiteSpaceCompat(string s)
        {
            return s == null || s.Trim().Length == 0;
        }

        private void OnDestroy()
        {
            if (ArchipelagoClient != null)
            {
                ArchipelagoClient.Connected -= OnArchipelagoConnected;

                ArchipelagoClient.Disconnect();
            }

            if (harmony != null)
            {
                harmony.UnpatchSelf();
            }
        }
    }
}
