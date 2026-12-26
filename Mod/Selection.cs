using System.Collections.Generic;

namespace PowerOfMusic
{
    internal static class Selection
    {
        internal static readonly Dictionary<string, int> TapeCosts = new Dictionary<string, int>();
        // Complete intervening business days, ordered d / l / pristine.
        private static readonly string[] Days = {
            "012", "000", "222", "001", "111", "012", "001",
            "001", "012", "000", "012", "002", "001", "012"
        };

        internal static int Track(string id) => int.Parse(id.Substring(8).TrimEnd('d', 'l'));

        internal static int Cooldown(string id)
        {
            int grade = id.EndsWith("d") ? 0 : id.EndsWith("l") ? 1 : 2;
            return Days[Track(id) - 1][grade] - '0';
        }

        static Selection()
        {
            // T01–T14. All three conditions of a track share its activation cost.
            int[] costs = { 6, 3, 10, 3, 6, 3, 3, 6, 6, 3, 10, 6, 6, 3 };
            for (int i = 1; i <= costs.Length; i++)
            {
                TapeCosts.Add("cassette" + i, costs[i - 1]);
                TapeCosts.Add("cassette" + i + "l", costs[i - 1]);
                TapeCosts.Add("cassette" + i + "d", costs[i - 1]);
            }
        }

        internal static bool Accepts(string id, bool tape)
        {
            return tape ? id != null && TapeCosts.ContainsKey(id) :
                id == "energy_credit" || id == "energy_credit_ext" ||
                id == "energy_credit_breeder" || id == "energy_credit_dis";
        }

        internal static bool Eligible(GameItem item, bool tape)
        {
            return item != null && Accepts(item.identifier, tape) && GeneralHelper.IsItemOwned(item)
                && !item.IsTag("MOD_ID_TAG") && item.IsTag(tape ? "CASSETTE_TAG" : "power_source_item");
        }
    }
}
