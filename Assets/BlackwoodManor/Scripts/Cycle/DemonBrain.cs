using System;

namespace Blackwood.Cycle
{
    public enum DemonState { Dormant, Roam, Investigate, Chase, Search, Lost, Catch }

    /// <summary>Những gì con quỷ cảm nhận được trong một khung hình (do <see cref="DemonAI"/> điền).</summary>
    public struct DemonSense
    {
        public bool night;
        /// <summary>Người chơi ở ngoài trời (không trong dinh thự / Nhà Hale / dưới đất).</summary>
        public bool playerOutdoors;
        public bool sees;
        public bool hears;
        /// <summary>Người chơi đang trong màn sương: nó luôn biết người chơi ở đâu.</summary>
        public bool inFog;
        public bool hidden, sawHide;
        /// <summary>Người chơi đứng trong vùng sáng của đèn Rosie thắp.</summary>
        public bool inLamp;
        public bool arrived;
        public float distance;
    }

    /// <summary>
    /// Bộ não con quỷ Blackwood ngoài trời (kịch bản v11) — logic thuần, test được.
    /// Ban ngày rút vào sương; đêm đi chậm quanh khuôn viên; thấy đèn / người trong sương thì đuổi; mất dấu khi người chơi vào nhà,
    /// trốn kín, đứng trong đèn Rosie, hoặc nghe chuông bạc (bỏ đi một lúc).
    /// </summary>
    public class DemonBrain
    {
        public DemonState State { get; private set; } = DemonState.Dormant;
        public float Timer { get; private set; }
        public event Action<DemonState, DemonState> Changed;

        readonly float loseSight, searchMin, searchMax, catchRange;
        readonly Random rng;
        float unseen;

        public DemonBrain(float loseSightTime, float searchMin, float searchMax, float catchRange, int seed = 7)
        {
            loseSight = loseSightTime; this.searchMin = searchMin; this.searchMax = searchMax; this.catchRange = catchRange;
            rng = new Random(seed);
        }

        /// <summary>Chuông bạc: Annie chạy về, sương mỏng đi, nó mất dấu một lúc.</summary>
        public void LoseTrack(float seconds) { if (State != DemonState.Catch && State != DemonState.Dormant) Enter(DemonState.Lost, seconds); }

        /// <summary>Annie đếm xong: nó bắt ngay (hiện ra sau lưng người chơi).</summary>
        public void ForceCatch() => Enter(DemonState.Catch, 0f);

        /// <summary>Người chơi vừa tỉnh dậy trên giường: nó quay về đi tuần.</summary>
        public void Reset() => Enter(DemonState.Roam, 0f);

        void Enter(DemonState s, float t)
        {
            var from = State; State = s; Timer = t; unseen = 0f;
            if (from != s) Changed?.Invoke(from, s);
        }

        public DemonState Tick(float dt, DemonSense s)
        {
            if (!s.night) { if (State != DemonState.Dormant) Enter(DemonState.Dormant, 0f); return State; }
            if (State == DemonState.Dormant) Enter(DemonState.Roam, 0f);
            if (State == DemonState.Catch) return State;
            if (State == DemonState.Lost)
            {
                Timer -= dt;
                if (Timer <= 0f) Enter(DemonState.Roam, 0f);
                return State;
            }

            bool reachable = s.playerOutdoors && !s.inLamp;
            bool detect = reachable && (!s.hidden || s.sawHide) && (s.sees || s.inFog || s.hidden && s.sawHide);
            if (detect)
            {
                if (State != DemonState.Chase) Enter(DemonState.Chase, 0f);
                unseen = 0f;
                if (s.distance <= catchRange) Enter(DemonState.Catch, 0f);
                return State;
            }

            switch (State)
            {
                case DemonState.Chase:
                    unseen += dt;
                    if (!reachable || s.hidden || unseen >= loseSight) Enter(DemonState.Search, Lerp(searchMin, searchMax));
                    break;
                case DemonState.Roam:
                    if (s.hears && reachable) Enter(DemonState.Investigate, 14f);
                    break;
                case DemonState.Investigate:
                    Timer -= dt;
                    if (s.arrived || Timer <= 0f) Enter(DemonState.Search, Lerp(searchMin, searchMax));
                    break;
                case DemonState.Search:
                    Timer -= dt;
                    if (s.hears && reachable) Enter(DemonState.Investigate, 14f);
                    else if (Timer <= 0f) Enter(DemonState.Roam, 0f);
                    break;
            }
            return State;
        }

        float Lerp(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
