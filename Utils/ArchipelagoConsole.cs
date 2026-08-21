using System.Collections.Generic;
using System.Linq;
using TSB_Archipelago.Archipelago;
using UnityEngine;

namespace TSB_Archipelago.Utils
{
    public static class ArchipelagoConsole
    {
        public static bool Hidden = true;

        private static readonly List<string> logLines = new List<string>();

        private static bool unityReady = false;

        private static Vector2 scrollView;
        private static Rect window;
        private static Rect scroll;
        private static Rect text;
        private static Rect hideShowButton;

        private static GUIStyle textStyle = new GUIStyle();
        private static string scrollText = "";

        private static float lastUpdateTime = 0f;

        private const int MaxLogLines = 80;
        private const float HideTimeout = 15f;

        private static string CommandText = "!help";
        private static Rect CommandTextRect;
        private static Rect SendCommandButton;

        /// <summary>
        /// Call this early if you want; it will NOT touch Unity engine APIs.
        /// </summary>
        public static void Awake()
        {
            Plugin.BepinLogger.LogMessage(
                "NEW BUILD: ArchipelagoConsole.Awake reached (no Unity calls)"
            );

            // Do NOT call Time.time or Screen.* here.
            // Do NOT call UpdateWindow() here.
        }

        /// <summary>
        /// Call this AFTER Unity has had a few frames to initialize.
        /// This enables Time/Screen/GUI usage safely.
        /// </summary>
        public static void EnableUnity()
        {
            unityReady = true;
            lastUpdateTime = Time.time;
            UpdateWindow();
        }

        public static void LogMessage(string message)
        {
            if (message == null || message.Trim().Length == 0)
                return;

            if (logLines.Count == MaxLogLines)
                logLines.RemoveAt(0);

            logLines.Add(message);

            // Always safe (BepInEx logger)
            Plugin.BepinLogger.LogMessage(message);

            // Only touch Unity APIs after EnableUnity()
            if (unityReady)
            {
                lastUpdateTime = Time.time;
                UpdateWindow();
            }
        }

        public static void OnGUI()
        {
            if (!unityReady)
                return;

            if (logLines.Count == 0)
                return;

            if (!Hidden || Time.time - lastUpdateTime < HideTimeout)
            {
                scrollView = GUI.BeginScrollView(window, scrollView, scroll);
                GUI.Box(text, "");
                GUI.Box(text, scrollText, textStyle);
                GUI.EndScrollView();
            }

            if (GUI.Button(hideShowButton, Hidden ? "Show" : "Hide"))
            {
                Hidden = !Hidden;
                UpdateWindow();
            }

            if (Hidden || !ArchipelagoClient.Authenticated)
                return;

            CommandText = GUI.TextField(CommandTextRect, CommandText);
            if (
                CommandText != null
                && CommandText.Trim().Length > 0
                && GUI.Button(SendCommandButton, "Send")
            )
            {
                Plugin.ArchipelagoClient.SendMessage(CommandText);
                CommandText = "";
            }
        }

        public static void UpdateWindow()
        {
            if (!unityReady)
                return;

            scrollText = "";

            if (Hidden)
            {
                if (logLines.Count > 0)
                    scrollText = logLines[logLines.Count - 1];
            }
            else
            {
                for (var i = 0; i < logLines.Count; i++)
                {
                    scrollText += "> ";
                    scrollText += logLines.ElementAt(i);
                    if (i < logLines.Count - 1)
                        scrollText += "\n\n";
                }
            }

            var width = (int)(Screen.width * 0.4f);
            int height;
            int scrollDepth;

            if (Hidden)
            {
                height = (int)(Screen.height * 0.03f);
                scrollDepth = height;
            }
            else
            {
                height = (int)(Screen.height * 0.3f);
                scrollDepth = height * 10;
            }

            window = new Rect(Screen.width / 2 - width / 2, 0, width, height);
            scroll = new Rect(0, 0, width * 0.9f, scrollDepth);
            scrollView = new Vector2(0, scrollDepth);
            text = new Rect(0, 0, width, scrollDepth);

            textStyle.alignment = TextAnchor.LowerLeft;
            textStyle.fontSize = Hidden
                ? (int)(Screen.height * 0.0165f)
                : (int)(Screen.height * 0.0185f);
            textStyle.normal.textColor = Color.white;
            textStyle.wordWrap = !Hidden;

            var xPadding = (int)(Screen.width * 0.01f);
            var yPadding = (int)(Screen.height * 0.01f);

            textStyle.padding = Hidden
                ? new RectOffset(xPadding / 2, xPadding / 2, yPadding / 2, yPadding / 2)
                : new RectOffset(xPadding, xPadding, yPadding, yPadding);

            var buttonWidth = (int)(Screen.width * 0.12f);
            var buttonHeight = (int)(Screen.height * 0.03f);

            hideShowButton = new Rect(
                Screen.width / 2 + width / 2 + buttonWidth / 3,
                Screen.height * 0.004f,
                buttonWidth,
                buttonHeight
            );

            width = (int)(Screen.width * 0.4f);
            var xPos = (int)(Screen.width / 2.0f - width / 2.0f);
            var yPos = (int)(Screen.height * 0.307f);
            height = (int)(Screen.height * 0.022f);

            CommandTextRect = new Rect(xPos, yPos, width, height);

            width = (int)(Screen.width * 0.035f);
            yPos += (int)(Screen.height * 0.03f);
            SendCommandButton = new Rect(xPos, yPos, width, height);
        }
    }
}
