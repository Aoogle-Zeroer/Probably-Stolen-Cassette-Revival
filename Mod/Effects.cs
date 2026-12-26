using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace PowerOfMusic
{
    internal static class Effects
    {
        internal static StoreClient Client => PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
        internal static bool Vanilla(StoreClient client) => client != null &&
            string.IsNullOrEmpty(client.sourceModId) && !(client.spriteName?.Contains(":") ?? false) &&
            !(client.identifier?.StartsWith("dsp_items_") ?? false);

        internal static bool Ordinary(GameItem item) => item != null && !item.IsTag("MOD_ID_TAG") &&
            !item.identifier.StartsWith("dsp_items_") && !item.identifier.Contains(":");

        // Replace only the original walk-out branch. The game's own stay check short-circuits first.
        [HarmonyPatch]
        internal static class Bargain
        {
            static IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(BargainUIManager), "OfferMarkup");
                yield return AccessTools.Method(typeof(BargainUIManager), "DemandBuyingDiscount");
            }

            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var field = AccessTools.Field(typeof(StoreClient), "staysAfterFailedBargain");
                foreach (var instruction in instructions)
                {
                    if (instruction.LoadsField(field))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = AccessTools.Method(typeof(Bargain), nameof(Stay));
                    }
                    yield return instruction;
                }
            }

            internal static bool Stay(StoreClient client)
            {
                if (client.staysAfterFailedBargain) return true;
                int grade = Workshop.Grade(1);
                if (grade < 0 || !Vanilla(client) || client.isAug ||
                    (grade < 2 && Workshop.Uses("stay") >= grade + 1)) return false;
                Workshop.Count("stay");
                return true;
            }
        }

        [HarmonyPatch(typeof(InspectableHelper), nameof(InspectableHelper.OnConfrontSuccess))]
        internal static class Confront
        {
            internal static bool eligible;
            internal static void Prefix(GameItem gameItem) =>
                eligible = Workshop.ActiveTrack == 7 && Ordinary(gameItem) && !gameItem.IsTag("ALREADY_CONFRONTED_TAG");
            internal static void Finalizer() => eligible = false;
        }

        [HarmonyPatch(typeof(ItemFeatureList), nameof(ItemFeatureList.ConfrontSucessDiscount))]
        internal static class Inspection
        {
            internal static void Postfix(ItemFeature __result)
            {
                int grade = Workshop.Grade(7);
                if (!Confront.eligible || grade < 0 || !Vanilla(Client)) return;
                int extra = grade == 2 && Workshop.Uses("correct") == 0 ? 25 : grade == 1 ? 15 : 10;
                __result.SetPreExposedValueMod(-15 - extra);
                Workshop.Count("correct");
            }
        }

        [HarmonyPatch(typeof(InspectionUIManager), nameof(InspectionUIManager.OnConfrontFailed))]
        internal static class Mistake
        {
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var mod = AccessTools.Method(typeof(StoreReputation), "ModReputation",
                    new[] { typeof(string), typeof(int), typeof(bool) });
                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(mod)) instruction.operand = AccessTools.Method(typeof(Mistake), nameof(Penalty));
                    yield return instruction;
                }
            }

            internal static void Penalty(string faction, int amount, bool notify)
            {
                if (amount == -2 && Workshop.Grade(7) == 0 && Vanilla(Client) && Workshop.Uses("wrong") == 0)
                    Workshop.Count("wrong");
                else StoreReputation.ModReputation(faction, amount, notify);
            }
        }

        [HarmonyPatch(typeof(DumpingGroundLocation), nameof(DumpingGroundLocation.Arrive))]
        internal static class Arrive
        {
            internal static void Prefix()
            {
                if (Workshop.Grade(6, true) >= 0) Workshop.Count("visit");
            }
        }

        [HarmonyPatch(typeof(DumpingGroundLocation), nameof(DumpingGroundLocation.Leave))]
        internal static class Depart
        {
            internal static void Postfix()
            {
                if (Workshop.Grade(6, true) >= 0 && Workshop.Uses("visit") == 1) Workshop.Count("visit");
            }
        }

        [HarmonyPatch(typeof(ScavHelper), nameof(ScavHelper.GetMaxScavAttempts))]
        internal static class Scavenge
        {
            internal static void Postfix(ref int __result)
            {
                int grade = Workshop.Grade(6, true);
                if (grade >= 0 && __result > 0 && Workshop.Uses("visit") == 1) __result += 2 + grade;
            }
        }

        [HarmonyPatch(typeof(MachineProgressHelper), nameof(MachineProgressHelper.ContinueProgressTypeMachine))]
        internal static class Progress
        {
            private const string Key = "MACHINE_PROGRESS_CURRENT_TAG";
            internal static void Prefix(GameItem machine, out int __state) =>
                __state = Workshop.Grade(11, true) >= 0 && Ordinary(machine) ? machine.ReadTagInt(Key) : -1;

            internal static void Postfix(GameItem machine, int __state)
            {
                if (__state < 0) return;
                int delta = machine.ReadTagInt(Key) - __state;
                if (delta <= 0) return;
                string token = "|" + machine.GetUniqueID() + "|";
                string seen = Workshop.Number("machinesDay") == Workshop.Day ? Workshop.Get("machines") : "";
                if (seen.Contains(token)) return;
                int bonus = delta * (2 + Workshop.Grade(11, true)) / 4;
                Workshop.Put("machinesDay", Workshop.Day);
                Workshop.Put("machines", seen + token);
                machine.ModifyTag(Key, value => value.SetInt(value.GetInt() + bonus));
            }
        }

        [HarmonyPatch(typeof(RecyclerHelper), nameof(RecyclerHelper.GetItemsPerNight))]
        internal static class Recycle
        {
            internal static void Postfix(GameItem machine, ref int __result)
            {
                int grade = Workshop.Grade(14, true);
                if (grade >= 0 && Ordinary(machine) && RecyclerHelper.IsRecycler(machine)) __result += 2 + grade;
            }
        }

        [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.PlaceSupplierInventory))]
        internal static class Supply
        {
            internal static int grade = -1;
            internal static void Prefix() => grade = Workshop.ActiveTrack == 10 && Vanilla(Client) ? Workshop.Grade(10) : -1;
            internal static void Finalizer() => grade = -1;
        }

        [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.AddDirectSellingItemToTable),
            new[] {typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(int)})]
        internal static class Restock
        {
            internal static void Prefix(ref string identifier)
            {
                int grade = Supply.grade;
                if (grade < 0 || !Selection.Accepts(identifier, true) || !identifier.EndsWith("d")) return;
                Supply.grade = -1;
                string pick = Workshop.Get("pick");
                if (Workshop.Number("pickDay") != Workshop.Day)
                {
                    var owned = CassetteHelper.GetOwnedCassetteIds();
                    var choices = new List<string>();
                    var fallback = new List<string>();
                    for (int i = 1; i <= 14; i++)
                    {
                        string root = "cassette" + i;
                        string target = root + (grade == 0 ? "d" : grade == 1 ? "l" : "");
                        if (owned.Contains(target)) continue;
                        bool known = owned.Contains(root) || owned.Contains(root + "d") || owned.Contains(root + "l");
                        (known == (grade != 0) ? choices : fallback).Add(target);
                    }
                    if (choices.Count == 0) choices = fallback;
                    if (choices.Count == 0) return;
                    pick = choices[RNG.GetRandomInt(0, choices.Count - 1)];
                    Workshop.Put("pick", pick);
                    Workshop.Put("pickDay", Workshop.Day);
                }
                if (Selection.Accepts(pick, true)) identifier = pick;
            }
        }
    }
}
