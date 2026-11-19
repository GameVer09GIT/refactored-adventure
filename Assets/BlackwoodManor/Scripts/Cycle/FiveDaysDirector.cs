using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Blackwood.Core;
using Blackwood.Sequences;
using Blackwood.Story;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Điều phối chế độ Năm Ngày (kịch bản v10): đồng hồ 5 ngày / 5 buổi, ánh sáng ngày–đêm, ngủ để lưu, bị giết thì
    /// tỉnh dậy trên giường thợ cả (+2 giờ), cuốn lịch, thua lúc bình minh sau đêm 5, tiến độ hóa giải từng em.
    /// Chỉ hoạt động khi <see cref="GameManager.Mode"/> = FiveDays; ở chiến dịch cũ thì tự tắt.
    /// </summary>
    public class FiveDaysDirector : MonoBehaviour, ISaveParticipant
    {
        public static FiveDaysDirector Instance { get; private set; }

        [Tooltip("Chỗ tỉnh dậy / chỗ đứng sau khi ngủ (cạnh giường thợ cả, tầng trên Nhà Hale)")]
        [SerializeField] private Transform bedSpawn;
        [SerializeField] private CycleCalendar calendar;
        [Tooltip("Đèn hướng (trăng) của scene — ban ngày sáng hơn, trắng xám")]
        [SerializeField] private Light sky;
        [Tooltip("Ánh sáng môi trường ban ngày (trời âm u): bầu trời / đường chân trời / mặt đất")]
        [SerializeField] private Color daySky = new Color(0.40f, 0.42f, 0.46f), dayEquator = new Color(0.30f, 0.31f, 0.33f), dayGround = new Color(0.16f, 0.16f, 0.16f);
        [SerializeField] private Color dayFogColor = new Color(0.42f, 0.44f, 0.47f);
        [SerializeField] private float dayFogDensity = 0.011f;

        public bool Active { get; private set; }
        public GameClock Clock { get; private set; }
        public CounterCharges Charges { get; private set; }
        public int Deaths { get; private set; }
        public StoryData Story { get; private set; }
        public readonly Dictionary<string, ChildProgress> Children = new Dictionary<string, ChildProgress>();
        public readonly Dictionary<string, ZoneRage> Rage = new Dictionary<string, ZoneRage>();
        readonly HashSet<string> dreamsSeen = new HashSet<string>();

        public event Action<ClockEvent> ClockChanged;
        public event Action<ChildProgress> ChildStageChanged;
        /// <summary>Em nào vừa bắt được người chơi (để tỉnh dậy kèm giấc mơ của em đó).</summary>
        public string LastCatcher { get; set; }

        readonly List<ClockEvent> events = new List<ClockEvent>();
        Color nightAmbient, nightAmbientSky, nightAmbientEq, nightAmbientGround, nightFog;
        float nightFogDensity, nightSkyIntensity; Color nightSkyColor;
        UnityEngine.Rendering.AmbientMode nightMode;
        float dayK, dayTarget;
        bool busy;

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; DeathScreenManager.OnPlayerDied -= OnDied; }

        private void Start()
        {
            var gm = GameManager.Instance;
            Active = gm != null && gm.Mode == GameMode.FiveDays && gm.Story != null;
            if (!Active)
            {
                // Chiến dịch cũ: giấu mọi thứ riêng của chế độ Năm Ngày (lịch, các em + đạo cụ)
                if (calendar != null) calendar.gameObject.SetActive(false);
                var kids = GameObject.Find("BW_Children"); if (kids != null) kids.SetActive(false);
                enabled = false; return;
            }
            Story = gm.Story;
            var mins = Story.dayTimeline.Select(p => p.realMinutes).ToList();
            var normal = Story.difficulty.Find(d => d.name == "Thường");
            var pick = Story.difficulty.Count > 0 ? Story.difficulty[Mathf.Clamp(Difficulty.Level, 0, Story.difficulty.Count - 1)] : null;
            float dayScale = normal != null && pick != null ? (float)pick.dayMinutes / normal.dayMinutes : 1f;
            float nightScale = normal != null && pick != null ? (float)pick.nightMinutes / normal.nightMinutes : 1f;
            Clock = new GameClock(Story.days, mins, dayScale, nightScale);
            Charges = new CounterCharges(Story.rules.counterUsesPerNight);
            foreach (var c in Story.children) { Children[c.key] = new ChildProgress(c.key); Rage[c.key] = new ZoneRage(); }

            // Chiến dịch cũ không chạy trong chế độ này: bà Peake + mục tiêu cũ
            foreach (var hk in FindObjectsByType<AI.HousekeeperAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) hk.gameObject.SetActive(false);
            // chỉ tắt component (GameObject của nó dùng chung với menu chính/HUD — tắt cả object sẽ làm menu không khởi động)
            foreach (var ot in FindObjectsByType<UI.ObjectiveTracker>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ot.enabled = false;

            CaptureNightLighting();
            dayK = dayTarget = Clock.IsNight ? 0f : 1f;
            ApplyLighting(dayK);
            DeathScreenManager.OnPlayerDied += OnDied;
            RefreshCalendar();
        }

        private void Update()
        {
            if (!Active || !GameFlow.IsPlaying || busy) return;
            events.Clear();
            Clock.Advance(Time.deltaTime, events);
            Handle(events);
            dayTarget = Clock.IsNight ? 0f : (Clock.Phase == DayPhase.Dusk ? Mathf.InverseLerp(840f, 600f, Clock.Minute) : 1f);
            if (!Mathf.Approximately(dayK, dayTarget)) { dayK = Mathf.MoveTowards(dayK, dayTarget, Time.deltaTime / 6f); ApplyLighting(dayK); }
        }

        // ---------------------------------------------------------------- sự kiện đồng hồ
        void Handle(List<ClockEvent> evs)
        {
            foreach (var e in evs)
            {
                switch (e.Kind)
                {
                    case ClockEventKind.PhaseChanged:
                        if (e.Phase == DayPhase.Dusk) BlackwoodHUD.Toast(T.Get("cycle.dusk_hint"));
                        else ShowClock();
                        break;
                    case ClockEventKind.Dawn:
                        foreach (var c in Children.Values) c.OnDawn();
                        Charges.OnDawn();
                        RefreshCalendar();
                        ShowClock();
                        break;
                    case ClockEventKind.Lost:
                        StartCoroutine(LoseRoutine());
                        break;
                }
                ClockChanged?.Invoke(e);
            }
        }

        public string ClockLine => string.Format(T.Get("cycle.clock"), Clock.Day, T.Get("cycle.phase." + (int)Clock.Phase), Clock.ClockText);
        public void ShowClock() => BlackwoodHUD.Toast(ClockLine);

        // ---------------------------------------------------------------- ngủ / chết / thua
        /// <summary>Ngủ trên giường: chuyển buổi (ngày → 21:00, đêm → sáng hôm sau) rồi lưu.</summary>
        public void Sleep()
        {
            if (!Active || busy) return;
            StartCoroutine(SleepRoutine());
        }

        IEnumerator SleepRoutine()
        {
            busy = true;
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) pc.SetControlEnabled(false);
            yield return CutsceneKit.Fade(1f, 1.2f);
            events.Clear();
            Clock.Sleep(events);
            dayK = dayTarget = Clock.IsNight ? 0f : 1f;
            ApplyLighting(dayK);
            yield return CutsceneKit.Wait(0.8f);
            Handle(events);
            if (!Clock.IsLost)
            {
                GameManager.Instance?.SaveNow(false);
                BlackwoodHUD.Toast(T.Get("cycle.slept"));
                yield return CutsceneKit.Fade(0f, 1.2f);
                if (pc != null) pc.SetControlEnabled(true);
            }
            busy = false;
        }

        bool waking;
        // Một lần bị bắt có thể phát sự kiện chết nhiều lần (nhiều hệ thống cùng gọi màn hù) → chỉ tỉnh dậy một lần
        void OnDied() { if (Active && !Clock.IsLost && !waking) { waking = true; StartCoroutine(WakeRoutine()); } }

        IEnumerator WakeRoutine()
        {
            busy = true;
            yield return new WaitForSeconds(2.4f); // màn hù của DeathScreenManager
            if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.RespawnNow();
            yield return null;
            CutsceneKit.SetFade(1f);
            TeleportToBed();
            Deaths++;
            if (!string.IsNullOrEmpty(LastCatcher) && Rage.TryGetValue(LastCatcher, out var r)) { r.Add(ZoneRage.CaughtPlayer); Children[LastCatcher].NoteCaught(); }
            if (GameManager.Instance != null) GameManager.Instance.Sanity = 60f;
            events.Clear();
            Clock.AddGameMinutes(Story.rules.deathCostsGameHours * 60f, events);
            dayK = dayTarget = Clock.IsNight ? 0f : 1f;
            ApplyLighting(dayK);
            // Giấc mơ của em vừa bắt mình (chỉ lần đầu)
            var catcher = !string.IsNullOrEmpty(LastCatcher) ? Story.Child(LastCatcher) : null;
            if (catcher != null && dreamsSeen.Add(catcher.key)) yield return CutsceneKit.Line(catcher.dream, 5f, new Color(0.75f, 0.8f, 0.9f));
            yield return CutsceneKit.Line(T.Get("cycle.woke"), 3.2f);
            Handle(events);
            LastCatcher = null;
            if (!Clock.IsLost)
            {
                yield return CutsceneKit.Fade(0f, 1.5f);
                ShowClock();
            }
            busy = false;
            waking = false;
        }

        IEnumerator LoseRoutine()
        {
            busy = true;
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) pc.SetControlEnabled(false);
            yield return CutsceneKit.Fade(1f, 1.5f);
            yield return CutsceneKit.Line(T.Get("cycle.lost"), 4.5f, new Color(0.85f, 0.2f, 0.2f));
            yield return CutsceneKit.Line(T.Get("cycle.lost_sub"), 4f);
            SaveSystem.Delete();
            SaveSystem.PendingLoad = null;
            GameFlow.PendingStart = StartMode.None;
            UI.LoadingScreen.Load();
        }

        public void TeleportToBed()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc == null || bedSpawn == null) return;
            var cc = pc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            pc.transform.SetPositionAndRotation(bedSpawn.position, Quaternion.Euler(0f, bedSpawn.eulerAngles.y, 0f));
            if (cc != null) cc.enabled = true;
            pc.SetPitch(0f);
        }

        // ---------------------------------------------------------------- tiến độ các em
        public ChildProgress Child(string key) => Children.TryGetValue(key, out var c) ? c : null;

        /// <summary>Báo tiến độ một em vừa đổi (để HUD, lời thoại, hành vi AI cập nhật).</summary>
        public void NotifyStage(ChildProgress c)
        {
            var sc = Story.Child(c.Key);
            int i = Mathf.Clamp((int)c.Stage - 1, 0, sc.lines.Count - 1);
            if (sc.lines.Count > 0) StartCoroutine(CutsceneKit.Line(sc.shortName + ": " + sc.lines[i], 4f, new Color(0.7f, 0.85f, 1f)));
            ChildStageChanged?.Invoke(c);
        }

        /// <summary>Tốc độ hiện tại của một em (nhân với tốc độ gốc của AI).</summary>
        public float SpeedMultiplier(string key)
        {
            var c = Story.Child(key); if (c == null) return 1f;
            int idx = Story.children.IndexOf(c);
            var prev = Story.children[(idx + Story.children.Count - 1) % Story.children.Count];
            return Rage[key].Multiplier(Clock.Day, Children[key].Stage, Children[prev.key].Stage);
        }

        void RefreshCalendar()
        {
            if (calendar == null) return;
            bool show = Clock.Day >= 2;
            calendar.gameObject.SetActive(show);
            if (show) calendar.SetDay(Clock.Day);
        }

        // ---------------------------------------------------------------- ánh sáng ngày / đêm
        void CaptureNightLighting()
        {
            nightAmbient = RenderSettings.ambientLight; nightAmbientSky = RenderSettings.ambientSkyColor;
            nightAmbientEq = RenderSettings.ambientEquatorColor; nightAmbientGround = RenderSettings.ambientGroundColor;
            nightFog = RenderSettings.fogColor; nightFogDensity = RenderSettings.fogDensity; nightMode = RenderSettings.ambientMode;
            if (sky != null) { nightSkyIntensity = sky.intensity; nightSkyColor = sky.color; }
        }

        void ApplyLighting(float k)
        {
            // Môi trường kiểu Skybox không nhận màu → ban ngày chuyển sang Trilight, đêm trả lại như cũ
            RenderSettings.ambientMode = k > 0.001f && nightMode == UnityEngine.Rendering.AmbientMode.Skybox ? UnityEngine.Rendering.AmbientMode.Trilight : nightMode;
            // Ánh sáng đêm của scene gần như đen → ban ngày dùng màu tuyệt đối (trời xám), không nhân hệ số
            RenderSettings.ambientLight = Color.Lerp(nightAmbient, daySky, k);
            RenderSettings.ambientSkyColor = Color.Lerp(nightAmbientSky, daySky, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(nightAmbientEq, dayEquator, k);
            RenderSettings.ambientGroundColor = Color.Lerp(nightAmbientGround, dayGround, k);
            RenderSettings.fogColor = Color.Lerp(nightFog, dayFogColor, k);
            RenderSettings.fogDensity = Mathf.Lerp(nightFogDensity, dayFogDensity, k);
            if (sky != null)
            {
                sky.intensity = Mathf.Lerp(nightSkyIntensity, Mathf.Max(nightSkyIntensity, 0.55f), k);
                sky.color = Color.Lerp(nightSkyColor, new Color(0.82f, 0.85f, 0.9f), k);
            }
        }

        // ---------------------------------------------------------------- lưu / nạp
        public void Capture(SaveData d)
        {
            if (!Active) return;
            d.cycleDay = Clock.Day; d.cycleMinute = Clock.Minute; d.cycleLost = Clock.IsLost;
            d.childStates = Children.Select(kv => kv.Key + "=" + kv.Value.Serialize()).ToList();
            d.counterLeft = Charges.Left; d.cycleDeaths = Deaths;
            d.dreamsSeen = dreamsSeen.ToList();
            d.zoneRage = Story.children.Select(c => Rage[c.key].Accumulated).ToArray();
        }

        public void Restore(SaveData d)
        {
            if (!Active || d == null || d.ModeValue != GameMode.FiveDays) return;
            Clock.Set(d.cycleDay, d.cycleMinute, d.cycleLost);
            foreach (var s in d.childStates)
            {
                int eq = s.IndexOf('=');
                if (eq > 0 && Children.TryGetValue(s.Substring(0, eq), out var c)) c.Deserialize(s.Substring(eq + 1));
            }
            Charges.Set(d.counterLeft); Deaths = d.cycleDeaths;
            dreamsSeen.Clear(); foreach (var k in d.dreamsSeen) dreamsSeen.Add(k);
            if (d.zoneRage != null) for (int i = 0; i < d.zoneRage.Length && i < Story.children.Count; i++) Rage[Story.children[i].key].Set(d.zoneRage[i]);
            dayK = dayTarget = Clock.IsNight ? 0f : 1f;
            ApplyLighting(dayK);
            RefreshCalendar();
            TeleportToBed(); // lưu chỉ xảy ra khi ngủ → nạp lại là tỉnh dậy trên giường
        }
    }
}
