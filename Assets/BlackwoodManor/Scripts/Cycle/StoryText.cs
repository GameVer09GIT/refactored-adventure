using Blackwood.Core;
using Blackwood.Story;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Chữ kịch bản v10 theo ngôn ngữ: tiếng Việt lấy thẳng từ <see cref="StoryData"/> (nguồn Tools/Story), tiếng Anh lấy bản dịch
    /// trong TextTable (khóa "v10.*", soạn ở BlackwoodContentStoryEn). Thiếu bản dịch thì dùng tiếng Việt.
    /// </summary>
    public static class StoryText
    {
        static string Pick(string key, string vi)
        {
            if (!Loc.IsEnglish || T.Table == null || !T.Table.Has(key)) return vi ?? "";
            return T.Get(key);
        }

        static string Narr(string key, string fallback) => T.Table != null && T.Table.Has(key) ? T.Get(key) : fallback ?? "";

        public static string Line(StoryChild c, int i) => c == null || i < 0 || i >= c.lines.Count ? "" : Pick($"v10.{c.key}.line{i}", c.lines[i]);
        public static string ClueWhere(StoryChild c, int i) => Pick($"v10.{c.key}.clue{i}.where", c.clues[i].where);
        public static string ClueReveals(StoryChild c, int i) => Pick($"v10.{c.key}.clue{i}.reveals", c.clues[i].reveals);
        public static string Dream(StoryChild c) => Pick($"v10.{c.key}.dream", c.dream);
        public static string Relic(StoryChild c) => Pick($"v10.{c.key}.relic", c.relic.name);
        public static string RelicNote(StoryChild c) => Pick($"v10.{c.key}.relic_note", c.relic.note);
        public static string Counter(StoryChild c) => Pick($"v10.{c.key}.counter", c.counter.name);
        /// <summary>Lời kể khi dùng món khắc chế (bảng chữ "v10n.*" có cả hai thứ tiếng; dữ liệu gốc là ghi chú thiết kế có số giây).</summary>
        public static string CounterEffect(StoryChild c) => Narr($"v10n.{c.key}.counter_fx", c.counter.effect);
        public static string WishItem(StoryChild c) => Pick($"v10.{c.key}.wish_item", c.wish.item);
        public static string WishDeliver(StoryChild c) => Narr($"v10n.{c.key}.wish_deliver", c.wish.deliver);
        public static string Final(StoryChild c) => Pick($"v10.{c.key}.final", c.finalRole);
        /// <summary>v11: lời đốm sáng báo khi quái tới gần (khóa "v11n.warn.&lt;em&gt;.&lt;peake|demon&gt;", song ngữ).</summary>
        public static string WispWarn(StoryData d, string key, bool peake)
        {
            var c = d?.Child(key);
            string k = $"v11n.warn.{key}.{(peake ? "peake" : "demon")}";
            if (T.Table != null && T.Table.Has(k)) return T.Get(k);
            return (c != null ? c.shortName + ": " : "") + T.Get(peake ? "v11n.warn.peake" : "v11n.warn.demon");
        }
        /// <summary>Lời Bà Peake (v11; tiếng Anh ở khóa "v11.peake.&lt;i&gt;").</summary>
        public static string Peake(StoryData d, int i) => d == null || i < 0 || i >= d.peakeLines.Count ? "" : Pick($"v11.peake.{i}", d.peakeLines[i].text);
        /// <summary>Cuộn băng Julian: tiêu đề từ StoryData (song ngữ khóa "v11.tape.i.title"), lời băng ở "v11.tape.i.body".</summary>
        public static string TapeTitle(StoryData d, int i) => d == null || i < 0 || i >= d.julianTapes.Count ? "" : Pick($"v11.tape.{i}.title", d.julianTapes[i].title);
        public static string TapeBody(StoryData d, int i) => Narr($"v11.tape.{i}.body", d != null && i >= 0 && i < d.julianTapes.Count ? d.julianTapes[i].text : "");
        public static string Name(StoryChild c) => c?.shortName ?? "";
        public static string Demon(StoryData d, int i) => d == null || i < 0 || i >= d.demonLines.Count ? "" : Pick($"v10.demon.{i}", d.demonLines[i].text);
        public static string DiaryTitle(StoryData d, int i) => Pick($"v10.diary.{i}.title", d.peakeDiary[i].title);
        public static string DiaryText(StoryData d, int i) => Pick($"v10.diary.{i}.text", d.peakeDiary[i].text);
        public static string Pickup(StoryData d, int i, bool alex) =>
            d == null || i < 0 || i >= d.pickupLines.Count ? "" : Pick($"v10.pickup.{i}.{(alex ? "alex" : "evelyn")}", alex ? d.pickupLines[i].alex : d.pickupLines[i].evelyn);
    }
}
