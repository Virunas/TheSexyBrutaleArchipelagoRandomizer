using System;
using System.Linq;
using System.Threading;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.Packets;
using TSB_Archipelago.Utils;

namespace TSB_Archipelago.Archipelago
{
    public class ArchipelagoClient
    {
        public const string APVersion = "0.6.7";

        private const string Game = "The Sexy Brutale";

        public static bool Authenticated;

        private bool attemptingConnection;

        public static ArchipelagoData ServerData = new ArchipelagoData();

        private DeathLinkHandler DeathLinkHandler;
        private ArchipelagoSession session;

        public event Action Connected;

        public void Connect()
        {
            if (Authenticated || attemptingConnection)
                return;

            attemptingConnection = true;

            try
            {
                session = ArchipelagoSessionFactory.CreateSession(ServerData.Uri);

                SetupSession();
            }
            catch (Exception e)
            {
                Plugin.BepinLogger.LogError(e);
                attemptingConnection = false;
                return;
            }

            TryConnect();
        }

        private void SetupSession()
        {
            session.MessageLog.OnMessageReceived += message =>
                ArchipelagoConsole.LogMessage(message.ToString());

            session.Items.ItemReceived += OnItemReceived;

            session.Socket.ErrorReceived += OnSessionErrorReceived;

            session.Socket.SocketClosed += OnSessionSocketClosed;
        }

        private void TryConnect()
        {
            try
            {
                ThreadPool.QueueUserWorkItem(_ =>
                    HandleConnectResult(
                        session.TryConnectAndLogin(
                            Game,
                            ServerData.SlotName,
                            ItemsHandlingFlags.NoItems,
                            new Version(APVersion),
                            password: ServerData.Password,
                            requestSlotData: ServerData.NeedSlotData
                        )
                    )
                );
            }
            catch (Exception e)
            {
                Plugin.BepinLogger.LogError(e);

                HandleConnectResult(new LoginFailure(e.ToString()));

                attemptingConnection = false;
            }
        }

        private void HandleConnectResult(LoginResult result)
        {
            if (result.Successful)
            {
                LoginSuccessful success = (LoginSuccessful)result;

                ServerData.SetupSession(success.SlotData, session.RoomState.Seed);

                Authenticated = true;

                DeathLinkHandler = new DeathLinkHandler(
                    session.CreateDeathLinkService(),
                    ServerData.SlotName
                );

                session.Locations.CompleteLocationChecks(ServerData.CheckedLocations.ToArray());

                string outText =
                    "Successfully connected to "
                    + ServerData.Uri
                    + " as "
                    + ServerData.SlotName
                    + "!";

                ArchipelagoConsole.LogMessage(outText);

                Action connectedHandler = Connected;

                if (connectedHandler != null)
                {
                    connectedHandler();
                }
            }
            else
            {
                LoginFailure failure = (LoginFailure)result;

                string outText =
                    "Failed to connect to " + ServerData.Uri + " as " + ServerData.SlotName + ".";

                outText = failure.Errors.Aggregate(
                    outText,
                    (current, error) => current + "\n    " + error
                );

                Plugin.BepinLogger.LogError(outText);

                Authenticated = false;

                Disconnect();

                ArchipelagoConsole.LogMessage(outText);
            }

            attemptingConnection = false;
        }

        public void Disconnect()
        {
            Plugin.BepinLogger.LogDebug("Disconnecting from Archipelago server...");

            Authenticated = false;
            attemptingConnection = false;

            try
            {
                if (session != null)
                {
                    session.Items.ItemReceived -= OnItemReceived;

                    session.Socket.ErrorReceived -= OnSessionErrorReceived;

                    session.Socket.SocketClosed -= OnSessionSocketClosed;

                    session.Socket.Disconnect();
                }
            }
            catch (Exception e)
            {
                Plugin.BepinLogger.LogError(e);
            }

            session = null;
            DeathLinkHandler = null;

            ArchipelagoConsole.LogMessage("Disconnected from Archipelago.");
        }

        public void SendMessage(string message)
        {
            if (session == null)
                return;

            session.Socket.SendPacketAsync(new SayPacket { Text = message });
        }

        private void OnItemReceived(ReceivedItemsHelper helper)
        {
            var receivedItem = helper.DequeueItem();

            if (helper.Index <= ServerData.Index)
                return;

            ServerData.Index++;

            // TODO: give received item.
        }

        private void OnSessionErrorReceived(Exception e, string message)
        {
            Plugin.BepinLogger.LogError(e);
            ArchipelagoConsole.LogMessage(message);
        }

        private void OnSessionSocketClosed(string reason)
        {
            Plugin.BepinLogger.LogError("Connection to Archipelago lost: " + reason);

            Disconnect();

            Plugin.RunOnMainThread(
                delegate
                {
                    Plugin.ShowConnectionPanel = true;
                }
            );
        }
    }
}
