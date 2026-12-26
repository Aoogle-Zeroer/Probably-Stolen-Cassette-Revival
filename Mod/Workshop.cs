namespace PowerOfMusic
{
    internal static class Workshop
    {
        private const string Id = "power_of_music";
        private const string Energy = "power_source_item_energy";
        private static GameSlotInventory locked;
        internal static int ActiveTrack { get; private set; }
        internal static int Day => StoreStation.Instance.dayCounter;
        internal static string Get(string key) => ModHelper.GetModData(Id, "workshop.v1." + key, "");
        internal static void Put(string key, object value) => ModHelper.SetModData(Id, "workshop.v1." + key, value.ToString());
        internal static int Number(string key) => int.TryParse(Get(key), out int n) ? n : -1;
        private static string Text(string key) => ModHelper.GetLocalized(Id, Id + "_" + key);

        internal static GameSlotInventory Slot(int index)
        {
            var player = EmporiumEntry.Instance?.cassettePlayer;
            if (!(player?.contentWindow?.childElement is MachineryPanelRow row) ||
                row.GetPanel(index + 2)?.role != Id + (index == 2 ? "_tape" : "_cell")) return null;
            return row.GetStorage(index) as GameSlotInventory;
        }

        internal static string Blocked(string id, int day)
        {
            int track = Selection.Track(id);
            if (day < Number("next" + track)) return "cooling";

            if (track == 10)
            {
                if (day < 7 || day % 7 != 0) return "supply";
                var owned = CassetteHelper.GetOwnedCassetteIds();
                string suffix = id.Substring("cassette10".Length);
                int i = 1;
                while (i <= 14 && owned.Contains("cassette" + i + suffix)) i++;
                if (i > 14) return "complete";
            }
            var cell = Slot(3)?.childItem;
            if (!Selection.Eligible(cell, false)) return "missing";
            return cell.ReadTagInt(Energy) < Selection.TapeCosts[id] ? "low" : "";
        }

        internal static int Grade(int track, bool night = false)
        {
            if (!ModEntry.Enabled || !PlayerStore.HasInstance || PlayerStore.Instance.IsLoadingSave) return -1;
            if (night)
            {
                if (PlayerStore.Instance.storeState != PlayerStore.StoreState.CLOSED) return -1;
            }
            else if (locked == null || PlayerStore.Instance.storeState != PlayerStore.StoreState.OPEN) return -1;
            if (Number("paid") != Day) return -1;
            string id = Get("track");
            if (!Selection.Accepts(id, true) || Selection.Track(id) != track) return -1;
            return id.EndsWith("d") ? 0 : id.EndsWith("l") ? 1 : 2;
        }

        // Only one track runs per day. Keys are reused and reset on activation.
        internal static int Uses(string key) => Number(key + ".day") == Day ? System.Math.Max(0, Number(key)) : 0;
        internal static void Count(string key)
        {
            Put(key, Uses(key) + 1);
            Put(key + ".day", Day);
        }

        public static void Open()
        {
            if (!PlayerStore.HasInstance || PlayerStore.Instance.IsLoadingSave ||
                PlayerStore.Instance.storeState != PlayerStore.StoreState.OPEN || Number("attempt") == Day) return;
            Release();
            Put("attempt", Day);
            var slot = Slot(2);
            var tape = slot?.childItem;
            if (!Selection.Eligible(tape, true) || Blocked(tape.identifier, Day) != "") return;
            var cell = Slot(3).childItem;
            string id = tape.identifier;
            if (Selection.Track(id) == 12)
            {
                int joined = Showcase.Confirmed(tape);
                Put("showcaseDay", Day);
                Put("showcaseUid", tape.GetUniqueID());
                Put("joined", joined);
                if (joined == 0) return;
            }
            int cost = Selection.TapeCosts[id];
            int before = cell.ReadTagInt(Energy);
            int uid = tape.GetUniqueID();
            if (before < cost || PowerHelper.TryRemoveEnergy(cell, cost, false) != cost ||
                cell.ReadTagInt(Energy) != before - cost) return;

            if (id == "cassette9d") Put("soldIds", "");
            if (Selection.Track(id) == 5) Put("lastBuyer", "");
            Put("track", id);
            Put("uid", uid);
            Put("paid", Day);
            Put("next" + Selection.Track(id), Day + 1 + Selection.Cooldown(id));
            Lock(slot);
            cell.Validate();
        }

        private static void Lock(GameSlotInventory slot)
        {
            ActiveTrack = Selection.Track(slot.childItem.identifier);
            locked = slot;
            slot.LockInv();
        }

        public static void Release()
        {
            locked?.UnlockInv();
            locked = null;
            ActiveTrack = 0;
        }

        public static void Restore()
        {
            Release();
            if (!PlayerStore.HasInstance || EmporiumEntry.Instance == null ||
                PlayerStore.Instance.storeState != PlayerStore.StoreState.OPEN || Number("paid") != Day) return;
            var slot = Slot(2);
            var tape = slot?.childItem;
            if (tape != null && tape.identifier == Get("track") && tape.uniqueId > 0 && tape.uniqueId == Number("uid"))
                Lock(slot);
        }

        public static void Describe(RichTextBuilder builder, GameItem item)
        {
            string id = item.identifier;
            builder.AddLine(Text("cooldown_" + Selection.Cooldown(id)));
            if (!PlayerStore.HasInstance || EmporiumEntry.Instance == null) return;
            var state = PlayerStore.Instance.storeState;
            int day = Day;
            int track = Selection.Track(id);
            int next = Number("next" + track);

            if (next > day) builder.AddLine(string.Format(Text("ready"), next));
            if (track == 12 && Number("showcaseDay") == day && Number("showcaseUid") == item.uniqueId)
            {
                int joined = Number("joined");
                builder.AddLine(joined > 0 ? string.Format(Text("joined"), joined) : Text("no_customer"));
            }
            if (locked?.childItem == item)
            {
                builder.AddLine(Text("active"));
                return;
            }
            if (state == PlayerStore.StoreState.CLOSED && Number("paid") == day && Get("track") == id &&
                Number("uid") == item.uniqueId && (track == 6 || track == 11 || track == 14))
                builder.AddLine(Text("night"));
            if (Slot(2)?.childItem != item) return;
            if (track == 12) builder.AddLine(Text("pending"));
            int target = state == PlayerStore.StoreState.MORNING && Number("attempt") != day ? day : day + 1;
            string reason = Blocked(id, target);
            if (reason != "") builder.AddLine(Text(reason));
            else
            {
                int balance = Slot(3).childItem.ReadTagInt(Energy);
                builder.AddLine(string.Format(Text("reserved"), target, balance, balance - Selection.TapeCosts[id]));
            }
        }
    }
}
