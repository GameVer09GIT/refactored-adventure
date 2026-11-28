using System.Collections;
using System.Collections.Generic;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.DebugTools;
using Blackwood.Inventory;
using Blackwood.Horror;
using Blackwood.Interaction;
using Blackwood.Items;
using UnityEngine;
using UnityEngine.AI;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Con quỷ Blackwood ngoài trời và trong màn sương (kịch bản v11, PHẦN 5): bóng người rất cao mặc lễ phục, bước không tiếng động.
    /// Bị ánh đèn thu hút (bật đèn pin ngoài trời là nó thấy từ xa), nghe tiếng động lớn, trong sương luôn biết người chơi ở đâu.
    /// Không vào dinh thự / Nhà Hale / dưới đất trước đêm cuối; ban ngày rút vào sương; mưa to thì chậm; không bước vào vùng sáng
    /// đèn Rosie thắp; chuông bạc làm nó mất dấu 20 giây. Quyết định ở <see cref="DemonBrain"/> (test được).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class DemonAI : MonoBehaviour
    {
        public static DemonAI Instance { get; private set; }

        [SerializeField] private DemonConfig config;
        [SerializeField] private Transform[] waypoints = new Transform[0];
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform head;
        [Tooltip("Khối nhà nó không vào: dinh thự, Nhà Hale (dưới y 8 là khu ngầm — cũng không vào)")]
        [SerializeField] private Bounds[] indoors = new Bounds[0];
        [Tooltip("Chỗ trốn ngoài trời (trong kho dụng cụ, trong xe): tắt đèn mà đứng trong đó là nó mất dấu")]
        [SerializeField] private Bounds[] hideouts = new Bounds[0];
        [SerializeField] private Light aura;
        [SerializeField] private AudioSource loopSource, voiceSource;
        [SerializeField] private AudioClip twigClip, screamClip, detectClip;

        public DemonState State => brain != null ? brain.State : DemonState.Dormant;
        public bool Present => brain != null && brain.State != DemonState.Dormant;
        public Vector3 Velocity => agent != null && agent.enabled ? agent.velocity : Vector3.zero;

        NavMeshAgent agent; DemonBrain brain; PlayerController player; Transform cam; FlashlightItem flashlight; FogBoundary fog;
        int wp; float senseT, twigT, lastNoiseT = -99f; Vector3 noisePos, lastSeen; bool heardNoise, killing;
        [Tooltip("Đèn dọc đường Rosie thắp")] [SerializeField] private List<Light> lamps = new List<Light>();

        public void Configure(DemonConfig cfg, Transform[] wps, Transform visual, Transform headT, Bounds[] indoorBoxes, Bounds[] hideBoxes, Light auraLight,
                              AudioSource loop, AudioSource voice, AudioClip twig, AudioClip scream, AudioClip detect)
        {
            config = cfg; waypoints = wps; visualRoot = visual; head = headT; indoors = indoorBoxes; hideouts = hideBoxes; aura = auraLight;
            loopSource = loop; voiceSource = voice; twigClip = twig; screamClip = scream; detectClip = detect;
        }

        /// <summary>Đèn dọc đường Rosie thắp (sau khi em được giải trói) — nó không bước vào vùng sáng.</summary>
        public void SetLamps(IEnumerable<Light> ls) { lamps.Clear(); lamps.AddRange(ls); }

        // ---------------------------------------------------------------- co-op
        /// <summary>Co-op: AI của con quỷ đang chạy trên máy kia; máy này chỉ hiện theo dữ liệu mạng.</summary>
        public bool RemoteControlled { get; private set; }
        public float NetSpeed => agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
        public bool NetVisible => visualRoot != null && visualRoot.gameObject.activeSelf;
        public bool NetBusy => killing || State == DemonState.Chase || State == DemonState.Catch || State == DemonState.Investigate || State == DemonState.Search;

        public void SetRemoteControlled(bool on)
        {
            if (RemoteControlled == on) return;
            RemoteControlled = on;
            if (on) { if (agent.enabled) agent.enabled = false; }
            else
            {
                agent.enabled = true;
                if (NavMesh.SamplePosition(transform.position, out var h, 4f, NavMesh.AllAreas)) agent.Warp(h.position);
                brain?.Reset();
                Show(false);
            }
        }

        public void ApplyRemote(Vector3 pos, Quaternion rot, bool visible, bool chasing)
        {
            if (!RemoteControlled) return;
            if (NetVisible != visible) Show(visible);
            transform.SetPositionAndRotation(pos, rot);
            Animate(chasing ? DemonState.Chase : DemonState.Roam);
        }

        private void Awake()
        {
            Instance = this;
            agent = GetComponent<NavMeshAgent>();
            if (config == null) config = ScriptableObject.CreateInstance<DemonConfig>();
            brain = new DemonBrain(config.loseSightTime, config.searchTime.x, config.searchTime.y, config.catchRange, 1953);
            brain.Changed += OnChanged;
            agent.updateRotation = false;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
        private void OnEnable() { DeathScreenManager.OnPlayerRespawned += OnRespawned; GameEvents.NoiseEmitted += OnNoise; }
        private void OnDisable() { DeathScreenManager.OnPlayerRespawned -= OnRespawned; GameEvents.NoiseEmitted -= OnNoise; }
        private void Start() => Show(false);

        /// <summary>Có đang ngoài trời (không trong khối nhà nào, không dưới đất).</summary>
        public bool IsOutdoors(Vector3 p)
        {
            if (p.y < 8f) return false;
            foreach (var b in indoors) if (b.Contains(p)) return false;
            return true;
        }

        bool InLamp(Vector3 p)
        {
            foreach (var l in lamps)
                if (l != null && l.enabled && l.intensity > 0.1f && (new Vector2(l.transform.position.x - p.x, l.transform.position.z - p.z)).sqrMagnitude < config.lampAvoidRadius * config.lampAvoidRadius) return true;
            return false;
        }

        /// <summary>Annie đếm xong mà người chơi chưa quay lại: con quỷ hiện ra ngay sau lưng và bắt.</summary>
        public void Ambush()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player == null || killing) return;
            cam = player.playerCamera;
            var back = cam != null ? -cam.forward : -player.transform.forward; back.y = 0f; back.Normalize();
            var p = player.transform.position + back * 1.6f;
            if (!agent.enabled) agent.enabled = true;
            if (NavMesh.SamplePosition(p, out var h, 4f, NavMesh.AllAreas)) agent.Warp(h.position); else transform.position = p;
            brain.ForceCatch();
        }

        /// <summary>Dòng chẩn đoán cho chơi thử tự động.</summary>
        public string DebugLine()
        {
            if (player == null) return "no player";
            var pp = player.transform.position;
            string block = "";
            var eye = head != null ? head.position : transform.position + Vector3.up * 2.4f;
            var target = cam != null ? cam.position : pp + Vector3.up * 1.6f;
            var to = target - eye;
            int n = Physics.RaycastNonAlloc(eye, to.normalized, losBuf, to.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var t = losBuf[i].collider.transform; if (!t.IsChildOf(transform) && !t.IsChildOf(player.transform)) block += t.name + " "; }
            return $"state {State} pos {transform.position:F1} player {pp:F1} dist {Vector3.Distance(pp, transform.position):F1} outdoors {IsOutdoors(pp)} lit {FlashlightOn()} sees {lastSees} block [{block}] agentOnMesh {agent.isOnNavMesh} enabled {enabled}";
        }

        /// <summary>Chuông bạc trong sương: nó mất dấu một lúc.</summary>
        public void LoseTrack(float seconds) => brain?.LoseTrack(seconds);
        public void LoseTrack() => LoseTrack(config.bellLoseTrack);

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; cam = player.playerCamera; }
            if (fog == null) fog = FindFirstObjectByType<FogBoundary>();
            if (RemoteControlled) return;
            if (killing) return;
            if (!GameFlow.IsPlaying || !CheatSettings.AIEnabled) { if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true; return; }
            if (brain.State == DemonState.Catch) { Act(DemonState.Catch, d); return; }

            var s = new DemonSense { night = d.Clock.IsNight && !d.FinalNightUnderway };
            var pp = player.transform.position;
            s.distance = Vector3.Distance(new Vector3(pp.x, 0f, pp.z), new Vector3(transform.position.x, 0f, transform.position.z));
            s.playerOutdoors = IsOutdoors(pp);
            s.inFog = fog != null && fog.CurrentDistance > 0.5f && s.playerOutdoors;
            s.inLamp = InLamp(pp);
            var hs = HidingSpot.Current;
            bool inHideout = false;
            foreach (var b in hideouts) if (b.Contains(pp)) inHideout = true;
            s.hidden = hs != null || inHideout && !FlashlightOn();
            s.sawHide = hs != null && hs.SeenEntering;
            senseT -= Time.deltaTime;
            if (senseT <= 0f) { senseT = 0.2f; lastSees = Present && Sees(pp, s.distance); }
            s.sees = lastSees;
            float spd = player.HorizontalSpeed;
            s.hears = heardNoise || (spd > 4.5f && s.distance < config.hearRunRange) || (spd > 0.5f && s.distance < config.hearWalkRange);
            if (s.hears && !heardNoise) noisePos = pp;
            heardNoise = false;
            s.arrived = agent.enabled && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance < 1.2f;

            var st = brain.Tick(Time.deltaTime, s);
            if (s.sees || s.inFog) lastSeen = pp;
            Act(st, d);
            Animate(st);
        }
        bool lastSees;

        bool FlashlightOn()
        {
            if (flashlight == null && player != null) flashlight = player.GetComponentInChildren<FlashlightItem>(true);
            return flashlight != null && flashlight.IsOn && flashlight.IsEquipped;
        }

        bool Sees(Vector3 pp, float dist)
        {
            bool lit = FlashlightOn();
            bool still = player.HorizontalSpeed < 0.3f;
            float range = lit ? config.lightSightRange : still ? config.stillDarkSightRange : config.darkSightRange;
            if (dist > range) return false;
            var eye = head != null ? head.position : transform.position + Vector3.up * 2.4f;
            var target = cam != null ? cam.position : pp + Vector3.up * 1.6f;
            var to = target - eye;
            // Ánh đèn thì nó thấy từ mọi phía (bị thu hút); tối thì chỉ thấy phía trước
            if (!lit && dist > 2.5f && Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z)) > config.fieldOfView * 0.5f) return false;
            if (Clear(eye, target)) return true;
            // Đèn pin bật: quầng sáng loang trong sương phía trên người chơi — hàng rào thấp, xe cộ không che được
            return lit && Clear(eye, pp + Vector3.up * 3.2f);
        }

        /// <summary>Tầm nhìn thông: bỏ qua va chạm của chính nó và của người chơi (camera nằm trong capsule người chơi).</summary>
        bool Clear(Vector3 from, Vector3 to)
        {
            var d = to - from;
            int n = Physics.RaycastNonAlloc(from, d.normalized, losBuf, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var t = losBuf[i].collider.transform;
                if (t.IsChildOf(transform) || t.IsChildOf(player.transform)) continue;
                return false;
            }
            return true;
        }
        readonly RaycastHit[] losBuf = new RaycastHit[16];

        void OnNoise(Vector3 pos, float radius, NoiseType type)
        {
            if (!Present || killing || RemoteControlled || !IsOutdoors(pos)) return;
            if (Vector3.Distance(pos, transform.position) > radius * 1.5f) return;
            heardNoise = true; noisePos = pos; lastNoiseT = Time.time;
        }

        float SpeedMul(FiveDaysDirector d)
        {
            float m = d.MonsterSpeed(transform.position);
            if (d.IsRaining) m *= config.rainSpeedFactor;
            if (fog != null && fog.CurrentDistance > 0.5f) m *= config.fogSpeedFactor;
            return m;
        }

        void Act(DemonState st, FiveDaysDirector d)
        {
            if (st == DemonState.Dormant || !agent.enabled || !agent.isOnNavMesh) return;
            float m = SpeedMul(d);
            switch (st)
            {
                case DemonState.Roam:
                case DemonState.Lost:
                    agent.isStopped = false; agent.speed = config.roamSpeed * m * (st == DemonState.Lost ? 1.4f : 1f);
                    if (waypoints.Length > 0 && (!agent.hasPath || agent.remainingDistance < 1.5f))
                    {
                        // Mất dấu thì đi về phía xa người chơi
                        if (st == DemonState.Lost && player != null) wp = FarthestFrom(player.transform.position);
                        else wp = (wp + 1 + Random.Range(0, 2)) % waypoints.Length;
                        SetDest(waypoints[wp].position);
                    }
                    break;
                case DemonState.Investigate:
                    agent.isStopped = false; agent.speed = config.investigateSpeed * m;
                    SetDest(noisePos);
                    break;
                case DemonState.Search:
                    agent.isStopped = false; agent.speed = config.investigateSpeed * 0.7f * m;
                    if (!agent.hasPath || agent.remainingDistance < 1f) SetDest(lastSeen + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f)));
                    break;
                case DemonState.Chase:
                    agent.isStopped = false; agent.speed = config.chaseSpeed * m * Difficulty.HuntSpeed;
                    SetDest(player.transform.position);
                    break;
                case DemonState.Catch:
                    if (!killing) StartCoroutine(Catch());
                    break;
            }
            // Không bước vào nhà, không bước vào vùng đèn Rosie
            if (agent.hasPath && (!IsOutdoors(agent.steeringTarget + Vector3.up * 0.5f) || InLamp(agent.steeringTarget))) agent.isStopped = true;
            // Xoay người theo hướng đi
            var v = agent.desiredVelocity; v.y = 0f;
            if (v.sqrMagnitude > 0.04f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 200f * Time.deltaTime);
        }

        int FarthestFrom(Vector3 p)
        {
            int best = 0; float bd = -1f;
            for (int i = 0; i < waypoints.Length; i++) { float dd = (waypoints[i].position - p).sqrMagnitude; if (dd > bd) { bd = dd; best = i; } }
            return best;
        }

        void SetDest(Vector3 p)
        {
            if (NavMesh.SamplePosition(p, out var h, 4f, NavMesh.AllAreas) && IsOutdoors(h.position + Vector3.up * 0.5f)) agent.SetDestination(h.position);
        }

        void Animate(DemonState st)
        {
            if (visualRoot == null) return;
            // Lướt không tiếng động: thân hơi lắc lư, đầu nghiêng
            float t = Time.time;
            visualRoot.localPosition = new Vector3(0f, Mathf.Sin(t * 1.3f) * 0.04f, 0f);
            visualRoot.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 2f + (st == DemonState.Chase ? 8f : 0f), 0f, Mathf.Sin(t * 0.9f) * 2.5f);
            if (aura != null) aura.intensity = Mathf.MoveTowards(aura.intensity, st == DemonState.Chase ? 2.2f : 0.9f, Time.deltaTime * 2f);
            if (loopSource != null) loopSource.volume = Mathf.MoveTowards(loopSource.volume, (st == DemonState.Chase ? 1f : 0.55f) * AudioMix.Sfx, Time.deltaTime);
            // Tiếng cành gãy thỉnh thoảng — dấu hiệu duy nhất của bước chân nó
            if (Time.time > twigT && (agent.enabled ? agent.velocity.sqrMagnitude > 0.2f : RemoteControlled))
            {
                twigT = Time.time + Random.Range(st == DemonState.Chase ? 1.2f : 3f, st == DemonState.Chase ? 2.5f : 7f);
                if (voiceSource != null && twigClip != null) voiceSource.PlayOneShot(twigClip, 0.8f * AudioMix.Sfx);
            }
        }

        void OnChanged(DemonState from, DemonState to)
        {
            Show(to != DemonState.Dormant);
            if (to == DemonState.Roam && from == DemonState.Dormant)
            {
                // Bước ra từ màn sương: điểm tuần tra xa người chơi nhất
                if (waypoints.Length > 0 && player != null) { wp = FarthestFrom(player.transform.position); agent.Warp(waypoints[wp].position); }
            }
            if (to == DemonState.Chase && voiceSource != null && detectClip != null) voiceSource.PlayOneShot(detectClip, 0.9f * AudioMix.Sfx);
            if (to == DemonState.Lost) FiveDaysDirector.Instance?.Say(T.Get("v11n.demon_lost"), 3f);
        }

        void Show(bool on)
        {
            if (visualRoot != null) visualRoot.gameObject.SetActive(on);
            foreach (var c in GetComponents<Collider>()) c.enabled = on;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = !on;
            if (loopSource != null) { if (on && !loopSource.isPlaying) loopSource.Play(); else if (!on) loopSource.Stop(); }
            if (aura != null) aura.enabled = on;
        }

        IEnumerator Catch()
        {
            killing = true;
            agent.isStopped = true;
            player.SetControlEnabled(false);
            if (voiceSource != null && screamClip != null) voiceSource.PlayOneShot(screamClip, AudioMix.Sfx);
            var face = head != null ? head : transform;
            float t = 0f; var start = cam.rotation;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                var look = face.position - cam.position;
                cam.rotation = Quaternion.Slerp(start, Quaternion.LookRotation(look), t / 0.35f);
                var flat = player.transform.position - transform.position; flat.y = 0f;
                if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat);
                yield return null;
            }
            GameEvents.RaisePlayerCaught();
            yield return new WaitForSeconds(0.3f);
            var d = FiveDaysDirector.Instance;
            if (d != null) d.LastCatcher = d.ZoneKidAt(player.transform.position);
            if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.TriggerJumpscareSequence();
        }

        void OnRespawned()
        {
            killing = false;
            brain?.Reset();
            if (waypoints.Length > 0 && player != null && agent.enabled) { wp = FarthestFrom(player.transform.position); agent.Warp(waypoints[wp].position); }
        }
    }
}
