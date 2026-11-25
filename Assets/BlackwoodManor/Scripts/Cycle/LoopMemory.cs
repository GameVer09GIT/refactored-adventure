using System;
using System.Collections.Generic;
using System.Linq;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Vòng khép kín (kịch bản v11 §13, chế độ Thường): thua sau 5 ngày thì giấc mơ tua lại, nhưng những gì người chơi đã biết
    /// ở lại — tên thật các em đã gọi được (giai đoạn 2+), khu đã thấy kỷ vật, số vạch khắc (số lần tua lại).
    /// Logic thuần (có test); lưu bằng PlayerPrefs ở <see cref="LoopMemoryStore"/>.
    /// </summary>
    public class LoopMemory
    {
        public int Loops;
        public readonly HashSet<string> Names = new HashSet<string>();
        public readonly HashSet<string> Relics = new HashSet<string>();

        public bool HasNote => Loops > 0;

        /// <summary>Ghi lại sau một ván thua: em nào đã ở giai đoạn 2+ thì nhớ tên, em nào đã lấy kỷ vật thì nhớ khu.</summary>
        public void RecordLoss(IEnumerable<ChildProgress> kids)
        {
            Loops++;
            foreach (var c in kids)
            {
                if (c.Stage >= ChildStage.Calmed) Names.Add(c.Key);
                if (c.HasRelic || c.Stage >= ChildStage.Helping) Relics.Add(c.Key);
            }
        }

        /// <summary>Ghi chú ván trước thay được 1 manh mối ★ cho em đã biết tên (§10 "chế độ Thường: ghi chú ván trước thay được 1").</summary>
        public void ApplyTo(IEnumerable<ChildProgress> kids)
        {
            foreach (var c in kids) if (Names.Contains(c.Key)) c.LoopNoteCountsAsStar = true;
        }

        public void Clear() { Loops = 0; Names.Clear(); Relics.Clear(); }

        public override string ToString() =>
            $"loops={Loops};names={string.Join(",", Names.OrderBy(x => x))};relics={string.Join(",", Relics.OrderBy(x => x))}";

        public static LoopMemory Parse(string s)
        {
            var m = new LoopMemory();
            if (string.IsNullOrEmpty(s)) return m;
            foreach (var part in s.Split(';'))
            {
                int eq = part.IndexOf('='); if (eq <= 0) continue;
                string k = part.Substring(0, eq), v = part.Substring(eq + 1);
                if (k == "loops") int.TryParse(v, out m.Loops);
                else if (k == "names") foreach (var x in v.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) m.Names.Add(x);
                else if (k == "relics") foreach (var x in v.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) m.Relics.Add(x);
            }
            return m;
        }
    }
}
