using System.Collections.Generic;
using Newtonsoft.Json;

namespace TSB_Archipelago.Archipelago
{
    public class ArchipelagoData
    {
        public string Uri;
        public string SlotName;
        public string Password;
        public int Index;

        public List<long> CheckedLocations;

        public string Seed { get; private set; }

        private Dictionary<string, object> slotData;

        public bool NeedSlotData
        {
            get { return slotData == null; }
        }

        public ArchipelagoData()
        {
            Uri = "archipelago.gg";
            SlotName = "Player";
            Password = string.Empty;

            CheckedLocations = new List<long>();
        }

        public ArchipelagoData(string uri, string slotName, string password)
        {
            Uri = uri;
            SlotName = slotName;
            Password = password;

            CheckedLocations = new List<long>();
        }

        public void SetupSession(Dictionary<string, object> roomSlotData, string roomSeed)
        {
            slotData = roomSlotData;
            Seed = roomSeed;
        }

        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
    }
}
