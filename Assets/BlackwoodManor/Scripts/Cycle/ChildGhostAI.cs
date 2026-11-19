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
    /// Món khắc chế làm em dừng lại; khi đã dịu (giai đoạn 2) và có kỷ vật thì trao kỷ vật để hóa giải (giai đoạn 3: thôi săn).
    /// Tương tác (E) trực tiếp với em: rắc món khắc chế, rồi trao kỷ vật.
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
        [Tooltip("Khu săn trên mặt phẳng XZ (x = X, y = Z)")]
        [SerializeField] private Rect zone;
        [Tooltip("Khoảng độ cao (m) của khu săn")]
        [SerializeField] private Vector2 zoneY = new Vector2(9.5f, 14.5f);
        [SerializeField] private AudioSource loopSource;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private AudioClip screamClip;
        [SerializeField] private AudioClip sobClip;

        public string Key => childKey;
        public HousekeeperState State => brain != null ? brain.State : HousekeeperState.Patrol;
        public bool Present { get; private set; }

        NavMeshAgent agent; HousekeeperBrain brain; PlayerController player; Transform cam;
        int wp; float detectT, footT, absentUntil; Perception per; bool killing, bowing;
        static readonly int SpeedId = Animator.StringToHash("Speed");

        public void Configure(string key, ChildGhostConfig cfg, Transform[] wps, Animator anim, Transform headT, Transform visual, Rect zoneRect, Vector2 zoneHeights,
                              AudioSource loopSrc, AudioSource voiceSrc, AudioClip scream, AudioClip sob)
        {
            childKey = key; config = cfg; waypoints = wps; animator = anim; head = headT; visualRoot = visual; zone = zoneRect; zoneY = zoneHeights;
            loopSource = loopSrc; voiceSource = voiceSrc; screamClip = scream; sobClip = sob;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            brain = new HousekeeperBrain(config.loseSightTime, config.searchTime.x, config.searchTime.y, 3f, config.counterStun,
                                         0f, config.killRange, config.hidingInspectTime, childKey.GetHashCode());
            int floor2 = NavMesh.GetAreaFromName("Floor2");
            if (floor2 >= 0) agent.areaMask = NavMesh.AllAreas & ~(1 << floor2); // không lên cầu thang / tầng 2
        }

        private void OnEnable() => DeathScreenManager.OnPlayerRespawned += OnRespawned;
        private void OnDisable() => DeathScreenManager.OnPlayerRespawned -= OnRespawned;

        private void Start()
        {
            SetPresent(false); // FiveDaysDirector có thể Start sau; Update tự bỏ qua khi không ở chế độ Năm Ngày
        }

        ChildProgress Progress => FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.Child(childKey) : null;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            bool want = GameFlow.IsPlaying && d.Clock.IsNight && Progress != null && Progress.Stage < ChildStage.Helping && Time.time >= absentUntil || bowing;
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

        bool PlayerInZone()
        {
            var p = player.transform.position;
            return zone.Contains(new Vector2(p.x, p.z)) && p.y >= zoneY.x && p.y <= zoneY.y;
        }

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
            bool see = inZone && dist <= range && Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z)) <= config.fieldOfView * 0.5f
                       && !Physics.Raycast(eye, to.normalized, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore);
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

        void Move(HousekeeperState s)
        {
            if (!agent.isOnNavMesh) return;
            float mult = FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.SpeedMultiplier(childKey) : 1f;
            switch (s)
            {
                case HousekeeperState.Patrol:
                    agent.isStopped = false; agent.speed = config.patrolSpeed * mult;
                    if (waypoints.Length > 0 && (!agent.hasPath || agent.remainingDistance < 0.6f))
                    { wp = (wp + 1) % waypoints.Length; agent.SetDestination(waypoints[wp].position); }
                    break;
                case HousekeeperState.Suspicious:
                    agent.isStopped = false; agent.speed = config.suspiciousSpeed * mult;
                    agent.SetDestination(ClampToZone(lastNoise));
                    break;
                case HousekeeperState.Hunt:
                    agent.isStopped = false; agent.speed = config.huntSpeed * mult * Difficulty.HuntSpeed;
                    agent.SetDestination(ClampToZone(player.transform.position));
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

        Vector3 ClampToZone(Vector3 p) => new Vector3(Mathf.Clamp(p.x, zone.xMin + 0.5f, zone.xMax - 0.5f), p.y, Mathf.Clamp(p.z, zone.yMin + 0.5f, zone.yMax - 0.5f));

        void Animate()
        {
            if (animator == null) return;
            float scale = Mathf.Max(0.1f, config.bodyScale);
            animator.SetFloat(SpeedId, Present && agent.enabled ? agent.velocity.magnitude / scale : 0f, 0.15f, Time.deltaTime);
            if (loopSource != null) loopSource.volume = Present ? Mathf.MoveTowards(loopSource.volume, 0.8f, Time.deltaTime) : 0f;
        }

        void SetPresent(bool on)
        {
            Present = on;
            if (visualRoot != null) visualRoot.gameObject.SetActive(on);
            foreach (var c in GetComponents<Collider>()) c.enabled = on;
            if (agent.isOnNavMesh) agent.isStopped = !on;
            if (loopSource != null) { if (on && !loopSource.isPlaying) loopSource.Play(); else if (!on) loopSource.Stop(); }
            if (on)
            {
                brain.ResetToPatrol();
                // xuất hiện ở điểm tuần tra xa người chơi nhất
                if (waypoints.Length > 0 && agent.enabled)
                {
                    var pp = player != null ? player.transform.position : transform.position;
                    var far = waypoints.OrderByDescending(w => (w.position - pp).sqrMagnitude).First();
                    agent.Warp(far.position); wp = System.Array.IndexOf(waypoints, far);
                }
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
            SetPresent(false); // tỉnh dậy là một khoảng thời gian khác — em xuất hiện lại ở điểm xa khi Update bật lại
        }

        void PlayVoice(int stageLine)
        {
            var sd = FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.Story?.Child(childKey) : null;
            if (sd != null && sd.lines.Count > stageLine && Time.time > footT) { BlackwoodHUD.Subtitle(sd.shortName + ": " + sd.lines[stageLine], 3f); footT = Time.time + 12f; }
        }

        // ---------------------------------------------------------------- tương tác: món khắc chế + trao kỷ vật
        public string Prompt
        {
            get
            {
                var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
                if (d == null || c == null || sd == null) return "";
                if (brain.State == HousekeeperState.Stunned && c.Stage == ChildStage.Calmed && c.HasRelic && c.CounterUsedTonight)
                    return string.Format(T.Get("cycle.give_relic"), sd.shortName, sd.relic.name);
                if (c.HasCounterItem) return string.Format(T.Get("cycle.counter_left"), sd.counter.name, d.Charges.Left);
                return "";
            }
        }

        public bool CanInteract()
        {
            var d = FiveDaysDirector.Instance; var c = Progress;
            if (d == null || c == null || !Present || killing || bowing) return false;
            if (brain.State == HousekeeperState.Stunned && c.Stage == ChildStage.Calmed && c.HasRelic && c.CounterUsedTonight) return true;
            return c.HasCounterItem && d.Charges.Left > 0 && brain.State != HousekeeperState.Stunned;
        }

        public void Interact()
        {
            var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
            if (d == null || c == null || sd == null) return;
            if (brain.State == HousekeeperState.Stunned && c.TryResolve(d.Clock.IsNight))
            {
                StartCoroutine(Bow());
                d.NotifyStage(c);
                return;
            }
            if (!d.Charges.TryUse()) return;
            // Món khắc chế: em tỉnh lại chốc lát (quỳ xuống ôm nắm đất, khóc gọi mẹ) — có tác dụng từ giai đoạn 2
            bool effective = c.ApplyCounter(d.Clock.IsNight);
            brain.OnCombTaken();
            agent.isStopped = true;
            if (voiceSource != null && sobClip != null) voiceSource.PlayOneShot(sobClip);
            BlackwoodHUD.Subtitle(effective ? sd.counter.effect : T.Get("cycle.counter_weak"), 4f);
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
