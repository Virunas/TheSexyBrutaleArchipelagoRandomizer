using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace TSB_Archipelago.Archipelago
{
    [Serializable]
    public class ArchipelagoSaveProfile
    {
        public string Id;
        public string DisplayName;
        public string Uri;
        public string SlotName;
        public string Password;
        public string Seed;
        public string LastPlayedUtc;
    }

    /// <summary>
    /// Stores AP profile metadata separately from the game's serialized SaveFile.
    /// Each profile gets its own game save path, independent of the vanilla slots.
    /// </summary>
    public static class ArchipelagoSaveStore
    {
        private static string activeProfileId;

        private static string ProfilesRoot
        {
            get { return Path.Combine(Application.persistentDataPath, "ArchipelagoProfiles"); }
        }

        public static bool HasActiveProfile
        {
            get { return IsSafeId(activeProfileId); }
        }

        public static List<ArchipelagoSaveProfile> GetProfiles()
        {
            Directory.CreateDirectory(ProfilesRoot);
            List<ArchipelagoSaveProfile> profiles = new List<ArchipelagoSaveProfile>();

            foreach (string directory in Directory.GetDirectories(ProfilesRoot))
            {
                string profilePath = Path.Combine(directory, "profile.json");
                if (!File.Exists(profilePath))
                    continue;

                try
                {
                    ArchipelagoSaveProfile profile =
                        JsonConvert.DeserializeObject<ArchipelagoSaveProfile>(
                            File.ReadAllText(profilePath)
                        );

                    if (profile != null && IsSafeId(profile.Id))
                        profiles.Add(profile);
                }
                catch (Exception)
                {
                    // Ignore a damaged profile and keep the rest of the picker usable.
                }
            }

            return profiles;
        }

        public static ArchipelagoSaveProfile CreateProfile(
            string displayName,
            string uri,
            string slotName,
            string password
        )
        {
            ArchipelagoSaveProfile profile = new ArchipelagoSaveProfile();
            profile.Id = Guid.NewGuid().ToString("N");
            profile.DisplayName = displayName.Trim();
            profile.Uri = uri.Trim();
            profile.SlotName = slotName.Trim();
            profile.Password = password ?? string.Empty;
            profile.Seed = string.Empty;
            profile.LastPlayedUtc = DateTime.UtcNow.ToString("o");

            WriteProfile(profile);
            return profile;
        }

        public static void ActivateProfile(string profileId)
        {
            ArchipelagoSaveProfile profile = GetProfile(profileId);
            if (profile == null)
                throw new InvalidOperationException("Archipelago profile was not found.");

            activeProfileId = profile.Id;
            profile.LastPlayedUtc = DateTime.UtcNow.ToString("o");
            WriteProfile(profile);
        }

        public static ArchipelagoSaveProfile GetProfile(string profileId)
        {
            if (!IsSafeId(profileId))
                return null;

            foreach (ArchipelagoSaveProfile profile in GetProfiles())
            {
                if (profile.Id == profileId)
                    return profile;
            }

            return null;
        }

        public static void UpdateActiveSeed(string seed)
        {
            ArchipelagoSaveProfile profile = GetActiveProfile();
            if (profile == null)
                return;

            profile.Seed = seed ?? string.Empty;
            WriteProfile(profile);
        }

        public static ArchipelagoSaveProfile GetActiveProfile()
        {
            return HasActiveProfile ? GetProfile(activeProfileId) : null;
        }

        public static string GetActiveGameSavePath()
        {
            if (!HasActiveProfile)
                throw new InvalidOperationException("No Archipelago profile is active.");

            string directory = GetProfileDirectory(activeProfileId);
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, "GameSave.gd");
        }

        public static bool HasActiveGameSave
        {
            get { return HasActiveProfile && File.Exists(GetActiveGameSavePath()); }
        }

        public static void ClearActiveProfile()
        {
            activeProfileId = null;
        }

        public static bool DeleteProfile(string profileId)
        {
            if (!IsSafeId(profileId))
                return false;

            if (Plugin.ArchipelagoGameActive && profileId == activeProfileId)
                return false;

            string directory = GetProfileDirectory(profileId);

            if (!Directory.Exists(directory))
                return false;

            Directory.Delete(directory, true);

            if (profileId == activeProfileId)
                activeProfileId = null;

            return true;
        }

        private static void WriteProfile(ArchipelagoSaveProfile profile)
        {
            if (profile == null || !IsSafeId(profile.Id))
                throw new InvalidOperationException("Invalid Archipelago profile.");

            string directory = GetProfileDirectory(profile.Id);
            Directory.CreateDirectory(directory);
            string json = JsonConvert.SerializeObject(profile, Formatting.Indented);
            File.WriteAllText(Path.Combine(directory, "profile.json"), json);
        }

        private static string GetProfileDirectory(string profileId)
        {
            if (!IsSafeId(profileId))
                throw new InvalidOperationException("Invalid Archipelago profile ID.");

            return Path.Combine(ProfilesRoot, profileId);
        }

        private static bool IsSafeId(string profileId)
        {
            if (string.IsNullOrEmpty(profileId))
                return false;

            for (int i = 0; i < profileId.Length; i++)
            {
                char c = profileId[i];
                if (!char.IsLetterOrDigit(c) && c != '-')
                    return false;
            }

            return true;
        }
    }
}
