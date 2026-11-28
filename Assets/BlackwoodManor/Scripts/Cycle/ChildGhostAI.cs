using System.Collections;
using Blackwood.AI;
using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Hồn một em (kịch bản v11, PHẦN 6): KHÔNG có hình người, không làm hại ai — một đốm sáng nhỏ màu theo hành, giọng nói, tiếng động riêng.
    /// Chỉ hiện ban đêm, quanh chỗ em đã chết (khu của em). Khi quái (Bà Peake trong nhà / con quỷ ngoài trời) tới gần người chơi trong
    /// khu của em, đốm sáng bay tới trước mặt người chơi, chớp nhanh và báo. Ollie tắt ngấm khi nghe tiếng chìa khóa của Bà Peake; Henry
    /// nhấp nháy nhanh ngay trước khi đồng hồ lớn điểm chuông.
    /// Vật gọi hồn (món tương khắc) làm đốm sáng hiện rõ và đứng yên (30 giây, Toby 40 giây) — lúc đó gọi tên em và đặt kỷ vật vào đốm sáng.
    /// Giai đoạn 3 em giúp người chơi; giai đoạn 4 đốm sáng chờ trên bậc thềm Nhà Hale.
    /// (Tên lớp giữ nguyên từ v10 để không gãy tham chiếu/dữ liệu.)
    /// </summary>
    public class ChildGhostAI : MonoBehaviour, IInteractable
    {
        public enum Hunter { Peake, Demon }

        [SerializeField] private string childKey = "ollie";
        [SerializeField] private ChildGhostConfig config;
        [Tooltip("Các điểm đốm sáng lượn qua lại quanh chỗ em ở (điểm đầu = chỗ em hay đậu)")]
        [SerializeField] private Transform[] waypoints = new Transform[0];
        [Tooltip("Gốc hình ảnh: hạt sáng + đèn + lõi phát sáng")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Light wispLight;
        [SerializeField] private ParticleSystem motes;
        [SerializeField] private Renderer core;
        [SerializeField] private ChildZone zone = new ChildZone();
        [Tooltip("Chỗ chờ trên bậc thềm Nhà Hale khi em đã sẵn sàng siêu thoát")]
        [SerializeField] private Transform porch;
        [SerializeField] private Hunter hunter = Hunter.Peake;
        [Tooltip("Độ cao đốm sáng so với sàn (Toby nằm sát đất)")]
        [SerializeField] private float hoverHeight = 1.05f;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private AudioSource loopSource;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private AudioClip warnClip;
        [SerializeField] private AudioClip sobClip;

        public string Key => childKey;
        public bool Present { get; private set; }
        public bool Revealed => Time.time < revealedUntil;
        public ChildZone Zone => zone;
        public ChildGhostConfig Config => config;

        PlayerController player; Transform cam;
        int wp; float revealedUntil, revealedAt = -99f, warnT, voiceT, flashT, burstUntil, dim = 1f; bool onPorch, warning;
        Vector3 vel; float baseIntensity = 1.4f;

        public void Configure(string key, ChildGhostConfig cfg, Transform[] wps, Transform visual, Light light, ParticleSystem ps, Renderer coreR, ChildZone z,
                              Transform porchPoint, Hunter who, float hover, Color c, AudioSource loopSrc, AudioSource voiceSrc, AudioClip warn, AudioClip sob)
        {
            childKey = key; config = cfg; waypoints = wps; visualRoot = visual; wispLight = light; motes = ps; core = coreR; zone = z; porch = porchPoint;
            hunter = who; hoverHeight = hover; color = c; loopSource = loopSrc; voiceSource = voiceSrc; warnClip = warn; sobClip = sob;
        }

        private void OnEnable() => DeathScreenManager.OnPlayerRespawned += OnRespawned;
        private void OnDisable() => DeathScreenManager.OnPlayerRespawned -= OnRespawned;

        private void Start()
        {
            if (wispLight != null) baseIntensity = wispLight.intensity;
            SetPresent(false);
        }

        ChildProgress Progress => FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.Child(childKey) : null;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            var c = Progress; if (c == null) return;
            if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; cam = player.playerCamera; }

            bool wantPorch = c.Stage == ChildStage.Ready && porch != null;
            if (wantPorch != onPorch) SetPorch(wantPorch);
            if (onPorch) { Glow(d, 0.9f, 0.6f); return; }

            bool want = GameFlow.IsPlaying && d.Clock.IsNight && c.Stage < ChildStage.Ready;
            if (want != Present) SetPresent(want);
            if (!Present) return;

            Vector3 target = Home();
            float speed = 0.8f;
            warning = false;
            if (Revealed) { target = transform.position; speed = 0f; }
            else if (Time.time < burstUntil) { speed = 0f; }
            else if (MonsterThreat(d, c, out var monsterPos))
            {
                // Báo: bay tới trước mặt người chơi, chớp nhanh
                warning = true;
                var fwd = cam != null ? cam.forward : player.transform.forward; fwd.y = 0f; fwd.Normalize();
                target = player.transform.position + fwd * 1.6f + Vector3.up * 1.45f;
                speed = 6f;
                if (Time.time > warnT)
                {
                    warnT = Time.time + (c.Stage >= ChildStage.Helping ? 16f : 22f);
                    if (voiceSource != null && warnClip != null) voiceSource.PlayOneShot(warnClip, AudioMix.Sfx);
                    d.Say(StoryText.WispWarn(d.Story, childKey, hunter == Hunter.Peake), 3f);
                }
            }
            Move(target, speed);
            Glow(d, warning ? 2.2f : Revealed ? 2.6f : 1f, warning ? 9f : Revealed ? 0.5f : 1.2f);
        }

        /// <summary>Chỗ em hay ở (lượn chậm giữa các điểm quanh đó).</summary>
        Vector3 Home()
        {
            if (waypoints.Length == 0) return transform.position;
            var w = waypoints[wp].position + Vector3.up * hoverHeight;
            if ((transform.position - w).sqrMagnitude < 0.25f) wp = Random.value < 0.5f ? 0 : Random.Range(0, waypoints.Length);
            return w + new Vector3(Mathf.Sin(Time.time * 0.6f + wp), Mathf.Sin(Time.time * 1.1f) * 0.25f, Mathf.Cos(Time.time * 0.5f)) * 0.35f;
        }

        void Move(Vector3 target, float speed)
        {
            if (speed <= 0f) { transform.position += new Vector3(0f, Mathf.Sin(Time.time * 2f) * 0.0015f, 0f); return; }
            transform.position = Vector3.SmoothDamp(transform.position, target, ref vel, 1.2f / speed, speed);
        }

        /// <summary>Quái tới gần người chơi trong khu của em (em cố báo). Sau khi được giải trói em báo sớm hơn.</summary>
        bool MonsterThreat(FiveDaysDirector d, ChildProgress c, out Vector3 monsterPos)
        {
            monsterPos = Vector3.zero;
            if (!zone.Contains(player.transform.position)) return false;
            float range = c.Stage >= ChildStage.Helping ? 22f : 15f;
            if (hunter == Hunter.Peake)
            {
                var hk = HousekeeperAI.Instance;
                if (hk == null || hk.Dormant || !hk.isActiveAndEnabled) return false;
                monsterPos = hk.transform.position;
                return Vector3.Distance(monsterPos, player.transform.position) < range && Mathf.Abs(monsterPos.y - player.transform.position.y) < 4f;
            }
            var dm = DemonAI.Instance;
            if (dm == null || !dm.Present) return false;
            monsterPos = dm.transform.position;
            return Vector3.Distance(monsterPos, player.transform.position) < range * 1.3f;
        }

        void Glow(FiveDaysDirector d, float k, float flicker)
        {
            // Ollie tắt ngấm khi tiếng chìa khóa của Bà Peake tới gần chỗ em
            float target = 1f;
            if (childKey == "ollie" && !Revealed && !warning && !onPorch)
            {
                var hk = HousekeeperAI.Instance;
                if (hk != null && !hk.Dormant && Vector3.Distance(hk.transform.position, transform.position) < 11f) target = 0.04f;
            }
            dim = Mathf.MoveTowards(dim, target, Time.deltaTime * 2.5f);
            // Henry nhấp nháy nhanh ngay trước khi chuông điểm
            if (childKey == "henry" && !onPorch && d.MinutesToChime < 1.6f && d.Clock.IsNight) flicker = 14f;
            float f = flicker > 0f ? 0.75f + 0.25f * Mathf.Sin(Time.time * flicker * Mathf.PI) : 1f;
            if (childKey == "henry" && flicker < 2f) f = 0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI)); // sáng tối theo tích tắc
            if (Time.time < burstUntil) k = 4f;
            float I = baseIntensity * k * f * dim;
            if (wispLight != null) wispLight.intensity = Mathf.Lerp(wispLight.intensity, I, Time.deltaTime * 10f);
            if (core != null) core.transform.localScale = Vector3.one * Mathf.Lerp(core.transform.localScale.x, 0.11f * (0.6f + 0.4f * k) * Mathf.Max(0.15f, dim), Time.deltaTime * 6f);
            if (motes != null) { var em = motes.emission; em.rateOverTimeMultiplier = 14f * k * dim; }
            if (loopSource != null) loopSource.volume = Mathf.MoveTowards(loopSource.volume, 0.55f * dim * AudioMix.Sfx, Time.deltaTime);
        }

        void SetPresent(bool on)
        {
            Present = on;
            if (visualRoot != null) visualRoot.gameObject.SetActive(on);
            foreach (var c in GetComponents<Collider>()) c.enabled = on;
            if (loopSource != null) { if (on && !loopSource.isPlaying) loopSource.Play(); else if (!on) loopSource.Stop(); }
            if (on && waypoints.Length > 0) { wp = 0; transform.position = waypoints[0].position + Vector3.up * hoverHeight; vel = Vector3.zero; }
            if (!on) revealedUntil = 0f;
        }

        void SetPorch(bool on)
        {
            onPorch = on;
            if (on)
            {
                SetPresent(false);
                transform.SetPositionAndRotation(porch.position + Vector3.up * 1.1f, porch.rotation);
                if (visualRoot != null) visualRoot.gameObject.SetActive(true);
                if (loopSource != null && !loopSource.isPlaying) loopSource.Play();
            }
            else if (visualRoot != null) visualRoot.gameObject.SetActive(false);
        }

        void OnRespawned() { revealedUntil = 0f; warnT = Time.time + 6f; }

        void PlayVoice(int stageLine)
        {
            var sd = FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.Story?.Child(childKey) : null;
            if (sd != null && sd.lines.Count > stageLine && Time.time > voiceT)
            {
                FiveDaysDirector.Instance.Say(sd.shortName + ": " + StoryText.Line(sd, stageLine), 3f);
                ChildVoice.Play(childKey, stageLine);
                voiceT = Time.time + 12f;
            }
        }

        // ---------------------------------------------------------------- tương tác: vật gọi hồn + trao kỷ vật
        bool CanGiveRelic(ChildProgress c) =>
            config.resolveWhere == ChildGhostConfig.ResolveWhere.AtGhost && Revealed && c.Stage == ChildStage.Calmed && c.HasRelic && c.CounterUsedTonight
            && Time.time - revealedAt >= config.resolveDelay;

        bool HasCounterNow(FiveDaysDirector d, ChildProgress c) =>
            c.HasCounterItem && (string.IsNullOrEmpty(config.counterConsumes) || d.Items.Has(config.counterConsumes));

        public string Prompt
        {
            get
            {
                var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
                if (d == null || c == null || sd == null) return "";
                if (CanGiveRelic(c)) return string.Format(T.Get("cycle.give_relic"), sd.shortName, StoryText.Relic(sd));
                if (Revealed && c.Stage == ChildStage.Calmed && c.HasRelic && config.resolveDelay > 0f && config.resolveWhere == ChildGhostConfig.ResolveWhere.AtGhost)
                    return string.Format(T.Get("cycle.sit_with"), sd.shortName);
                var ch = d.ChargesFor(childKey);
                if (HasCounterNow(d, c) && ch != null && !Revealed) return string.Format(T.Get("cycle.counter_left"), StoryText.Counter(sd), ch.Left);
                return "";
            }
        }

        public bool CanInteract()
        {
            var d = FiveDaysDirector.Instance; var c = Progress;
            if (d == null || c == null || !Present || onPorch) return false;
            if (CanGiveRelic(c)) return true;
            var ch = d.ChargesFor(childKey);
            return HasCounterNow(d, c) && ch != null && ch.Left > 0 && !Revealed;
        }

        public void Interact()
        {
            var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
            if (d == null || c == null || sd == null) return;
            if (CanGiveRelic(c) && c.TryResolve(d.Clock.IsNight)) { Resolved(d, c); return; }
            var ch = d.ChargesFor(childKey);
            if (ch == null || !ch.TryUse()) return;
            if (!string.IsNullOrEmpty(config.counterConsumes)) d.Items.Take(config.counterConsumes);
            // Vật gọi hồn: sợi xích nới lỏng — từ giai đoạn 2 em hiện rõ và đứng yên đủ lâu; giai đoạn 1 chỉ chập chờn một chốc
            bool effective = c.ApplyCounter(d.Clock.IsNight);
            if (voiceSource != null && sobClip != null) voiceSource.PlayOneShot(sobClip, AudioMix.Sfx);
            FiveDaysDirector.Instance.Say(effective ? StoryText.CounterEffect(sd) : T.Get("cycle.counter_weak"), 4.5f);
            revealedAt = Time.time;
            revealedUntil = Time.time + (effective ? config.counterStun : 4f);
        }

        /// <summary>Gọi khi em lên giai đoạn 3 (tại đốm sáng hoặc tại chỗ hóa giải).</summary>
        public void Resolved(FiveDaysDirector d, ChildProgress c)
        {
            if (config.wishGivenOnResolve) c.TakeWishItem(); // Henry đưa vỏ ốc ngay khi được giải trói
            revealedUntil = 0f;
            if (Present) StartCoroutine(Absorb());
            d.NotifyStage(c);
            if (config.wishGivenOnResolve) BlackwoodHUD.Toast(string.Format(T.Get("cycle.received"), StoryText.WishItem(d.Story.Child(childKey))));
        }

        /// <summary>Kỷ vật tan vào đốm sáng: lóe sáng rồi dịu lại.</summary>
        IEnumerator Absorb()
        {
            burstUntil = Time.time + 2.5f;
            if (motes != null) motes.Emit(60);
            yield return new WaitForSeconds(2.5f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = color;
            foreach (var w in waypoints) if (w != null) Gizmos.DrawWireSphere(w.position + Vector3.up * hoverHeight, 0.2f);
        }
    }
}
