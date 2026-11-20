using System.Collections;
using System.Linq;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Hồn ma trẻ con săn trong khu của mình (kịch bản v10): chỉ ban đêm, không rời khu; dùng bộ não FSM thuần
    /// <see cref="HousekeeperBrain"/> (Tuần tra / Nghi ngờ / Săn / Choáng / Bắt / Kiểm tra chỗ trốn).
    /// Món khắc chế làm em dừng lại (hoặc biến mất — Rosie); khi đã dịu (giai đoạn 2) và có kỷ vật thì hóa giải
    /// (trao kỷ vật tại em, hoặc làm hành động ở một chỗ — xem <see cref="ChildGhostConfig.resolveWhere"/>).
    /// Giai đoạn 3 thì thôi săn; giai đoạn 4 em đứng chờ trên bậc thềm Nhà Hale.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ChildGhostAI : MonoBehaviour, IInteractable
    {
        [SerializeField] private string childKey = "ollie";
        [SerializeField] private ChildGhostConfig config;
        [SerializeField] private Transform[] waypoints = new Transform[0];
        [SerializeField] private Animator animator;
        [SerializeField] private Transform head;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private ChildZone zone = new ChildZone();
        [Tooltip("Chỗ đứng chờ trên bậc thềm Nhà Hale khi em đã sẵn sàng siêu thoát")]
        [SerializeField] private Transform porch;
        [SerializeField] private AudioSource loopSource;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private AudioClip screamClip;
        [SerializeField] private AudioClip sobClip;

        public string Key => childKey;
        public HousekeeperState State => brain != null ? brain.State : HousekeeperState.Patrol;
        public bool Present { get; private set; }
        public ChildZone Zone => zone;
        public ChildGhostConfig Config => config;

        NavMeshAgent agent; HousekeeperBrain brain; PlayerController player; Transform cam;
        int wp; float detectT, voiceT, absentUntil, stunnedAt = -99f, rushUntil; Perception per; bool killing, bowing, onPorch;
        static readonly int SpeedId = Animator.StringToHash("Speed");

        public void Configure(string key, ChildGhostConfig cfg, Transform[] wps, Animator anim, Transform headT, Transform visual, ChildZone z, Transform porchPoint,
                              AudioSource loopSrc, AudioSource voiceSrc, AudioClip scream, AudioClip sob)
        {
            childKey = key; config = cfg; waypoints = wps; animator = anim; head = headT; visualRoot = visual; zone = z; porch = porchPoint;
            loopSource = loopSrc; voiceSource = voiceSrc; screamClip = scream; sobClip = sob;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            brain = new HousekeeperBrain(config.loseSightTime, config.searchTime.x, config.searchTime.y, 3f, config.counterStun,
                                         0f, config.killRange, config.hidingInspectTime, childKey.GetHashCode());
            int floor2 = NavMesh.GetAreaFromName("Floor2");
            if (floor2 >= 0)
            {
                if (config.navRule == ChildGhostConfig.NavRule.GroundFloorOnly) agent.areaMask = NavMesh.AllAreas & ~(1 << floor2); // không lên cầu thang
                else if (config.navRule == ChildGhostConfig.NavRule.Floor2Only) agent.areaMask = 1 << floor2;                        // không xuống cầu thang
            }
        }

        private void OnEnable() => DeathScreenManager.OnPlayerRespawned += OnRespawned;
        private void OnDisable()
        {
            DeathScreenManager.OnPlayerRespawned -= OnRespawned;
            if (FiveDaysDirector.Instance != null) FiveDaysDirector.Instance.Chimed -= OnChime;
        }

        private void Start()
        {
            SetPresent(false); // FiveDaysDirector có thể Start sau; Update tự bỏ qua khi không ở chế độ Năm Ngày
            if (FiveDaysDirector.Instance != null && config.rushOnChime) FiveDaysDirector.Instance.Chimed += OnChime;
        }

        ChildProgress Progress => FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.Child(childKey) : null;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            var c = Progress;
            if (c == null) return;

            // Giai đoạn 4: đứng chờ trên bậc thềm Nhà Hale (không săn, không tương tác)
            bool wantPorch = c.Stage == ChildStage.Ready && porch != null && !bowing;
            if (wantPorch != onPorch) SetPorch(wantPorch);
            if (onPorch) { Animate(); return; }

            bool want = GameFlow.IsPlaying && d.Clock.IsNight && c.Stage < ChildStage.Helping && Time.time >= absentUntil || bowing;
            if (want != Present) SetPresent(want);
            if (!Present || killing || bowing) { Animate(); return; }
            if (player == null) { player = FindFirstObjectByType<PlayerController>(); cam = player != null && player.playerCamera != null ? player.playerCamera : null; if (player == null) return; }

            detectT -= Time.deltaTime;
            if (detectT <= 0f) { detectT = config.detectInterval; Sense(); }
            var prev = brain.State;
            var s = brain.Tick(Time.deltaTime, per);
            per.heardNoise = false;
            if (s != prev && s == HousekeeperState.Hunt) PlayVoice(0);
            Move(s);
            Animate();
            if (s == HousekeeperState.Kill && !killing) StartCoroutine(Catch());
        }

        bool PlayerInZone() => zone.Contains(player.transform.position);

        void Sense()
        {
            var p = player.transform.position;
            var eye = head != null ? head.position : transform.position + Vector3.up * 1.1f;
            var target = cam != null ? cam.position : p + Vector3.up * 1.6f;
            float dist = Vector3.Distance(transform.position, p);
            bool inZone = PlayerInZone();
            bool lit = cam != null && cam.GetComponentsInChildren<Light>().Any(l => l.enabled && l.type == LightType.Spot && l.intensity > 0.05f);
            float range = lit ? config.sightLit : config.sightDark;
            var to = target - eye;
            bool rushing = Time.time < rushUntil;
            bool see = inZone && (rushing || dist <= range && Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z)) <= config.fieldOfView * 0.5f
                       && !Physics.Raycast(eye, to.normalized, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore));
            float spd = player.HorizontalSpeed;
            bool heard = inZone && ((spd > 4.5f && dist < config.hearRunRange) || (spd > 0.5f && dist < config.hearWalkRange));
            per.seesPlayer = see;
            per.heardNoise |= heard;
            per.flashlightOnFace = false;
            per.playerReachable = inZone;
            per.distanceToPlayer = dist;
            var hs = HidingSpot.Current;
            per.playerHidden = hs != null;
            per.sawPlayerHide = hs != null && hs.SeenEntering;
            per.arrivedAtTarget = !agent.pathPending && agent.remainingDistance < 0.7f;
            if (heard || see) lastNoise = p;
        }
        Vector3 lastNoise;

        /// <summary>Đồng hồ lớn điểm chuông: Henry lao thẳng tới chỗ người chơi (nếu người chơi đang ở tầng 2).</summary>
        void OnChime()
        {
            if (!Present || killing || bowing || player == null || !PlayerInZone()) return;
            if (brain.State == HousekeeperState.Stunned) return;
            rushUntil = Time.time + 6f;
            PlayVoice(0);
        }

        void Move(HousekeeperState s)
        {
            if (!agent.isOnNavMesh) return;
            var d = FiveDaysDirector.Instance;
            float mult = d != null ? d.SpeedMultiplier(childKey) : 1f;
            if (d != null && d.IsRaining && config.rainSpeedFactor != 1f) mult *= config.rainSpeedFactor;
            switch (s)
            {
                case HousekeeperState.Patrol:
                    agent.isStopped = false; agent.speed = config.patrolSpeed * mult;
                    if (waypoints.Length > 0 && (!agent.hasPath || agent.remainingDistance < 0.6f))
                    { wp = (wp + 1) % waypoints.Length; agent.SetDestination(waypoints[wp].position); }
                    break;
                case HousekeeperState.Suspicious:
                    agent.isStopped = false; agent.speed = config.suspiciousSpeed * mult;
                    agent.SetDestination(zone.Clamp(lastNoise));
                    break;
                case HousekeeperState.Hunt:
                    agent.isStopped = false; agent.speed = config.huntSpeed * mult * Difficulty.HuntSpeed * (Time.time < rushUntil ? 1.25f : 1f);
                    agent.SetDestination(zone.Clamp(player.transform.position));
                    break;
                case HousekeeperState.Inspect:
                    agent.isStopped = false; agent.speed = config.suspiciousSpeed * mult;
                    if (HidingSpot.Current != null && HidingSpot.Current.OutPoint != null) agent.SetDestination(HidingSpot.Current.OutPoint.position);
                    break;
                default:
                    agent.isStopped = true;
                    break;
            }
        }

        void Animate()
        {
            if (animator == null) return;
            float scale = Mathf.Max(0.1f, config.bodyScale);
            bool moving = Present && !onPorch && agent.enabled && agent.isOnNavMesh;
            animator.SetFloat(SpeedId, moving ? agent.velocity.magnitude / scale : 0f, 0.15f, Time.deltaTime);
            if (loopSource != null) loopSource.volume = Present && !onPorch ? Mathf.MoveTowards(loopSource.volume, 0.8f, Time.deltaTime) : 0f;
        }

        void SetPresent(bool on)
        {
            Present = on;
            if (visualRoot != null) visualRoot.gameObject.SetActive(on);
            foreach (var c in GetComponents<Collider>()) c.enabled = on;
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = !on;
            if (loopSource != null) { if (on && !loopSource.isPlaying) loopSource.Play(); else if (!on) loopSource.Stop(); }
            if (on)
            {
                brain.ResetToPatrol();
                rushUntil = 0f;
                // xuất hiện ở điểm tuần tra xa người chơi nhất
                if (waypoints.Length > 0 && agent.enabled)
                {
                    var pp = player != null ? player.transform.position : transform.position;
                    var far = waypoints.OrderByDescending(w => (w.position - pp).sqrMagnitude).First();
                    agent.Warp(far.position); wp = System.Array.IndexOf(waypoints, far);
                }
            }
        }

        void SetPorch(bool on)
        {
            onPorch = on;
            if (on)
            {
                SetPresent(false);
                agent.enabled = false;
                transform.SetPositionAndRotation(porch.position, porch.rotation);
                if (visualRoot != null) visualRoot.gameObject.SetActive(true);
                Present = false;
            }
            else
            {
                if (visualRoot != null) visualRoot.gameObject.SetActive(false);
                agent.enabled = true;
            }
        }

        IEnumerator Catch()
        {
            killing = true;
            agent.isStopped = true;
            if (voiceSource != null && screamClip != null) voiceSource.PlayOneShot(screamClip);
            var look = player.transform.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            player.SetControlEnabled(false);
            GameEvents.RaisePlayerCaught();
            yield return new WaitForSeconds(0.35f);
            if (FiveDaysDirector.Instance != null) FiveDaysDirector.Instance.LastCatcher = childKey;
            if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.TriggerJumpscareSequence();
        }

        void OnRespawned()
        {
            killing = false;
            if (brain == null) return;
            brain.ResetToPatrol();
            absentUntil = Time.time + 8f; // người chơi vừa tỉnh dậy trên giường — em biến đi một lúc
            if (!onPorch) SetPresent(false); // tỉnh dậy là một khoảng thời gian khác — em xuất hiện lại ở điểm xa khi Update bật lại
        }

        void PlayVoice(int stageLine)
        {
            var sd = FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.Story?.Child(childKey) : null;
            if (sd != null && sd.lines.Count > stageLine && Time.time > voiceT)
            {
                BlackwoodHUD.Subtitle(sd.shortName + ": " + StoryText.Line(sd, stageLine), 3f);
                ChildVoice.Play(childKey, stageLine);
                voiceT = Time.time + 12f;
            }
        }

        // ---------------------------------------------------------------- tương tác: món khắc chế + trao kỷ vật
        bool StunnedByCounter => brain.State == HousekeeperState.Stunned;

        bool CanGiveRelic(ChildProgress c) =>
            config.resolveWhere == ChildGhostConfig.ResolveWhere.AtGhost && StunnedByCounter && c.Stage == ChildStage.Calmed && c.HasRelic && c.CounterUsedTonight
            && Time.time - stunnedAt >= config.resolveDelay;

        bool HasCounterNow(FiveDaysDirector d, ChildProgress c) =>
            c.HasCounterItem && (string.IsNullOrEmpty(config.counterConsumes) || d.Items.Has(config.counterConsumes));

        public string Prompt
        {
            get
            {
                var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
                if (d == null || c == null || sd == null) return "";
                if (CanGiveRelic(c)) return string.Format(T.Get("cycle.give_relic"), sd.shortName, StoryText.Relic(sd));
                if (StunnedByCounter && c.Stage == ChildStage.Calmed && c.HasRelic && config.resolveDelay > 0f)
                    return string.Format(T.Get("cycle.sit_with"), sd.shortName);
                var ch = d.ChargesFor(childKey);
                if (HasCounterNow(d, c) && ch != null) return string.Format(T.Get("cycle.counter_left"), StoryText.Counter(sd), ch.Left);
                return "";
            }
        }

        public bool CanInteract()
        {
            var d = FiveDaysDirector.Instance; var c = Progress;
            if (d == null || c == null || !Present || killing || bowing) return false;
            if (CanGiveRelic(c)) return true;
            var ch = d.ChargesFor(childKey);
            return HasCounterNow(d, c) && ch != null && ch.Left > 0 && !StunnedByCounter;
        }

        public void Interact()
        {
            var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
            if (d == null || c == null || sd == null) return;
            if (CanGiveRelic(c) && c.TryResolve(d.Clock.IsNight))
            {
                Resolved(d, c);
                return;
            }
            var ch = d.ChargesFor(childKey);
            if (ch == null || !ch.TryUse()) return;
            if (!string.IsNullOrEmpty(config.counterConsumes)) d.Items.Take(config.counterConsumes);
            // Món khắc chế: em tỉnh lại chốc lát — có tác dụng từ giai đoạn 2; giai đoạn 1 em chỉ khựng lại
            bool effective = c.ApplyCounter(d.Clock.IsNight);
            if (voiceSource != null && sobClip != null) voiceSource.PlayOneShot(sobClip);
            BlackwoodHUD.Subtitle(effective ? StoryText.CounterEffect(sd) : T.Get("cycle.counter_weak"), 4.5f);
            if (config.counterEffect == ChildGhostConfig.CounterEffect.Vanish)
            {
                absentUntil = Time.time + (effective ? config.counterStun : config.counterStun * 0.4f);
                SetPresent(false);
            }
            else
            {
                brain.OnCombTaken();
                stunnedAt = Time.time;
                agent.isStopped = true;
            }
        }

        /// <summary>Gọi khi em lên giai đoạn 3 (tại em hoặc tại chỗ hóa giải).</summary>
        public void Resolved(FiveDaysDirector d, ChildProgress c)
        {
            if (config.wishGivenOnResolve) c.TakeWishItem(); // Henry đưa vỏ ốc ngay khi được hóa giải
            if (Present) StartCoroutine(Bow());
            d.NotifyStage(c);
            if (config.wishGivenOnResolve) BlackwoodHUD.Toast(string.Format(T.Get("cycle.received"), StoryText.WishItem(d.Story.Child(childKey))));
        }

        IEnumerator Bow()
        {
            bowing = true;
            agent.isStopped = true;
            yield return new WaitForSeconds(6f);
            bowing = false; // Update tự ẩn em vì giai đoạn ≥ 3
        }
    }
}
