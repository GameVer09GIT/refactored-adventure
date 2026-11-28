using System;
using System.Collections.Generic;

namespace Blackwood.Cycle
{
    /// <summary>Hành trình hóa giải của một em (kịch bản v10 §9).</summary>
    public enum ChildStage { Hunting = 1, Calmed = 2, Helping = 3, Ready = 4, Departed = 5 }

    /// <summary>
    /// Tiến độ của một em (logic thuần, có test):
    /// 1 Truy sát → 2 Dịu lại (đọc 2 manh mối ★; ghi chú ván trước thay được tối đa 1) →
    /// 3 Giúp đỡ (có kỷ vật, ban đêm, đã dùng món khắc chế trong đêm rồi làm hành động hóa giải) →
    /// 4 Sẵn sàng siêu thoát (giao vật nguyện vọng cho em kế tiếp, em đó đã ở giai đoạn ≥ 3) → 5 Siêu thoát (phá lời nguyền).
    /// </summary>
    public class ChildProgress
    {
        public const int StarCluesNeeded = 2;

        public string Key { get; }
        public ChildStage Stage { get; private set; } = ChildStage.Hunting;
        public bool HasRelic { get; private set; }
        public bool CounterUsedTonight { get; private set; }
        public bool HasWishItem { get; private set; }
        /// <summary>Đã nhặt món khắc chế của em này (túi đất, chuông bạc…).</summary>
        public bool HasCounterItem { get; private set; }
        public int TimesCaughtPlayer { get; private set; }
        /// <summary>Ghi chú ván trước tính là một manh mối ★ (chế độ Thường, tối đa 1).</summary>
        public bool LoopNoteCountsAsStar { get; set; }
        readonly HashSet<int> cluesRead = new HashSet<int>();
        readonly HashSet<int> starRead = new HashSet<int>();

        public ChildProgress(string key) { Key = key; }

        public IReadOnlyCollection<int> CluesRead => cluesRead;
        public int StarCluesRead => starRead.Count + (LoopNoteCountsAsStar ? 1 : 0);

        /// <summary>Đọc manh mối số <paramref name="index"/>. Trả về true nếu em vừa lên giai đoạn 2.</summary>
        public bool ReadClue(int index, bool star)
        {
            if (!cluesRead.Add(index)) return false;
            if (star) starRead.Add(index);
            if (Stage == ChildStage.Hunting && StarCluesRead >= StarCluesNeeded) { Stage = ChildStage.Calmed; return true; }
            return false;
        }

        /// <summary>Xét lại giai đoạn sau khi có thêm "manh mối ★" ngoài (ghi chú ván trước). True nếu vừa lên giai đoạn 2.</summary>
        public bool Reevaluate()
        {
            if (Stage == ChildStage.Hunting && StarCluesRead >= StarCluesNeeded) { Stage = ChildStage.Calmed; return true; }
            return false;
        }

        /// <summary>
        /// Co-op: gộp tiến độ của cùng em từ máy kia (chỉ tăng, không lùi): giai đoạn lấy cao hơn, cờ kỷ vật/khắc chế lấy hợp,
        /// manh mối đã đọc lấy hợp; vật nguyện vọng mất khi em đã sẵn sàng siêu thoát (đã giao).
        /// </summary>
        public void MergeFrom(ChildProgress o)
        {
            if (o == null) return;
            if (o.Stage > Stage) Stage = o.Stage;
            HasRelic |= o.HasRelic;
            HasCounterItem |= o.HasCounterItem;
            HasWishItem = Stage < ChildStage.Ready && (HasWishItem || o.HasWishItem);
            TimesCaughtPlayer = Math.Max(TimesCaughtPlayer, o.TimesCaughtPlayer);
            foreach (var c in o.cluesRead) cluesRead.Add(c);
            foreach (var c in o.starRead) starRead.Add(c);
        }

        public void TakeRelic() => HasRelic = true;
        public void TakeWishItem() => HasWishItem = true;
        public void TakeCounterItem() => HasCounterItem = true;
        public void NoteCaught() => TimesCaughtPlayer++;

        /// <summary>Đánh dấu đã dùng món khắc chế lên em trong đêm (chỉ có tác dụng từ giai đoạn 2).</summary>
        public bool ApplyCounter(bool isNight)
        {
            if (!isNight || Stage < ChildStage.Calmed) return false;
            CounterUsedTonight = true;
            return true;
        }

        /// <summary>Hành động hóa giải. Trả về true nếu em lên giai đoạn 3.</summary>
        public bool TryResolve(bool isNight)
        {
            if (Stage != ChildStage.Calmed || !isNight || !HasRelic || !CounterUsedTonight) return false;
            Stage = ChildStage.Helping;
            return true;
        }

        /// <summary>Giao vật nguyện vọng cho em kế tiếp. Trả về true nếu em lên giai đoạn 4.</summary>
        public bool DeliverWish(ChildProgress recipient)
        {
            if (recipient == null || recipient == this) return false;
            if (Stage != ChildStage.Helping || !HasWishItem || recipient.Stage < ChildStage.Helping) return false;
            Stage = ChildStage.Ready;
            HasWishItem = false;
            return true;
        }

        public void Depart() { if (Stage == ChildStage.Ready) Stage = ChildStage.Departed; }

        /// <summary>Bình minh: món khắc chế hồi lượt, cờ "đã dùng trong đêm" xóa.</summary>
        public void OnDawn() => CounterUsedTonight = false;

        // ---------------------------------------------------------------- lưu / nạp
        public string Serialize() =>
            $"{(int)Stage}|{(HasRelic ? 1 : 0)}|{(HasWishItem ? 1 : 0)}|{TimesCaughtPlayer}|{string.Join(",", cluesRead)}|{string.Join(",", starRead)}|{(HasCounterItem ? 1 : 0)}";

        public void Deserialize(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            var p = s.Split('|');
            if (p.Length < 6) return;
            Stage = (ChildStage)Math.Max(1, Math.Min(5, int.Parse(p[0])));
            HasRelic = p[1] == "1"; HasWishItem = p[2] == "1"; TimesCaughtPlayer = int.Parse(p[3]);
            cluesRead.Clear(); starRead.Clear();
            foreach (var x in p[4].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) cluesRead.Add(int.Parse(x));
            foreach (var x in p[5].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) starRead.Add(int.Parse(x));
            HasCounterItem = p.Length > 6 && p[6] == "1";
        }
    }

    /// <summary>Lượt dùng món khắc chế: 3 lần mỗi đêm, hồi lúc bình minh (co-op dùng chung).</summary>
    public class CounterCharges
    {
        public int PerNight { get; }
        public int Left { get; private set; }
        public CounterCharges(int perNight = 3) { PerNight = perNight; Left = perNight; }
        public bool TryUse() { if (Left <= 0) return false; Left--; return true; }
        public void OnDawn() => Left = PerNight;
        public void Set(int left) => Left = Math.Max(0, Math.Min(PerNight, left));
    }

    /// <summary>
    /// Tốc độ của em trong khu theo tiến độ (bảng §9): hành động trong khu ban đêm cộng dồn, em vừa bắt được người chơi +3%,
    /// đêm 4–5 +10%, em ở giai đoạn 2 −15%, em trước trong vòng tương sinh đã ở giai đoạn 3 −20%; không quá +45% so với gốc.
    /// </summary>
    public class ZoneRage
    {
        public const float PickupItem = 0.02f, ReadClue = 0.03f, ZoneAction = 0.04f, OwnRelic = 0.08f, CaughtPlayer = 0.03f;
        public const float LateNights = 0.10f, Calmed = -0.15f, PreviousHelping = -0.20f, Cap = 0.45f;

        public float Accumulated { get; private set; }
        public void Add(float amount) { if (amount > 0f) Accumulated += amount; }
        public void Set(float v) => Accumulated = Math.Max(0f, v);

        /// <summary>Hệ số nhân tốc độ (1 = gốc).</summary>
        public float Multiplier(int day, ChildStage stage, ChildStage previousChildStage, float difficultyBonus = 0f)
        {
            float raw = Accumulated + difficultyBonus;
            if (day >= 4) raw += LateNights;
            if (stage == ChildStage.Calmed) raw += Calmed;
            if (previousChildStage >= ChildStage.Helping) raw += PreviousHelping;
            return 1f + Math.Min(Cap, raw);
        }

        /// <summary>
        /// v11: hệ số tốc độ của QUÁI (Bà Peake / con quỷ) khi đang ở khu của em này — cộng dồn theo việc người chơi làm trong khu,
        /// +10% đêm 4–5, −15% nếu em đã được giải trói (giai đoạn 3 trở lên); trần +45%.
        /// </summary>
        public float MonsterMultiplier(int day, ChildStage stage, float difficultyBonus = 0f)
        {
            float raw = Accumulated + difficultyBonus;
            if (day >= 4) raw += LateNights;
            if (stage >= ChildStage.Helping) raw += Released;
            return 1f + Math.Max(Released, Math.Min(Cap, raw));
        }

        public const float Released = -0.15f;
    }
}
