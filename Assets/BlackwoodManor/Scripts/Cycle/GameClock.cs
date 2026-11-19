using System;
using System.Collections.Generic;

namespace Blackwood.Cycle
{
    /// <summary>5 buổi trong một ngày của kịch bản v10 (§7).</summary>
    public enum DayPhase { Morning = 0, Dusk = 1, Evening = 2, Midnight = 3, PreDawn = 4 }

    public enum ClockEventKind { PhaseChanged, Dawn, Lost }

    public readonly struct ClockEvent
    {
        public readonly ClockEventKind Kind; public readonly DayPhase Phase; public readonly int Day;
        public ClockEvent(ClockEventKind k, DayPhase p, int day) { Kind = k; Phase = p; Day = day; }
        public override string ToString() => $"{Kind} {Phase} ngày {Day}";
    }

    /// <summary>
    /// Đồng hồ trong game của chế độ Năm Ngày (logic thuần, có test). Một "ngày" chạy từ 07:00 tới 06:00 sáng hôm sau
    /// (23 giờ game; giờ 06:00–07:00 bỏ qua — bình minh nhảy thẳng sang sáng ngày mới).
    /// Phút thật mỗi buổi lấy từ kịch bản (Sáng 6, Hoàng hôn 1, Chập tối 7, Nửa đêm 9, Gần sáng 7 ở độ khó Thường),
    /// nhân theo thời lượng ngày/đêm của độ khó.
    /// </summary>
    public class GameClock
    {
        /// <summary>Phút game tính từ 07:00 của ngày hiện tại tại đó mỗi buổi bắt đầu; phần tử cuối = hết ngày (06:00).</summary>
        public static readonly int[] PhaseStart = { 0, 600, 840, 1020, 1200, 1380 };
        public const int DayLength = 1380;
        public const int NightStart = 840; // 21:00

        public int Days { get; }
        public int Day { get; private set; } = 1;
        /// <summary>Phút game tính từ 07:00 của <see cref="Day"/> (0..1380).</summary>
        public float Minute { get; private set; }
        public bool IsLost { get; private set; }

        readonly float[] realSecondsPerPhase = new float[5];

        /// <param name="days">Số ngày (5).</param>
        /// <param name="phaseRealMinutes">Phút thật của 5 buổi ở độ khó Thường (từ StoryData.dayTimeline).</param>
        /// <param name="dayScale">Thời lượng ban ngày của độ khó / ban ngày Thường (vd. Dễ 9/7).</param>
        /// <param name="nightScale">Thời lượng ban đêm của độ khó / ban đêm Thường (vd. Ác Mộng 25/23).</param>
        public GameClock(int days, IList<int> phaseRealMinutes, float dayScale = 1f, float nightScale = 1f)
        {
            if (phaseRealMinutes == null || phaseRealMinutes.Count != 5) throw new ArgumentException("Cần đúng 5 buổi");
            Days = days;
            for (int i = 0; i < 5; i++)
                realSecondsPerPhase[i] = Math.Max(1f, phaseRealMinutes[i] * 60f * (i <= 1 ? dayScale : nightScale));
        }

        public DayPhase Phase
        {
            get
            {
                for (int i = 4; i >= 0; i--) if (Minute >= PhaseStart[i]) return (DayPhase)i;
                return DayPhase.Morning;
            }
        }

        /// <summary>Đêm = Chập tối, Nửa đêm, Gần sáng (các em săn). Sáng và Hoàng hôn an toàn.</summary>
        public bool IsNight => Minute >= NightStart;

        /// <summary>Giờ hiển thị trong game (0..23) và phút.</summary>
        public int Hour => ((int)Minute / 60 + 7) % 24;
        public int MinuteOfHour => (int)Minute % 60;
        public string ClockText => $"{Hour:00}:{MinuteOfHour:00}";

        /// <summary>Số giây thật một buổi (để HUD / kiểm thử).</summary>
        public float RealSeconds(DayPhase p) => realSecondsPerPhase[(int)p];

        public void Set(int day, float minute, bool lost = false)
        {
            Day = Math.Max(1, day); Minute = Math.Max(0f, Math.Min(DayLength, minute)); IsLost = lost;
        }

        /// <summary>Chạy đồng hồ <paramref name="realSeconds"/> giây thật; thêm sự kiện chuyển buổi / bình minh / thua vào <paramref name="events"/>.</summary>
        public void Advance(float realSeconds, List<ClockEvent> events = null)
        {
            if (IsLost) return;
            while (realSeconds > 0f && !IsLost)
            {
                int p = (int)Phase;
                float rate = (PhaseStart[p + 1] - PhaseStart[p]) / realSecondsPerPhase[p]; // phút game mỗi giây thật
                float toBoundary = (PhaseStart[p + 1] - Minute) / rate;
                if (realSeconds < toBoundary) { Minute += realSeconds * rate; return; }
                realSeconds -= toBoundary;
                Minute = PhaseStart[p + 1];
                if (p == 4) Dawn(events);
                else events?.Add(new ClockEvent(ClockEventKind.PhaseChanged, (DayPhase)(p + 1), Day));
            }
        }

        /// <summary>Cộng thẳng phút game (chết +2 giờ); vượt 06:00 thì sang bình minh.</summary>
        public void AddGameMinutes(float minutes, List<ClockEvent> events = null)
        {
            if (IsLost || minutes <= 0f) return;
            var before = Phase;
            Minute += minutes;
            if (Minute >= DayLength) { Minute = DayLength; Dawn(events); return; }
            if (Phase != before) events?.Add(new ClockEvent(ClockEventKind.PhaseChanged, Phase, Day));
        }

        /// <summary>Ngủ: ban ngày (Sáng/Hoàng hôn) → 21:00 cùng ngày; ban đêm → sáng hôm sau.</summary>
        public void Sleep(List<ClockEvent> events = null)
        {
            if (IsLost) return;
            if (!IsNight) { Minute = NightStart; events?.Add(new ClockEvent(ClockEventKind.PhaseChanged, DayPhase.Evening, Day)); }
            else { Minute = DayLength; Dawn(events); }
        }

        void Dawn(List<ClockEvent> events)
        {
            if (Day >= Days) { IsLost = true; events?.Add(new ClockEvent(ClockEventKind.Lost, DayPhase.Morning, Day)); return; }
            Day++;
            Minute = 0f;
            events?.Add(new ClockEvent(ClockEventKind.Dawn, DayPhase.Morning, Day));
        }
    }
}
