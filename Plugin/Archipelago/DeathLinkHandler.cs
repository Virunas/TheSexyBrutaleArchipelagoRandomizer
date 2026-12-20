using System;
using System.Collections.Generic;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using BepInEx;

namespace TSB_Archipelago.Archipelago
{
    public class DeathLinkHandler
    {
        private static bool deathLinkEnabled;
        private string slotName;

        private readonly DeathLinkService service;

        private readonly Queue<DeathLink> deathLinks = new Queue<DeathLink>();

        public DeathLinkHandler(
            DeathLinkService deathLinkService,
            string name,
            bool enableDeathLink = false
        )
        {
            service = deathLinkService;

            service.OnDeathLinkReceived += DeathLinkReceived;

            slotName = name;

            deathLinkEnabled = enableDeathLink;

            if (deathLinkEnabled)
            {
                service.EnableDeathLink();
            }
        }

        public void ToggleDeathLink()
        {
            deathLinkEnabled = !deathLinkEnabled;

            if (deathLinkEnabled)
            {
                service.EnableDeathLink();
            }
            else
            {
                service.DisableDeathLink();
            }
        }

        private void DeathLinkReceived(DeathLink deathLink)
        {
            deathLinks.Enqueue(deathLink);

            Plugin.BepinLogger.LogDebug(
                deathLink.Cause.IsNullOrWhiteSpace()
                    ? "Received Death Link from: " + deathLink.Source
                    : deathLink.Cause
            );
        }

        public void KillPlayer()
        {
            try
            {
                if (deathLinks.Count < 1)
                    return;

                DeathLink deathLink = deathLinks.Dequeue();

                string cause = deathLink.Cause.IsNullOrWhiteSpace()
                    ? GetDeathLinkCause(deathLink)
                    : deathLink.Cause;

                // TODO: kill the player.
                Plugin.BepinLogger.LogMessage(cause);
            }
            catch (Exception e)
            {
                Plugin.BepinLogger.LogError(e);
            }
        }

        private string GetDeathLinkCause(DeathLink deathLink)
        {
            return "Received death from " + deathLink.Source;
        }

        public void SendDeathLink()
        {
            try
            {
                if (!deathLinkEnabled)
                    return;

                Plugin.BepinLogger.LogMessage("sharing your death...");

                DeathLink linkToSend = new DeathLink(slotName);

                service.SendDeathLink(linkToSend);
            }
            catch (Exception e)
            {
                Plugin.BepinLogger.LogError(e);
            }
        }
    }
}
