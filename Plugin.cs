using BepInEx;
using BepInEx.Logging;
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

        public const string ModDisplayInfo = $"{PluginName} v{PluginVersion}";
        private const string APDisplayInfo = $"Archipelago v{ArchipelagoClient.APVersion}";

        public static ManualLogSource BepinLogger;
        public static ArchipelagoClient ArchipelagoClient;

        private void Awake()
        {
            BepinLogger = Logger;
            ArchipelagoClient = new ArchipelagoClient();

            // IMPORTANT: do NOT touch Time/Screen/GUI/etc here
            ArchipelagoConsole.Awake();

            BepinLogger.LogMessage("NEW BUILD: Plugin.Awake reached");
        }

        private void Start()
        {
            // Safe place to enable Unity-dependent console layout/time usage
            ArchipelagoConsole.EnableUnity();

            ArchipelagoConsole.LogMessage($"{ModDisplayInfo} loaded!");
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(16, 16, 300, 20), ModDisplayInfo);
            ArchipelagoConsole.OnGUI();

            var statusMessage = ArchipelagoClient.Authenticated
                ? " Status: Connected"
                : " Status: Disconnected";
            GUI.Label(new Rect(16, 50, 300, 20), APDisplayInfo + statusMessage);

            if (!ArchipelagoClient.Authenticated)
            {
                GUI.Label(new Rect(16, 70, 150, 20), "Host: ");
                GUI.Label(new Rect(16, 90, 150, 20), "Player Name: ");
                GUI.Label(new Rect(16, 110, 150, 20), "Password: ");

                ArchipelagoClient.ServerData.Uri = GUI.TextField(
                    new Rect(150, 70, 150, 20),
                    ArchipelagoClient.ServerData.Uri ?? string.Empty
                );
                ArchipelagoClient.ServerData.SlotName = GUI.TextField(
                    new Rect(150, 90, 150, 20),
                    ArchipelagoClient.ServerData.SlotName ?? string.Empty
                );
                ArchipelagoClient.ServerData.Password = GUI.TextField(
                    new Rect(150, 110, 150, 20),
                    ArchipelagoClient.ServerData.Password ?? string.Empty
                );

                if (
                    GUI.Button(new Rect(16, 130, 100, 20), "Connect")
                    && !IsNullOrWhiteSpaceCompat(ArchipelagoClient.ServerData.SlotName)
                )
                {
                    ArchipelagoClient.Connect();
                }
            }
        }

        private static bool IsNullOrWhiteSpaceCompat(string s)
        {
            return s == null || s.Trim().Length == 0;
        }
    }
}
