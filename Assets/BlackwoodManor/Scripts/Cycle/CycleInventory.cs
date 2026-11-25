using System;
using System.Collections.Generic;
using System.Linq;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Túi đồ của chế độ Năm Ngày (logic thuần, có test): đồ mở đường (xà beng, đèn bão), đồ tiêu hao (can dầu, chai rỗng,
    /// chai nước giếng) và cờ một lần (ván chắn đã nạy…). Đồ mở đường / kỷ vật / vật nguyện vọng không mất khi chết (§10).
    /// </summary>
    public class CycleInventory
    {
        public const string Crowbar = "crowbar", Lantern = "lantern", Oil = "oil", BottleEmpty = "bottle_empty", BottleFull = "bottle_full",
                            BoardsOpen = "boards_open", DiaryFirst = "diary_first", DiaryLast = "diary_last", LoopNoteRead = "loop_note_read";
        /// <summary>Cờ "đã nghe cuộn băng thứ i của Julian" (7 cuộn).</summary>
        public static string Tape(int i) => "tape_" + i;
        public const int TapeCount = 7;
        /// <summary>Số tối đa mang theo (kịch bản §10): 2 can dầu, 3 chai.</summary>
        public static int Max(string key) => key == Oil ? 2 : key == BottleEmpty || key == BottleFull ? 3 : 1;

        readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        public int Count(string key) => counts.TryGetValue(key, out var n) ? n : 0;
        public bool Has(string key) => Count(key) > 0;

        /// <summary>Thêm một món; trả về false nếu đã đủ số tối đa.</summary>
        public bool Add(string key, int n = 1)
        {
            int cur = Count(key), max = Max(key);
            if (cur >= max) return false;
            counts[key] = Math.Min(max, cur + n);
            return true;
        }

        public bool Take(string key)
        {
            int cur = Count(key);
            if (cur <= 0) return false;
            if (cur == 1) counts.Remove(key); else counts[key] = cur - 1;
            return true;
        }

        /// <summary>Múc nước giếng: một chai rỗng thành một chai nước.</summary>
        public bool FillBottle()
        {
            if (!Has(BottleEmpty) || Count(BottleFull) >= Max(BottleFull)) return false;
            Take(BottleEmpty); Add(BottleFull);
            return true;
        }

        public List<string> Serialize() => counts.Select(kv => kv.Key + "=" + kv.Value).ToList();

        public void Deserialize(IEnumerable<string> items)
        {
            counts.Clear();
            if (items == null) return;
            foreach (var s in items)
            {
                int eq = s.IndexOf('=');
                if (eq > 0 && int.TryParse(s.Substring(eq + 1), out var n) && n > 0) counts[s.Substring(0, eq)] = Math.Min(n, Max(s.Substring(0, eq)));
            }
        }
    }

    /// <summary>Đèn bão: mỗi can dầu cháy ~90 giây (§10). Hết dầu thì tự châm can kế tiếp nếu còn.</summary>
    public class LanternFuel
    {
        public const float SecondsPerCan = 90f;
        public float Seconds { get; private set; }
        public bool Lit => Seconds > 0f;

        public void Set(float s) => Seconds = Math.Max(0f, s);

        /// <summary>Đốt dầu trong <paramref name="dt"/> giây khi đang cần sáng; trả về true nếu đèn còn cháy.</summary>
        public bool Burn(float dt, CycleInventory inv)
        {
            if (Seconds <= 0f && inv != null && inv.Has(CycleInventory.Lantern) && inv.Take(CycleInventory.Oil)) Seconds = SecondsPerCan;
            if (Seconds <= 0f) return false;
            Seconds = Math.Max(0f, Seconds - dt);
            return true;
        }
    }

    /// <summary>Đồng hồ lớn tầng 2 điểm chuông 15 phút một lần (giờ trong game).</summary>
    public static class ClockChime
    {
        public const float Interval = 15f;

        /// <summary>Có mốc chuông nào nằm trong (prev, now] không (phút trong ngày, có thể vòng qua nửa đêm).</summary>
        public static bool Crossed(float prev, float now)
        {
            if (now < prev) now += 1440f;
            return Math.Floor(now / Interval) > Math.Floor(prev / Interval);
        }
    }
}
