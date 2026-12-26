using HarmonyLib;

namespace PowerOfMusic
{
    public sealed class ModEntry : IMod
    {
        private const string Id = "power_of_music";
        private static bool enabled;
        internal static bool Enabled => enabled;

        public void Init(ModManifest manifest) { }
        public void OnEnable()
        {
            if (enabled) return;
            enabled = true;
            ModHook.OnCreateTooltipLate += DescribeTape;
            ModHook.OnGameLoadedInit += Workshop.Release;
            ModHook.OnGameLoadedLate += Workshop.Restore;
            ModHook.OnShutterOpenedEarly += Workshop.Open;
            ModHook.OnShutterOpenedLate += Showcase.Reset;
            ModHook.OnGameLoadedInit += Showcase.Reset;
            ModHook.OnShutterClosedEarly += Workshop.Release;
            Workshop.Restore();
        }

        public void OnDisable()
        {
            enabled = false;
            Showcase.Reset();
            ModHook.OnCreateTooltipLate -= DescribeTape;
            ModHook.OnGameLoadedInit -= Workshop.Release;
            ModHook.OnGameLoadedLate -= Workshop.Restore;
            ModHook.OnShutterOpenedEarly -= Workshop.Open;
            ModHook.OnShutterOpenedLate -= Showcase.Reset;
            ModHook.OnGameLoadedInit -= Showcase.Reset;
            ModHook.OnShutterClosedEarly -= Workshop.Release;
            Workshop.Release();
        }

        private static void DescribeTape(RichTextBuilder builder, GameItem item)
        {
            if (item == null || !Selection.Accepts(item.identifier, true) || item.IsTag("MOD_ID_TAG")) return;
            builder.AddLine(ModHelper.GetLocalized(Id, Id + "_preview"), bold: true);
            builder.AddLine(ModHelper.GetLocalized(Id, Id + "_" + item.identifier));
            builder.AddLine(ModHelper.GetLocalized(Id, Id + "_cost_" + Selection.TapeCosts[item.identifier]));
            Workshop.Describe(builder, item);
        }

        // SaveManager restores children by inventory index before the first Show.
        [HarmonyPatch(typeof(MachineCassettePlayer), nameof(MachineCassettePlayer.CassettePlayer))]
        private static class CreatePlayer
        {
            private static void Postfix(GameItem __result)
            {
                if (enabled && __result?.contentWindow?.childElement is MachineryPanelRow row)
                    Attach(row);
            }
        }

        internal static void Attach(MachineryPanelRow row)
        {
            if (row.Panels.Count != 4 || row.GetPanel(2).role != "controls" ||
                row.GetPanel(3).role != "volume" || row.children.Count != 2 ||
                !(row.GetStorage(0) is GameGridInventory) || !(row.GetStorage(1) is GameGridInventory))
                return;

            var tape = new GameSlotInventory(2, 2);
            var cell = new GameSlotInventory(1, 2);
            tape.mayInventoryAddItemFunc = (item, _) => Selection.Eligible(item, true);
            tape.maxSlotRemoveItemFunc = (item, inventory, slot) => inventory.IsRemoveLocked() ? 0 : int.MaxValue;
            cell.mayInventoryAddItemFunc = (item, _) => Selection.Eligible(item, false);
            cell.SetBackgroundFadeSprite("Items/items_tool", "battery100");

            var tapePanel = MachineHelper.Panel(ModHelper.GetLocalized(Id, Id + "_tape"), tape, Id + "_tape");
            var cellPanel = MachineHelper.Panel(ModHelper.GetLocalized(Id, Id + "_cell"), cell, Id + "_cell");
            row.SetColumns(0).Add(tapePanel).Add(cellPanel);
        }
    }
}
