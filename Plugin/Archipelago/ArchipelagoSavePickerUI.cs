using System.Collections.Generic;
using TSB_Archipelago.Utils;
using UnityEngine;

namespace TSB_Archipelago.Archipelago
{
    /// <summary>
    /// A small standalone launcher UI. It does not use SaveFileDescriptor or the vanilla slot picker.
    /// </summary>
    public class ArchipelagoSavePickerUI : MonoBehaviour
    {
        private bool creatingProfile;
        private Vector2 profileScroll;
        private string pendingDeleteProfileId;
        private string profileName = "";
        private string serverUri = "archipelago.gg";
        private string slotName = "Player";
        private string password = "";

        private void OnGUI()
        {
            if (!Plugin.ShowConnectionPanel)
                return;

            float width = 520f;
            float height = 420f;
            float left = (Screen.width - width) / 2f;
            float top = (Screen.height - height) / 2f;
            GUI.Box(new Rect(left, top, width, height), "Archipelago saves");
            if (!string.IsNullOrEmpty(pendingDeleteProfileId))
            {
                DrawDeleteConfirmation();

                return;
            }
            if (creatingProfile)
                DrawCreateProfile(left, top, width);
            else
                DrawProfileList(left, top, width, height);
        }

        private void DrawProfileList(float left, float top, float width, float height)
        {
            GUI.Label(
                new Rect(left + 18f, top + 34f, width - 36f, 22f),
                "Choose an AP save, or create a new one."
            );

            if (GUI.Button(new Rect(left + 18f, top + 64f, 180f, 30f), "New AP save"))
                creatingProfile = true;

            List<ArchipelagoSaveProfile> profiles = ArchipelagoSaveStore.GetProfiles();
            Rect viewport = new Rect(left + 18f, top + 104f, width - 36f, height - 122f);
            float contentHeight = profiles.Count == 0 ? 60f : profiles.Count * 54f;
            Rect content = new Rect(0f, 0f, viewport.width - 20f, contentHeight);
            profileScroll = GUI.BeginScrollView(viewport, profileScroll, content);

            if (profiles.Count == 0)
            {
                GUI.Label(
                    new Rect(8f, 8f, content.width - 16f, 28f),
                    "No AP saves yet. Select New AP save to connect a slot."
                );
            }

            for (int i = 0; i < profiles.Count; i++)
            {
                ArchipelagoSaveProfile profile = profiles[i];
                float y = i * 54f;
                string label =
                    profile.DisplayName + "   |   " + profile.SlotName + "   |   " + profile.Uri;

                if (!string.IsNullOrEmpty(profile.Seed))
                    label += "   |   Seed " + profile.Seed;

                if (GUI.Button(new Rect(8f, y + 4f, content.width - 112f, 42f), label))
                    ConnectProfile(profile);

                GUI.enabled = !Plugin.ArchipelagoGameActive;

                if (GUI.Button(new Rect(content.width - 96f, y + 4f, 88f, 42f), "Delete"))
                    pendingDeleteProfileId = profile.Id;

                GUI.enabled = true;
            }

            GUI.EndScrollView();
        }

        private void DrawDeleteConfirmation()
        {
            ArchipelagoSaveProfile profile = ArchipelagoSaveStore.GetProfile(
                pendingDeleteProfileId
            );

            string name = profile == null ? "this profile" : "'" + profile.DisplayName + "'";

            float width = 420f;

            float left = (Screen.width - width) / 2f;

            float top = (Screen.height - 150f) / 2f;

            GUI.Box(new Rect(left, top, width, 150f), "Delete AP save?");

            GUI.Label(
                new Rect(left + 18f, top + 38f, width - 36f, 48f),
                "Delete " + name + " and its saved game data? This cannot be undone."
            );

            if (GUI.Button(new Rect(left + 18f, top + 100f, 170f, 30f), "Delete profile and save"))
            {
                try
                {
                    if (!ArchipelagoSaveStore.DeleteProfile(pendingDeleteProfileId))
                        ArchipelagoConsole.LogMessage(
                            "Could not delete the AP profile. Is it active?"
                        );
                }
                catch (System.Exception e)
                {
                    ArchipelagoConsole.LogMessage("Failed to delete AP profile: " + e.Message);
                }

                pendingDeleteProfileId = null;
            }

            if (GUI.Button(new Rect(left + 200f, top + 100f, 100f, 30f), "Cancel"))
                pendingDeleteProfileId = null;
        }

        private void DrawCreateProfile(float left, float top, float width)
        {
            GUI.Label(new Rect(left + 18f, top + 42f, 150f, 22f), "Save name:");
            GUI.Label(new Rect(left + 18f, top + 82f, 150f, 22f), "Server (host:port):");
            GUI.Label(new Rect(left + 18f, top + 122f, 150f, 22f), "AP slot name:");
            GUI.Label(new Rect(left + 18f, top + 162f, 150f, 22f), "Password:");

            profileName = GUI.TextField(new Rect(left + 178f, top + 42f, 300f, 26f), profileName);
            serverUri = GUI.TextField(new Rect(left + 178f, top + 82f, 300f, 26f), serverUri);
            slotName = GUI.TextField(new Rect(left + 178f, top + 122f, 300f, 26f), slotName);
            password = GUI.PasswordField(
                new Rect(left + 178f, top + 162f, 300f, 26f),
                password,
                '*'
            );

            GUI.Label(
                new Rect(left + 18f, top + 205f, width - 36f, 44f),
                "The server, slot, and password are saved with this profile. "
                    + "The game save is stored in a separate AP profile folder."
            );

            if (GUI.Button(new Rect(left + 18f, top + 270f, 140f, 32f), "Connect and create"))
            {
                if (!IsBlank(profileName) && !IsBlank(serverUri) && !IsBlank(slotName))
                {
                    ArchipelagoSaveProfile profile = ArchipelagoSaveStore.CreateProfile(
                        profileName,
                        serverUri,
                        slotName,
                        password
                    );
                    ConnectProfile(profile);
                }
                else
                {
                    ArchipelagoConsole.LogMessage("Enter a save name, server, and AP slot name.");
                }
            }

            if (GUI.Button(new Rect(left + 170f, top + 270f, 100f, 32f), "Back"))
                creatingProfile = false;
        }

        private static void ConnectProfile(ArchipelagoSaveProfile profile)
        {
            if (ArchipelagoClient.Authenticated)
                Plugin.Client.Disconnect();

            Plugin.ArchipelagoGameActive = false;

            ArchipelagoSaveStore.ActivateProfile(profile.Id);

            ArchipelagoClient.ServerData.Uri = profile.Uri;

            ArchipelagoClient.ServerData.SlotName = profile.SlotName;

            ArchipelagoClient.ServerData.Password = profile.Password;

            ArchipelagoConsole.LogMessage(
                "Connecting AP save '" + profile.DisplayName + "' as " + profile.SlotName + "..."
            );

            Plugin.Client.Connect();
        }

        private static bool IsBlank(string value)
        {
            return value == null || value.Trim().Length == 0;
        }
    }
}
