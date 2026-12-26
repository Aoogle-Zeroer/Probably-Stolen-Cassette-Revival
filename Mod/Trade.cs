using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace PowerOfMusic
{
    internal static class Trade
    {
        // Freeze the tier for the entire confirmation, including multi-item orders.
        private sealed class Order
        {
            internal bool buy, counted, bulk;
            internal int index;
        }
        private static Order batch;
        private static bool wholesale, pricingWholesale;
        private static int wholesaleRate;
        private static int Track => Workshop.ActiveTrack;

        private static bool Eligible(StoreClient client, bool buy, GameItem item = null)
        {
            // Hat Mita keeps the vanilla food buyer. Her affection bonus is already in the market price.
            if (!Effects.Vanilla(client))
                return !buy && client?.identifier == "expeditionSupplier" && client.spriteName == "hat_mita:customer" &&
                    (client.clientIntent == StoreClient.ClientIntent.BUY || client.clientIntent == StoreClient.ClientIntent.SELLNBUY) &&
                    item != null && item.IsGameItemType("FOOD");
            return client.clientIntent == StoreClient.ClientIntent.SELLNBUY ||
                client.clientIntent == (buy ? StoreClient.ClientIntent.SELL : StoreClient.ClientIntent.BUY);
        }

        private static bool Bulk(List<GameItem> items) =>
            items.Where(i => !GeneralHelper.IsItemOwned(i) && Effects.Ordinary(i))
                .Select(i => i.identifier).Distinct().Take(3).Count() == 3;

        private static int Index(bool buy) => batch != null && batch.buy == buy ? batch.index :
            Workshop.Uses(buy ? "purchase" : "sale");

        internal static int PurchaseRate(int track, int grade, int index, bool isWholesale, bool bulk)
        {
            switch (track)
            {
                case 2:
                    if (index > grade) return 0;
                    return grade == 0 ? 25 : grade == 1 && index == 0 ? 20 : 15;
                case 3: return grade == 0 ? 20 : grade == 1 ? 15 : 12;
                case 8:
                    if (grade == 0) return bulk && !isWholesale ? 12 : 0;
                    if (!isWholesale) return 0;
                    return grade == 1 ? 20 : index == 0 ? 25 : 15;
                case 9: return grade == 0 ? 6 : grade == 1 ? 9 : 10;
                default: return 0;
            }
        }

        internal static int SaleRate(int track, int grade, GameItem item, int index)
        {
            switch (track)
            {
                case 3: return grade == 0 ? -15 : grade == 1 ? -5 : -1;
                case 4:
                    if (item.IsGameItemType("JUNK")) return grade == 0 ? 25 : grade == 1 ? 35 : index == 0 ? 45 : 25;
                    return grade == 0 && item.IsGameItemType("BASIC_MATERIAL") ? 10 : 0;
                case 5:
                    if (index < 2) return 0;
                    return grade == 0 ? (index == 2 ? 24 : 0) : grade == 1 ? (index <= 3 ? 18 : 0) : 12;
                case 9: return grade == 0 ? 4 : 0;
                case 13:
                    if (grade == 0) return Selection.Accepts(item.identifier, true) ? 30 : 0;
                    if (!item.IsGameItemType("LUXURY_ITEM")) return 0;
                    return grade == 1 ? 20 : index == 0 ? 30 : 10;
                default: return 0;
            }
        }

        internal static long Scale(long price, int percent) => price <= 0 || price > int.MaxValue ? price :
            Math.Max(1L, Math.Min(int.MaxValue, (price * (100 + percent) + 50) / 100));

        private static int BuyerNumber(StoreClient client) =>
            Workshop.Uses("buyers") + (Workshop.Get("lastBuyer") == client.identifier ? 0 : 1);

        // Display only. Adding this feature to the item would double the bonus.
        [HarmonyPatch(typeof(NegociationUIManager), "AddFeatureSection")]
        internal static class Detail
        {
            internal static GameItem current;
            internal static int percent;

            internal static void Postfix(GameItem item, ItemFeature.ValueStage stage,
                List<(string, List<ItemFeature>)> sections)
            {
                if (stage != ItemFeature.ValueStage.Final || Track == 0) return;
                current = item;
                percent = 0;
                try
                {
                    item.GetNegociatedValue();
                    if (percent == 0) return;
                    string label = ModHelper.GetLocalized("power_of_music", "power_of_music_tape");
                    var feature = new ItemFeature {
                        identifier = "power_of_music:trade", category = "power_of_music:trade",
                        featureType = ItemFeature.FeatureType.Special, isExposable = false
                    };
                    feature.SetValueStage(ItemFeature.ValueStage.Final);
                    feature.SetPublicDisplay(label);
                    feature.SetActualDisplay(label);
                    feature.SetPreExposedValueMod(percent);
                    feature.SetValueModifier(percent);
                    string title = ModHelper.GetLocalized("power_of_music", "power_of_music_title");
                    sections.Add((title, new List<ItemFeature> { feature }));
                }
                finally { current = null; }
            }
        }

        [HarmonyPatch(typeof(GameItem), nameof(GameItem.GetNegociatedValue))]
        internal static class Quote
        {
            internal static void Postfix(GameItem __instance, ref long __result)
            {
                int track = Track;
                if (track == 0 || __result <= 0 || pricingWholesale || wholesale ||
                    __instance.parentInventory != EmporiumEntry.Instance?.backInvinvElement ||
                    __instance.parentInventory == null || !Effects.Ordinary(__instance)) return;
                var client = Effects.Client;
                bool buy = !GeneralHelper.IsItemOwned(__instance);
                if (!Eligible(client, buy, __instance)) return;
                int grade = Workshop.Grade(track);
                if (grade < 0 || (track == 9 && grade == 0 && __instance.uniqueId > 0 &&
                    Workshop.Get("soldIds").Contains("|" + __instance.uniqueId + "|"))) return;
                int rate;
                if (buy)
                {
                    bool bulk = track == 8 && grade == 0 && !client.isMultiBuyDisabled &&
                        (batch?.bulk ?? Bulk(EmporiumEntry.Instance.GetBackInvItems()));
                    rate = -PurchaseRate(track, grade, Index(true), false, bulk);
                    __result = Scale(__result, rate);
                }
                else
                {
                    int index = track == 5 ? BuyerNumber(client) : Index(false);
                    rate = SaleRate(track, grade, __instance, index);
                    long price = Scale(__result, rate);
                    if (rate > 0 && client.useClientBudget)
                        price = Math.Max(__result, Math.Min(price, client.GetBudget()));
                    __result = price;
                }
                if (Detail.current == __instance) Detail.percent = rate;
            }
        }

        [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.BuyItemFromTable))]
        internal static class BuyOne
        {
            internal static void Prefix()
            {
                if (Track == 8) batch = new Order { buy = true };
            }
            internal static void Finalizer() => batch = null;
        }

        [HarmonyPatch(typeof(NegociationUIManager), nameof(NegociationUIManager.BuyMultipleItem))]
        internal static class BuyMany
        {
            internal static void Prefix(List<GameItem> items)
            {
                if (Track == 2 || Track == 8) batch = new Order { buy = true, index = Workshop.Uses("purchase"), bulk = Track == 8 && Bulk(items) };
            }
            internal static void Finalizer() => batch = null;
        }

        [HarmonyPatch(typeof(NegociationUIManager), nameof(NegociationUIManager.SellMultiple))]
        internal static class SellMany
        {
            internal static void Prefix()
            {
                if (Track == 4 || Track == 13) batch = new Order { index = Workshop.Uses("sale") };
            }
            internal static void Finalizer() => batch = null;
        }

        [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.GetWholesalePrice))]
        internal static class WholesalePrice
        {
            internal static void Prefix() => pricingWholesale = true;
            internal static void Postfix(ref int __result)
            {
                if (__result <= 0 || Track == 0 || !Eligible(Effects.Client, true) ||
                    EmporiumEntry.Instance.GetAllNonOwnedItem().Any(i => !Effects.Ordinary(i))) return;
                int grade = Workshop.Grade(Track);
                if (grade < 0 || (Track == 9 && grade == 0 && EmporiumEntry.Instance.GetAllNonOwnedItem()
                    .Any(i => i.uniqueId > 0 && Workshop.Get("soldIds").Contains("|" + i.uniqueId + "|")))) return;
                int rate = PurchaseRate(Track, grade, Index(true), true, false);
                if (wholesale) wholesaleRate = rate;
                __result = (int)Scale(__result, -rate);
            }
            internal static void Finalizer() => pricingWholesale = false;
        }

        [HarmonyPatch(typeof(NegociationUIManager), nameof(NegociationUIManager.OnWholesaleClick))]
        internal static class Wholesale
        {
            internal static void Prefix()
            {
                if (Track == 0 || !Eligible(Effects.Client, true)) return;
                wholesale = true;
                batch = new Order { buy = true, index = Workshop.Uses("purchase") };
            }
            internal static void Finalizer() { wholesale = false; wholesaleRate = 0; batch = null; }
        }

        private static void Record(bool buy)
        {
            if (batch?.counted == true) return;
            Workshop.Count(buy ? "purchase" : "sale");
            if (batch != null) batch.counted = true;
        }

        [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.OnItemBought))]
        internal static class Bought
        {
            internal static void Prefix(ref int cost)
            {
                if (wholesale && wholesaleRate != 0) cost = (int)Scale(cost, -wholesaleRate);
            }

            internal static void Postfix(GameItem gameItem, int cost)
            {
                if (cost <= 0 || (wholesale && wholesaleRate == 0) || (Track != 2 && !(Track == 8 && wholesale)) ||
                    !GeneralHelper.IsItemOwned(gameItem) || !Effects.Ordinary(gameItem) || !Eligible(Effects.Client, true)) return;
                Record(true);
            }
        }

        [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.SellItem))]
        internal static class Sold
        {
            internal static void Prefix(GameItem item, out bool __state)
            {
                __state = false;
                int track = Track;
                if ((track != 4 && track != 5 && track != 9 && track != 13) || !Effects.Ordinary(item) ||
                    !GeneralHelper.IsItemOwned(item) || !Eligible(Effects.Client, false, item)) return;
                __state = (track == 5 || SaleRate(track, Workshop.Grade(track), item, 0) != 0) &&
                    item.GetNegociatedValue() > 0 && (!Effects.Client.useClientBudget || Effects.Client.GetBudget() > 0);
            }

            internal static void Postfix(GameItem item, bool __state)
            {
                if (!__state || GeneralHelper.IsItemOwned(item)) return;
                if (Track == 9)
                {
                    string token = "|" + item.GetUniqueID() + "|";
                    string sold = Workshop.Get("soldIds");
                    if (!sold.Contains(token)) Workshop.Put("soldIds", sold + token);
                }
                else if (Track == 5)
                {
                    var client = Effects.Client;
                    if (client != null && Workshop.Get("lastBuyer") != client.identifier)
                    {
                        Workshop.Count("buyers");
                        Workshop.Put("lastBuyer", client.identifier);
                    }
                }
                else Record(false);
            }
        }

        [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.GetNextClient))]
        internal static class NextBuyer
        {
            internal static void Prefix()
            {
                if (Track == 5) Workshop.Put("lastBuyer", "");
            }
        }
    }
}
