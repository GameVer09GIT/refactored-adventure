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
        [Tooltip("Nội dung chỉ thuộc chiến dịch cũ (bàn thờ nến, kỷ vật cũ, bài chú…) — tắt khi chơi Năm Ngày")]
        [SerializeField] private GameObject[] classicOnly = new GameObject[0];
        [Tooltip("Nội dung chỉ thuộc chế độ Năm Ngày (ngoài BW_Children) — tắt khi chơi chiến dịch cũ")]
        [SerializeField] private GameObject[] fiveDaysOnly = new GameObject[0];
        [Header("Hai con quái (v11)")]
        [Tooltip("Lãnh thổ Bà Peake: hai tầng dinh thự + hầm Nhà Hale/Đường Hầm Thợ Xây")]
        [SerializeField] private ChildZone peakeTerritory = new ChildZone();
        [Tooltip("Điểm tuần tra của Bà Peake ở chế độ Năm Ngày (cả hai tầng + dưới đất)")]
        [SerializeField] private Transform[] peakeWaypoints = new Transform[0];
        [Tooltip("Phòng Trẻ Em tầng 2 — mỗi lần đồng hồ lớn điểm chuông bà lên kiểm tra")]
        [SerializeField] private Transform childrensRoom;
        [Tooltip("Vùng chơi (ngoài vùng này là màn sương — khu của Annie)")]
        [SerializeField] private Bounds playArea = new Bounds(new Vector3(75f, 10f, -27.5f), new Vector3(150f, 60f, 165f));

        public bool Active { get; private set; }
        /// <summary>Chế độ Ác Mộng (v11 §13): quái +15%, chết mất phần còn lại của đêm, thua là thua hoàn toàn.</summary>
        public bool Nightmare { get; private set; }
        /// <summary>Ký ức các ván trước (chế độ Thường).</summary>
        public LoopMemory Loop { get; private set; } = new LoopMemory();
        public const float NightmareMonsterBonus = 1.15f;
        /// <summary>Co-op: quái nhanh hơn 10% (v11 COOP.kid_speed_bonus).</summary>
        public const float CoopMonsterBonus = 0.1f;
        /// <summary>Đọc ghi chú ván trước: mỗi em đã biết tên được tính thêm 1 manh mối ★ (có thể lên giai đoạn 2 ngay).</summary>
        public void ApplyLoopNote()
        {
            Items.Add(CycleInventory.LoopNoteRead);
            Loop.ApplyTo(Children.Values);
            foreach (var c in Children.Values) if (c.Reevaluate()) NotifyStage(c);
        }
        public GameClock Clock { get; private set; }
        /// <summary>Túi đồ (xà beng, đèn bão, can dầu, chai…).</summary>
        public CycleInventory Items { get; } = new CycleInventory();
        public LanternFuel Fuel { get; } = new LanternFuel();
        readonly Dictionary<string, CounterCharges> charges = new Dictionary<string, CounterCharges>();
        /// <summary>Lượt món khắc chế của một em trong đêm (mỗi món 3 lần, hồi lúc bình minh — Luật 5).</summary>
        public CounterCharges ChargesFor(string key) => charges.TryGetValue(key, out var c) ? c : null;
        /// <summary>Mưa to lúc nửa đêm (00:00–03:00) — dịp hóa giải Rosie (§7).</summary>
        public bool IsRaining => Active && Clock.Phase == DayPhase.Midnight;
        /// <summary>Số em đã sẵn sàng siêu thoát (mỗi em tắt một dấu ấn, đứt một sợi xích).</summary>
        public int ReadyCount => Children.Values.Count(c => c.Stage >= ChildStage.Ready);
        /// <summary>Đồng hồ lớn tầng 2 vừa điểm chuông (15 phút game một lần, chỉ ban đêm, tới khi Henry được hóa giải).</summary>
        public event Action Chimed;
        public static void SetClassicOnly(FiveDaysDirector d, GameObject[] classic, GameObject[] fiveDays) { d.classicOnly = classic; d.fiveDaysOnly = fiveDays; }
        public static void SetMonsters(FiveDaysDirector d, ChildZone peakeZone, Transform[] peakeWps, Transform kidsRoom, Bounds play)
        { d.peakeTerritory = peakeZone; d.peakeWaypoints = peakeWps; d.childrensRoom = kidsRoom; d.playArea = play; }
        /// <summary>Phút game còn lại tới lần đồng hồ lớn điểm chuông kế tiếp.</summary>
        public float MinutesToChime => Active ? ClockChime.Interval - Mathf.Repeat(Clock.Minute, ClockChime.Interval) : 99f;
        /// <summary>Đêm cuối (cả 5 em sẵn sàng): Bà Peake thôi săn, con quỷ về Sảnh Tế.</summary>
        /// <summary>Số cuộn băng của Julian đã nghe (0..7).</summary>
        public int TapesHeard { get { int n = 0; for (int i = 0; i < CycleInventory.TapeCount; i++) if (Items.Has(CycleInventory.Tape(i))) n++; return n; } }
        /// <summary>Đã đọc trang đầu nhật ký Bà Peake (ở trại Julian).</summary>
        public bool DiaryFirstPageRead => Items.Has(CycleInventory.DiaryFirst);
        /// <summary>Nhật ký bà Peake có 7 trang: trang đầu (trại Nhà Hale), 5 trang theo ngày mất của các em (manh mối "Nhật ký…"), trang 23/12 trước cửa Sảnh Tế.</summary>
        public const int DiaryPageCount = 7;
        public int DiaryPagesRead
        {
            get
            {
                int n = (DiaryFirstPageRead ? 1 : 0) + (Items.Has(CycleInventory.DiaryLast) ? 1 : 0);
                foreach (var sd in Story.children)
                {
                    int i = sd.clues.FindIndex(x => x.where != null && x.where.StartsWith("Nhật ký"));
                    if (i >= 0 && Children.TryGetValue(sd.key, out var c) && c.CluesRead.Contains(i)) n++;
                }
                return n;
            }
        }
        public void CheckDiary() { if (DiaryPagesRead >= DiaryPageCount) AchievementService.Unlock("v11_chronicler"); }

        // "Không một tiếng động": ở trong lãnh thổ Bà Peake ≥ 2 phút trong một đêm mà bà không phát hiện lần nào
        const float SilentNightSeconds = 120f;
        float silentInside; bool noticedTonight;
        PlayerController player;
        public bool FinalNightUnderway => Active && Children.Count > 0 && ReadyCount >= Children.Count;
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
                foreach (var go in fiveDaysOnly) if (go != null) go.SetActive(false);
                enabled = false; return;
            }
            Story = gm.Story;
            Nightmare = GameFlow.PendingNightmare;
            Loop = LoopMemoryStore.Load();
            Clock = BuildClock();
            foreach (var c in Story.children)
            {
                Children[c.key] = new ChildProgress(c.key); Rage[c.key] = new ZoneRage();
                charges[c.key] = new CounterCharges(Story.rules.counterUsesPerNight);
            }
            foreach (var go in classicOnly) if (go != null) go.SetActive(false);
            // Chỉ ngủ mới lưu (§7) → điểm lưu tự động của chiến dịch cũ không chạy
            foreach (var cp in FindObjectsByType<Checkpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)) cp.enabled = false;
            // Chuỗi sự kiện của chiến dịch cũ không chạy: cửa chính không sập khóa, cửa cầu thang/cửa sau mở được, két dùng mã 1924
            foreach (var st in FindObjectsByType<Interaction.StoryTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None)) st.enabled = false;
            foreach (var gl in FindObjectsByType<GateLoopSequence>(FindObjectsInactive.Include, FindObjectsSortMode.None)) gl.enabled = false;
            foreach (var door in FindObjectsByType<Interaction.DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)) door.Unlock();
            foreach (var safe in FindObjectsByType<Puzzles.SafeKeypad>(FindObjectsInactive.Include, FindObjectsSortMode.None)) safe.SetCode("1924");

            // v11: Bà Peake săn trong nhà + dưới đất, chỉ ban đêm (tới đêm cuối khi các em gọi tên bà)
            foreach (var hk in FindObjectsByType<AI.HousekeeperAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                hk.gameObject.SetActive(true);
                var hkRef = hk;
                hk.StateChanged += (from, to) => { if (Clock.IsNight && (to == AI.HousekeeperState.Suspicious || to == AI.HousekeeperState.Hunt)) noticedTonight = true; };
                hk.EnterFiveDays(peakeWaypoints, p => peakeTerritory.Contains(p), () => Clock.IsNight && !FinalNightUnderway && !busy, MonsterSpeed,
                                 () => { var pc = FindFirstObjectByType<PlayerController>(); LastCatcher = pc != null ? ZoneKidAt(pc.transform.position) : null; });
                Chimed += () => { if (childrensRoom != null) hkRef.Summon(childrensRoom.position); };
            }
            // chỉ tắt component (GameObject của nó dùng chung với menu chính/HUD — tắt cả object sẽ làm menu không khởi động)
            foreach (var ot in FindObjectsByType<UI.ObjectiveTracker>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ot.enabled = false;

            CaptureNightLighting();
            dayK = dayTarget = Clock.IsNight ? 0f : 1f;
            ApplyLighting(dayK);
            DeathScreenManager.OnPlayerDied += OnDied;
            RefreshCalendar();
        }

        GameClock BuildClock()
        {
            var mins = Story.dayTimeline.Select(p => p.realMinutes).ToList();
            var normal = Story.difficulty.Find(d => d.name == "Thường");
            // Ác Mộng dùng dòng cuối bảng độ khó (ngày 5 phút, đêm 25 phút); còn lại theo Dễ/Thường trong Cài đặt
            int idx = Nightmare ? Story.difficulty.Count - 1 : Mathf.Clamp(Difficulty.Level, 0, Mathf.Max(0, Story.difficulty.Count - 2));
            var pick = Story.difficulty.Count > 0 ? Story.difficulty[Mathf.Clamp(idx, 0, Story.difficulty.Count - 1)] : null;
            float dayScale = normal != null && pick != null ? (float)pick.dayMinutes / normal.dayMinutes : 1f;
            float nightScale = normal != null && pick != null ? (float)pick.nightMinutes / normal.nightMinutes : 1f;
            return new GameClock(Story.days, mins, dayScale, nightScale);
        }

        private void Update()
        {
            if (!Active || !GameFlow.IsPlaying || busy) return;
            events.Clear();
            float before = Clock.Minute;
            Clock.Advance(Time.deltaTime, events);
            Handle(events);
            if (Clock.IsNight && ClockChime.Crossed(before, Clock.Minute) && Child("henry") is ChildProgress h && h.Stage < ChildStage.Helping) Chimed?.Invoke();
            JulianMimic();
            if (Clock.IsNight && !FinalNightUnderway)
            {
                if (player == null) player = FindFirstObjectByType<PlayerController>();
                if (player != null && peakeTerritory.Contains(player.transform.position)) silentInside += Time.deltaTime;
            }
            Horror.StormDirector.RainBoost = Mathf.MoveTowards(Horror.StormDirector.RainBoost, IsRaining ? 1.8f : 1f, Time.deltaTime * 0.1f);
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
                        if (silentInside >= SilentNightSeconds && !noticedTonight) AchievementService.Unlock("v11_silent");
                        silentInside = 0f; noticedTonight = false;
                        foreach (var c in Children.Values) c.OnDawn();
                        foreach (var c in charges.Values) c.OnDawn();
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
            // co-op: hỏi chủ phòng — chỉ ngủ khi cả hai cùng ở cạnh giường
            if (Net.CoopSession.Active) { Net.CoopWorldSync.Instance?.RequestSleep(); return; }
            StartCoroutine(SleepRoutine());
        }

        public bool NearBed(Vector3 p, float range) => bedSpawn != null && Vector3.Distance(p, bedSpawn.position) <= range;

        /// <summary>Co-op: cả hai cùng ngủ. Máy chủ chuyển buổi và lưu; máy khách chỉ tối màn hình, đồng hồ theo máy chủ.</summary>
        public void CoopSleep(bool authority)
        {
            if (!Active || busy) return;
            StartCoroutine(CoopSleepRoutine(authority));
        }

        IEnumerator CoopSleepRoutine(bool authority)
        {
            busy = true;
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) pc.SetControlEnabled(false);
            yield return CutsceneKit.Fade(1f, 1.2f);
            if (authority)
            {
                events.Clear();
                Clock.Sleep(events);
                dayK = dayTarget = Clock.IsNight ? 0f : 1f;
                ApplyLighting(dayK);
                yield return CutsceneKit.Wait(0.8f);
                Handle(events);
                if (!Clock.IsLost) GameManager.Instance?.SaveNow(false);
            }
            else yield return CutsceneKit.Wait(1.6f); // chờ đồng hồ máy chủ tới
            if (!Clock.IsLost)
            {
                BlackwoodHUD.Toast(T.Get("cycle.slept"));
                yield return CutsceneKit.Fade(0f, 1.2f);
                if (pc != null) pc.SetControlEnabled(true);
            }
            busy = false;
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
        public bool IsWaking => waking;
        // Một lần bị bắt có thể phát sự kiện chết nhiều lần (nhiều hệ thống cùng gọi màn hù) → chỉ tỉnh dậy một lần
        void OnDied()
        {
            if (!Active || Clock.IsLost || waking) return;
            waking = true;
            StartCoroutine(Net.CoopSession.Active ? CoopWakeRoutine() : WakeRoutine());
        }

        /// <summary>
        /// Co-op (v11 COOP.dead_player_wakes_in_bed_same_night): người bị giết tỉnh lại ở giường ngay trong đêm, không mất giờ;
        /// báo cho chủ phòng — cả hai cùng bị giết trong một đêm thì mới mất đêm (<see cref="CoopNightLost"/>).
        /// </summary>
        IEnumerator CoopWakeRoutine()
        {
            yield return new WaitForSeconds(2.4f);
            if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.RespawnNow();
            yield return null;
            CutsceneKit.SetFade(1f);
            TeleportToBed();
            if (!string.IsNullOrEmpty(LastCatcher) && Rage.TryGetValue(LastCatcher, out var r)) { r.Add(ZoneRage.CaughtPlayer); Children[LastCatcher].NoteCaught(); }
            if (GameManager.Instance != null) GameManager.Instance.Sanity = 60f;
            Net.CoopWorldSync.Instance?.ReportDeath();
            var catcher = !string.IsNullOrEmpty(LastCatcher) ? Story.Child(LastCatcher) : null;
            if (catcher != null && dreamsSeen.Add(catcher.key)) yield return CutsceneKit.Line(catcher.dream, 5f, new Color(0.75f, 0.8f, 0.9f));
            yield return CutsceneKit.Line(T.Get("coop.you_fell"), 3.6f);
            if (Net.CoopWorldSync.ConsumeNightLostNotice()) yield return CutsceneKit.Line(T.Get("coop.night_lost"), 3.6f, new Color(0.85f, 0.3f, 0.25f));
            LastCatcher = null;
            yield return CutsceneKit.Fade(0f, 1.5f);
            waking = false;
        }

        /// <summary>Co-op, máy chủ phòng: cả hai đã bị giết trong đêm → mất đêm như chơi đơn (+2 giờ, Ác Mộng thì tới sáng).</summary>
        public void CoopNightLost()
        {
            if (!Active || Clock.IsLost) return;
            Deaths++;
            events.Clear();
            if (Nightmare && Clock.IsNight) Clock.Sleep(events);
            else Clock.AddGameMinutes(Story.rules.deathCostsGameHours * 60f, events);
            Handle(events);
        }

        // ---------------------------------------------------------------- co-op: trạng thái dùng chung
        public bool InPeakeTerritory(Vector3 p) => peakeTerritory != null && peakeTerritory.Contains(p);
        public int CounterPerNight => charges.Values.Select(c => c.PerNight).DefaultIfEmpty(3).First();

        public Net.SharedState CaptureShared()
        {
            var s = new Net.SharedState();
            if (!Active) return s;
            foreach (var it in Items.Serialize()) { int eq = it.IndexOf('='); if (eq > 0 && int.TryParse(it.Substring(eq + 1), out var n)) s.Items[it.Substring(0, eq)] = n; }
            foreach (var kv in charges) s.Charges[kv.Key] = kv.Value.Left;
            foreach (var kv in Rage) s.Rage[kv.Key] = kv.Value.Accumulated;
            foreach (var kv in Children) s.Kids[kv.Key] = kv.Value.Serialize();
            return s;
        }

        public void ApplyShared(Net.SharedState s)
        {
            if (!Active || s == null) return;
            Items.Deserialize(s.Items.Select(kv => kv.Key + "=" + kv.Value));
            foreach (var kv in s.Charges) if (charges.TryGetValue(kv.Key, out var c)) c.Set(kv.Value);
            foreach (var kv in s.Rage) if (Rage.TryGetValue(kv.Key, out var r)) r.Set(kv.Value);
            foreach (var kv in s.Kids)
            {
                if (!Children.TryGetValue(kv.Key, out var c)) continue;
                var before = c.Stage;
                c.Deserialize(kv.Value);
                if (Items.Has(CycleInventory.LoopNoteRead)) Loop.ApplyTo(new[] { c });
                if (c.Stage > before) NotifyStage(c);
            }
        }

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
            // Ác Mộng: chết là mất phần còn lại của đêm (tỉnh dậy sáng hôm sau); Thường: +2 giờ
            if (Nightmare && Clock.IsNight) Clock.Sleep(events);
            else Clock.AddGameMinutes(Story.rules.deathCostsGameHours * 60f, events);
            dayK = dayTarget = Clock.IsNight ? 0f : 1f;
            ApplyLighting(dayK);
            // Giấc mơ của em vừa bắt mình (chỉ lần đầu)
            var catcher = !string.IsNullOrEmpty(LastCatcher) ? Story.Child(LastCatcher) : null;
            if (catcher != null && dreamsSeen.Add(catcher.key)) yield return CutsceneKit.Line(catcher.dream, 5f, new Color(0.75f, 0.8f, 0.9f));
            // Từ lần chết thứ 5: con quỷ thì thầm trong giấc mơ (một lần)
            if (Deaths == 5 && Story.demonLines.Count > 0)
            {
                float len = ChildVoice.PlayDemon(0);
                yield return CutsceneKit.Line(T.Get("cycle.demon") + ": " + StoryText.Demon(Story, 0), Mathf.Max(4.5f, len + 0.5f), new Color(0.75f, 0.1f, 0.1f));
            }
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
            // Không còn ai kéo người chơi về giường: con quỷ đứng cuối giường, năm em đứng quanh khóc (§11)
            int li = Mathf.Min(6, Story.demonLines.Count - 1); // câu "Năm ngày. Giống hệt cậu ta." (câu 7 là câu về Bà Peake ở Sảnh Tế)
            var line = li >= 0 ? Story.demonLines[li].text : "";
            yield return CutsceneKit.Line(T.Get("cycle.lost"), 4.5f, new Color(0.85f, 0.2f, 0.2f));
            if (!string.IsNullOrEmpty(line)) yield return CutsceneKit.Line(T.Get("cycle.demon") + ": " + StoryText.Demon(Story, li), 4.5f, new Color(0.75f, 0.1f, 0.1f));
            SaveSystem.Delete();
            SaveSystem.PendingLoad = null;
            if (!Nightmare && Net.CoopSession.Active)
            {
                // Co-op: cả hai cùng thua; mỗi máy vẫn ghi nhớ ván này (ghi chú của chính mình cho ván sau) rồi xem kết thua
                Loop.RecordLoss(Children.Values);
                LoopMemoryStore.Save(Loop);
            }
            else if (!Nightmare)
            {
                // Chế độ Thường: giấc mơ tua lại từ lúc tới cổng, những gì đã biết ở lại trong ngôi nhà
                Loop.RecordLoss(Children.Values);
                LoopMemoryStore.Save(Loop);
                yield return CutsceneKit.Line(T.Get("v11.loop.rewind"), 4.5f, new Color(0.8f, 0.82f, 0.9f));
                GameFlow.PendingCharacter = GameManager.Instance != null ? GameManager.Instance.Character : GameFlow.PendingCharacter;
                GameFlow.PendingMode = GameMode.FiveDays; GameFlow.PendingNightmare = false;
                GameFlow.PendingStart = StartMode.NewGame;
                UI.LoadingScreen.Load();
                yield break;
            }
            if (Narrative.EndingDirector.Instance != null) { Narrative.EndingDirector.Instance.Play(Narrative.EndingId.FiveDaysLost); yield break; }
            GameFlow.PendingStart = StartMode.None;
            UI.LoadingScreen.Load();
        }

        public Transform BedSpawn => bedSpawn;

        /// <summary>Co-op (máy khách): chỉnh đồng hồ theo máy chủ phòng; đổi ngày thì cập nhật lịch.</summary>
        public void ApplyNetClock(int day, float minute, bool lost)
        {
            if (!Active || Clock == null) return;
            bool dayChanged = Clock.Day != day, wasLost = Clock.IsLost, wasNight = Clock.IsNight;
            Clock.Set(day, minute, lost);
            if (dayChanged) { RefreshCalendar(); ShowClock(); }
            // đồng hồ nhảy qua đêm/ngày (máy chủ ngủ, mất đêm): đổi ánh sáng ngay
            if (wasNight != Clock.IsNight) { dayK = dayTarget = Clock.IsNight ? 0f : 1f; ApplyLighting(dayK); }
            // hết năm ngày ở máy chủ → máy này cũng thua (v11: một người ở lại tới hết ngày thứ năm thì cả hai cùng thua)
            if (lost && !wasLost) StartCoroutine(LoseRoutine());
        }
        /// <summary>Cắt cảnh kết: bật ánh sáng ban ngày ngay (Update không chạy khi game không ở trạng thái Playing).</summary>
        public void ForceDaylight() { dayK = dayTarget = 1f; ApplyLighting(1f); }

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
            if (sc.lines.Count > 0) Say(sc.shortName + ": " + StoryText.Line(sc, i), 4f);
            ChildVoice.Play(c.Key, i);
            ChildStageChanged?.Invoke(c);
            if (c.Stage == ChildStage.Calmed) AchievementService.Unlock("v11_called_name");
            if (c.Stage == ChildStage.Helping) AchievementService.Unlock("v11_free_" + c.Key);
            if (c.Stage == ChildStage.Ready) BlackwoodHUD.Toast(string.Format(T.Get("cycle.seal_off"), ReadyCount, Children.Count));
            if (c.Stage == ChildStage.Ready && ReadyCount >= Children.Count)
            {
                // Đêm cuối: các em gọi tên Bà Peake — bà ngừng săn
                Say(T.Get("v11n.peake_called"), 4f);
                if (Story.peakeLines.Count > 7) { Say(T.Get("v11n.peake_name") + ": " + StoryText.Peake(Story, 7), 4f); PeakeVoice.FinalNight(); }
            }
        }

        // ---------------------------------------------------------------- phụ đề xếp hàng (nhiều em đổi giai đoạn liền nhau không đè chữ)
        readonly Queue<(string text, float dur)> sayQueue = new Queue<(string, float)>();
        bool saying;

        /// <summary>Hiện một câu thoại bằng phụ đề HUD, nối đuôi các câu trước.</summary>
        public void Say(string text, float duration)
        {
            if (string.IsNullOrEmpty(text)) return;
            sayQueue.Enqueue((text, duration));
            if (!saying) StartCoroutine(SayLoop());
        }

        IEnumerator SayLoop()
        {
            saying = true;
            while (sayQueue.Count > 0)
            {
                var (t, d) = sayQueue.Dequeue();
                BlackwoodHUD.Subtitle(t, d);
                yield return new WaitForSecondsRealtime(d + 0.3f);
            }
            saying = false;
        }

        // ---------------------------------------------------------------- con quỷ nhại giọng Julian (từ đêm 3, trong sương)
        int mimicNight = -1; Horror.FogBoundary fogB;
        void JulianMimic()
        {
            if (!Clock.IsNight || Clock.Day < 3 || mimicNight == Clock.Day || Story.demonLines.Count < 2) return;
            if (fogB == null) fogB = FindFirstObjectByType<Horror.FogBoundary>();
            if (fogB == null || fogB.CurrentDistance < 1f) return;
            mimicNight = Clock.Day;
            // co-op + đồng đội cho phép: con quỷ nhại chính giọng đồng đội từ màn sương; không thì giọng Julian làm sẵn
            if (Net.CoopSession.Active && Voice.MicInput.Partner.Count > 0 && PlayPartnerMimic()) return;
            ChildVoice.PlayDemon(1);
            Say("???: " + StoryText.Demon(Story, 1), 3.5f);
        }

        /// <summary>Phát giọng đồng đội đã bị làm méo từ trong sương, phía ngược với chỗ đồng đội thật đang đứng.</summary>
        public bool PlayPartnerMimic()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc == null) return false;
            var partner = Net.NetAvatar.Remote;
            var away = partner != null ? pc.transform.position - partner.transform.position : -pc.transform.forward;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -pc.transform.forward;
            var at = pc.transform.position + away.normalized * 16f + Vector3.up * 1.4f;
            if (Voice.MimicPlayer.Play(at) <= 0f) return false;
            string who = partner != null ? Net.NetAvatar.CharacterName(partner.CharacterValue) : "?";
            Say(string.Format(T.Get("v11.mimic.partner"), who), 3.5f);
            return true;
        }

        // ---------------------------------------------------------------- khu của các em (v11: quái canh, tốc độ quái theo khu)
        ChildGhostAI[] wisps;

        /// <summary>Em có khu chứa điểm này (khu Annie = ngoài vùng chơi, trong màn sương). Null nếu ở khu an toàn.</summary>
        public string ZoneKidAt(Vector3 p)
        {
            if (wisps == null || wisps.Length == 0) wisps = FindObjectsByType<ChildGhostAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var w in wisps) if (w != null && w.Zone != null && w.Zone.Contains(p)) return w.Key;
            if (!playArea.Contains(new Vector3(p.x, playArea.center.y, p.z))) return "annie";
            return null;
        }

        /// <summary>Hệ số tốc độ của quái đang đứng ở điểm này (PHẦN 5.1): cộng dồn theo việc làm trong khu, +10% đêm 4–5, −15% ở khu em đã giải trói, trần +45%.</summary>
        public float MonsterSpeed(Vector3 p)
        {
            if (!Active) return 1f;
            var k = ZoneKidAt(p);
            float nm = (Nightmare ? NightmareMonsterBonus : 1f) * (Net.CoopSession.Active ? 1f + CoopMonsterBonus : 1f);
            if (k != null && Rage.TryGetValue(k, out var r) && Children.TryGetValue(k, out var c)) return r.MonsterMultiplier(Clock.Day, c.Stage) * nm;
            return (Clock.Day >= 4 ? 1f + ZoneRage.LateNights : 1f) * nm;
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
            d.cycleDay = Clock.Day; d.cycleMinute = Clock.Minute; d.cycleLost = Clock.IsLost; d.nightmare = Nightmare;
            d.childStates = Children.Select(kv => kv.Key + "=" + kv.Value.Serialize()).ToList();
            d.counterLeftPer = Story.children.Select(c => charges[c.key].Left).ToArray(); d.cycleDeaths = Deaths;
            d.cycleItems = Items.Serialize();
            d.cycleItems.Add("fuel=" + Mathf.CeilToInt(Fuel.Seconds));
            d.dreamsSeen = dreamsSeen.ToList();
            d.zoneRage = Story.children.Select(c => Rage[c.key].Accumulated).ToArray();
        }

        public void Restore(SaveData d)
        {
            if (!Active || d == null || d.ModeValue != GameMode.FiveDays) return;
            if (d.nightmare != Nightmare) { Nightmare = d.nightmare; Clock = BuildClock(); }
            Clock.Set(d.cycleDay, d.cycleMinute, d.cycleLost);
            foreach (var s in d.childStates)
            {
                int eq = s.IndexOf('=');
                if (eq > 0 && Children.TryGetValue(s.Substring(0, eq), out var c)) c.Deserialize(s.Substring(eq + 1));
            }
            if (d.counterLeftPer != null) for (int i = 0; i < d.counterLeftPer.Length && i < Story.children.Count; i++) charges[Story.children[i].key].Set(d.counterLeftPer[i]);
            Deaths = d.cycleDeaths;
            Items.Deserialize(d.cycleItems?.Where(x => !x.StartsWith("fuel=")));
            if (Items.Has(CycleInventory.LoopNoteRead)) Loop.ApplyTo(Children.Values);
            var fuel = d.cycleItems?.FirstOrDefault(x => x.StartsWith("fuel="));
            Fuel.Set(fuel != null && int.TryParse(fuel.Substring(5), out var fs) ? fs : 0f);
            dreamsSeen.Clear(); foreach (var k in d.dreamsSeen) dreamsSeen.Add(k);
            if (d.zoneRage != null) for (int i = 0; i < d.zoneRage.Length && i < Story.children.Count; i++) Rage[Story.children[i].key].Set(d.zoneRage[i]);
            dayK = dayTarget = Clock.IsNight ? 0f : 1f;
            ApplyLighting(dayK);
            RefreshCalendar();
            TeleportToBed(); // lưu chỉ xảy ra khi ngủ → nạp lại là tỉnh dậy trên giường
        }
    }
}
