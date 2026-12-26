using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace PowerOfMusic
{
    internal static class Showcase
    {
        private static GameItem candidate;
        private static StoreClientManager manager;
        private static readonly List<StoreClient> added = new List<StoreClient>();
        private static string sign;
        private static bool rolling;

        internal static void Reset()
        {
            manager = null;
            candidate = null;
            sign = null;
            rolling = false;
            added.Clear();
        }

        internal static int Confirmed(GameItem tape) =>
            candidate == tape && manager != null ? added.Count(c => manager.clientStack.Contains(c)) : 0;

        // Only the actual morning generation, never forecasts or refreshes.
        [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.OnShutterOpened))]
        internal static class Begin
        {
            internal static void Prefix(PlayerStore __instance)
            {
                Reset();
                if (!ModEntry.Enabled || __instance.IsLoadingSave || __instance.storeState != PlayerStore.StoreState.MORNING ||
                    Workshop.Number("attempt") == Workshop.Day) return;
                var tape = Workshop.Slot(2)?.childItem;
                if (!Selection.Eligible(tape, true) || Selection.Track(tape.identifier) != 12 ||
                    Workshop.Blocked(tape.identifier, Workshop.Day) != "") return;
                candidate = tape;
                manager = __instance.storeClientManager;
            }
        }

        [HarmonyPatch(typeof(StoreClientManager), nameof(StoreClientManager.HandleShowcaseClient))]
        internal static class Extra
        {
            internal static void Postfix(StoreClientManager __instance)
            {
                if (manager != __instance || candidate.identifier == "cassette12d" || added.Count != 0) return;
                var store = PlayerStore.Instance;
                if ((!store.skipIntro && Workshop.Day == 1) || store.GetCurrentStoreAttractiveness() < 100) return;
                var displayed = EmporiumEntry.Instance.showcaseElement.childItems;
                var sorted = store.GetTypesByValue(displayed, TypeHelper.MAJOR_TYPES_LIST);
                var used = new HashSet<string>(manager.clientStack.Select(c => c?.attractedType));
                int limit = candidate.identifier == "cassette12l" ? 1 : 2;
                foreach (var pair in sorted.Skip(store.GetShowcaseTypeVisitorCount()))
                {
                    if (pair.Value <= 0 || !used.Add(pair.Key)) continue;
                    string id = ShowcaseHelper.CreateClientByStockType(pair.Key);
                    if (string.IsNullOrEmpty(id) || manager.clientStack.Any(c => c?.identifier == id)) continue;
                    var client = StoreClientListDict.CreateStoreClient(id);
                    if (!Effects.Vanilla(client) || StoreClientManager.IsClientBlockedByPopCulture(client)) continue;
                    client.attractedType = pair.Key;
                    manager.AddClient(client);
                    if (manager.clientStack.Contains(client)) added.Add(client);
                    if (added.Count == limit) break;
                }
            }
        }

        [HarmonyPatch(typeof(StoreClientManager), nameof(StoreClientManager.HandleNormalClient))]
        internal static class Normal
        {
            internal static void Prefix(StoreClientManager __instance) =>
                rolling = manager == __instance && candidate.identifier == "cassette12d" && sign == null;
            internal static void Finalizer() => rolling = false;
        }

        [HarmonyPatch(typeof(ShowcaseHelper), nameof(ShowcaseHelper.GetDisplayCasePrediction))]
        internal static class Prediction
        {
            internal static void Postfix(List<(string, int, string)> __result)
            {
                if (!rolling || sign != null) return;
                for (int i = 0; i < __result.Count; i++)
                {
                    var (id, chance, source) = __result[i];
                    if (chance != 75 || string.IsNullOrEmpty(id)) continue;
                    if (source != "sign_water" && source != "sign_food" && source != "sign_material" &&
                        source != "sign_medical" && source != "sign_household") continue;
                    sign = source;
                    __result[i] = (id, 100, source);
                    break;
                }
            }
        }

        [HarmonyPatch(typeof(StoreClientManager), nameof(StoreClientManager.AddClient))]
        internal static class Enqueued
        {
            internal static void Postfix(StoreClientManager __instance, StoreClient storeClient)
            {
                if (rolling && manager == __instance && sign != null && storeClient?.attractedItemId == sign &&
                    Effects.Vanilla(storeClient) && added.Count == 0 &&
                    manager.clientStack.Contains(storeClient)) added.Add(storeClient);
            }
        }
    }
}
