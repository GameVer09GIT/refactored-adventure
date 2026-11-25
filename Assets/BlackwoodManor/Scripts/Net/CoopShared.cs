using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Blackwood.Cycle;

namespace Blackwood.Net
{
    /// <summary>
    /// Trạng thái dùng chung của phòng co-op (logic thuần, có test): túi đồ chung, lượt món khắc chế (v11 COOP.counter_uses_shared),
    /// độ giận theo khu, tiến độ 5 em. Đồng bộ kiểu "mốc + phần thay đổi": máy khách gửi phần thay đổi so với trạng thái chung lần cuối,
    /// máy chủ cộng vào rồi phát lại. Số đếm cộng theo chênh lệch (hai người cùng nhặt hai can dầu = 2 can, cùng nhặt một xà beng = vẫn 1),
    /// tiến độ các em chỉ tăng (<see cref="ChildProgress.MergeFrom"/>).
    /// </summary>
    public class SharedState
    {
        public readonly SortedDictionary<string, int> Items = new SortedDictionary<string, int>();
        public readonly SortedDictionary<string, int> Charges = new SortedDictionary<string, int>();
        public readonly SortedDictionary<string, float> Rage = new SortedDictionary<string, float>();
        public readonly SortedDictionary<string, string> Kids = new SortedDictionary<string, string>();

        public bool IsEmpty => Items.Values.All(v => v == 0) && Charges.Values.All(v => v == 0) && Rage.Values.All(v => Math.Abs(v) < 1e-4f) && Kids.Count == 0;

        public override string ToString()
        {
            var sb = new StringBuilder();
            foreach (var kv in Items) sb.Append("i\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
            foreach (var kv in Charges) sb.Append("c\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
            foreach (var kv in Rage) sb.Append("r\t").Append(kv.Key).Append('\t').Append(kv.Value.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
            foreach (var kv in Kids) sb.Append("k\t").Append(kv.Key).Append('\t').Append(kv.Value).Append('\n');
            return sb.ToString();
        }

        public static SharedState Parse(string s)
        {
            var st = new SharedState();
            if (string.IsNullOrEmpty(s)) return st;
            foreach (var line in s.Split('\n'))
            {
                var p = line.Split('\t');
                if (p.Length != 3) continue;
                switch (p[0])
                {
                    case "i": if (int.TryParse(p[2], out var i)) st.Items[p[1]] = i; break;
                    case "c": if (int.TryParse(p[2], out var c)) st.Charges[p[1]] = c; break;
                    case "r": if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var r)) st.Rage[p[1]] = r; break;
                    case "k": st.Kids[p[1]] = p[2]; break;
                }
            }
            return st;
        }
    }

    public static class CoopShared
    {
        static int Get(SortedDictionary<string, int> d, string k) => d.TryGetValue(k, out var v) ? v : 0;
        static float Get(SortedDictionary<string, float> d, string k) => d.TryGetValue(k, out var v) ? v : 0f;

        /// <summary>Phần thay đổi của <paramref name="local"/> so với mốc <paramref name="baseline"/> (mốc null = chưa có gì để gửi).</summary>
        public static SharedState Diff(SharedState local, SharedState baseline)
        {
            var d = new SharedState();
            if (local == null || baseline == null) return d;
            foreach (var k in local.Items.Keys.Union(baseline.Items.Keys)) { int v = Get(local.Items, k) - Get(baseline.Items, k); if (v != 0) d.Items[k] = v; }
            foreach (var k in local.Charges.Keys.Union(baseline.Charges.Keys)) { int v = Get(local.Charges, k) - Get(baseline.Charges, k); if (v != 0) d.Charges[k] = v; }
            foreach (var k in local.Rage.Keys.Union(baseline.Rage.Keys)) { float v = Get(local.Rage, k) - Get(baseline.Rage, k); if (Math.Abs(v) > 1e-4f) d.Rage[k] = v; }
            foreach (var kv in local.Kids) if (!baseline.Kids.TryGetValue(kv.Key, out var b) || b != kv.Value) d.Kids[kv.Key] = kv.Value;
            return d;
        }

        /// <summary>Cộng phần thay đổi vào trạng thái: số đếm kẹp [0, tối đa], độ giận ≥ 0, tiến độ em chỉ tăng.</summary>
        public static SharedState Apply(SharedState state, SharedState delta, Func<string, int> itemMax, int chargesPerNight)
        {
            var n = SharedState.Parse(state != null ? state.ToString() : "");
            if (delta == null) return n;
            foreach (var kv in delta.Items) { int v = Math.Max(0, Math.Min(itemMax(kv.Key), Get(n.Items, kv.Key) + kv.Value)); if (v > 0) n.Items[kv.Key] = v; else n.Items.Remove(kv.Key); }
            foreach (var kv in delta.Charges) n.Charges[kv.Key] = Math.Max(0, Math.Min(chargesPerNight, Get(n.Charges, kv.Key) + kv.Value));
            foreach (var kv in delta.Rage) n.Rage[kv.Key] = Math.Max(0f, Get(n.Rage, kv.Key) + kv.Value);
            foreach (var kv in delta.Kids) n.Kids[kv.Key] = n.Kids.TryGetValue(kv.Key, out var cur) ? MergeKid(kv.Key, cur, kv.Value) : kv.Value;
            return n;
        }

        public static string MergeKid(string key, string a, string b)
        {
            var pa = new ChildProgress(key); pa.Deserialize(a);
            var pb = new ChildProgress(key); pb.Deserialize(b);
            pa.MergeFrom(pb);
            return pa.Serialize();
        }
    }

    /// <summary>
    /// Luật chết trong co-op (v11 MODES.coop): người bị giết tỉnh lại ở giường ngay trong đêm; đêm chỉ mất khi cả hai cùng bị giết
    /// trong cùng một đêm. Bình minh thì xóa sổ. Logic thuần, có test.
    /// </summary>
    public class CoopDeathLedger
    {
        readonly HashSet<ulong> deadTonight = new HashSet<ulong>();
        public int DeadCount => deadTonight.Count;

        /// <returns>true nếu đêm nay mất (mọi người trong phòng đều đã bị giết) — sổ được xóa để tính lại.</returns>
        public bool Record(ulong player, int playersInRoom)
        {
            deadTonight.Add(player);
            if (deadTonight.Count < Math.Max(1, playersInRoom)) return false;
            deadTonight.Clear();
            return true;
        }

        public void Forget(ulong player) => deadTonight.Remove(player);
        public void OnDawn() => deadTonight.Clear();
    }
}
