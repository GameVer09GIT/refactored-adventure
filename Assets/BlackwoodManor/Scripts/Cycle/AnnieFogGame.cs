using System.Collections;
using Blackwood.Core;
using Blackwood.Horror;
using Blackwood.Interaction;
using Blackwood.Sequences;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Annie (Mộc) — đốm sáng xanh lá nhỏ nhất (kịch bản v11, §6.2/7.1): ban đêm đậu trên xích đu ở mép sương. Người chơi bước vào nấc 2
    /// của màn sương (8–16 m ngoài vòng đỏ) thì em đếm từ một tới mười để BÁO con quỷ đang tới; đếm xong mà chưa quay vào dưới 8 m,
    /// hoặc đi quá 16 m, là con quỷ bắt. Rung chuông bạc (từ khi em ở giai đoạn 2): em reo "Giờ cơm rồi!" bay vụt về, sương mỏng đi,
    /// con quỷ mất dấu 20 giây. Sau khi được giải trói: em thì thầm báo sớm hơn và đếm chậm lại.
    /// Ban ngày: vào nấc 2 thì sương đẩy người chơi về cổng (không chết).
    /// </summary>
    public class AnnieFogGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private string childKey = "annie";
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Animator animator;
        [Tooltip("Chỗ đứng khi bị sương đẩy về (cổng)")]
        [SerializeField] private Transform gatePoint;
        [Tooltip("Hốc cây sồi — em chạy về đó khi nghe chuông")]
        [SerializeField] private Transform oak;
        [SerializeField] private float countFrom = 8f, caughtFrom = 16f, countStep = 1.15f, appeasedFor = 40f;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private AudioClip giggleClip, screamClip;

        [Tooltip("Chỗ đứng chờ trên bậc thềm Nhà Hale khi em đã sẵn sàng siêu thoát")]
        [SerializeField] private Transform porch;
        [Tooltip("Chỗ đốm sáng đậu ban đêm (xích đu ở mép sương)")]
        [SerializeField] private Transform rest;
        [SerializeField] private Light wispLight;

        public string Key => childKey;
        public void SetPorch(Transform p) => porch = p;
        public void SetWisp(Transform restPoint, Light light) { rest = restPoint; wispLight = light; }
        bool onPorch;
        FogBoundary fog; PlayerController player;
        int count; float countT, appeasedUntil, warnT, pauseUntil; bool counting, catching, pushing, running;
        Vector3 outward;

        public void Configure(string key, Transform visual, Animator anim, Transform gate, Transform oakPoint, AudioSource voice, AudioClip giggle, AudioClip scream)
        {
            childKey = key; visualRoot = visual; animator = anim; gatePoint = gate; oak = oakPoint; voiceSource = voice; giggleClip = giggle; screamClip = scream;
        }

        private void OnEnable() => DeathScreenManager.OnPlayerRespawned += OnRespawned;
        private void OnDisable() => DeathScreenManager.OnPlayerRespawned -= OnRespawned;
        private void Start() { Show(false); }

        void OnRespawned() { catching = false; counting = false; count = 0; Show(false); }

        ChildProgress Progress => FiveDaysDirector.Instance != null ? FiveDaysDirector.Instance.Child(childKey) : null;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active || !GameFlow.IsPlaying || catching || pushing) return;
            if (fog == null) fog = FindFirstObjectByType<FogBoundary>();
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (fog == null || player == null) return;
            var c = Progress; if (c == null) return;
            // Giai đoạn 4: đứng chờ trên bậc thềm Nhà Hale
            bool wantPorch = c.Stage == ChildStage.Ready && porch != null;
            if (wantPorch != onPorch)
            {
                onPorch = wantPorch; counting = false;
                if (onPorch) { transform.SetPositionAndRotation(porch.position, porch.rotation); if (visualRoot != null) visualRoot.gameObject.SetActive(true); foreach (var col in GetComponents<Collider>()) col.enabled = false; }
                else Show(false);
            }
            if (onPorch) { if (animator != null) animator.SetFloat("Speed", 0f); Flicker(0.9f); return; }
            float dist = fog.CurrentDistance;
            // Ban đêm đốm sáng đậu trên xích đu (khi không đếm)
            bool perched = d.Clock.IsNight && !counting && !running && rest != null;
            if (perched)
            {
                Show(true);
                transform.position = Vector3.Lerp(transform.position, rest.position + new Vector3(Mathf.Sin(Time.time * 0.8f) * 0.15f, 0.35f + Mathf.Sin(Time.time * 1.7f) * 0.08f, 0f), Time.deltaTime * 2f);
                Flicker(1f);
            }
            else if (counting) Flicker(1.6f);

            if (!d.Clock.IsNight)
            {
                if (counting || visualRoot != null && visualRoot.gameObject.activeSelf && !running) { StopCount(); Show(false); }
                if (dist >= countFrom) StartCoroutine(PushBack());
                return;
            }

            bool helping = c.Stage >= ChildStage.Helping;
            // Sau khi được giải trói: em thì thầm báo ngay khi người chơi đi vào sương
            if (helping && dist > 0.5f && Time.time > warnT) { warnT = Time.time + 18f; BlackwoodHUD.Subtitle(T.Get("cycle.annie_warn"), 3f); }

            if (dist >= caughtFrom) { StartCoroutine(Catch(false)); return; }
            if (!counting)
            {
                if (dist >= countFrom && Time.time >= appeasedUntil) BeginCount();
                return;
            }
            if (dist < countFrom - 0.5f) { StopCount(); BlackwoodHUD.Subtitle(T.Get("cycle.annie_stop"), 2.5f); return; }
            PlaceInFog();
            if (Time.time < pauseUntil) return;
            countT -= Time.deltaTime;
            if (countT <= 0f)
            {
                count++; countT = countStep * (helping ? 1.6f : 1f);
                if (count > 10) { StartCoroutine(Catch(false)); return; }
                BlackwoodHUD.Subtitle("Annie: " + T.Get("cycle.annie_count." + count), countT);
            }
        }

        void BeginCount()
        {
            counting = true; count = 0; countT = 0.6f;
            outward = player.transform.position - new Vector3(75f, 0f, -27f); outward.y = 0f; outward.Normalize();
            Show(true); PlaceInFog(true);
            if (voiceSource != null && giggleClip != null) voiceSource.PlayOneShot(giggleClip);
            BlackwoodHUD.Subtitle(T.Get("cycle.annie_start"), 2.5f);
        }

        void StopCount() { counting = false; count = 0; Show(false); }

        void PlaceInFog(bool immediate = false)
        {
            if (visualRoot == null) return;
            var fwd = player.playerCamera != null ? player.playerCamera.forward : player.transform.forward; fwd.y = 0f;
            var dir = (fwd.normalized + outward * 1.4f).normalized;
            var p = player.transform.position + dir * 5.5f + Vector3.up * 3f;
            if (Physics.Raycast(p, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) p = h.point; else p.y -= 3f;
            p.y += 1.15f; // đốm sáng lơ lửng ngang tầm một đứa trẻ
            transform.position = immediate ? p : Vector3.Lerp(transform.position, p, Time.deltaTime * 2f);
            var look = player.transform.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        }

        void Show(bool on)
        {
            if (visualRoot != null) visualRoot.gameObject.SetActive(on);
            foreach (var col in GetComponents<Collider>()) col.enabled = on;
        }

        void Flicker(float k)
        {
            if (wispLight == null) return;
            wispLight.intensity = Mathf.Lerp(wispLight.intensity, 1.2f * k * (0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 3f, 0.3f)), Time.deltaTime * 8f);
        }

        IEnumerator Catch(bool demonHand)
        {
            catching = true; counting = false;
            // v11: con quỷ là kẻ bắt — hiện ra ngay sau lưng
            if (DemonAI.Instance != null)
            {
                Show(false);
                if (FiveDaysDirector.Instance != null) FiveDaysDirector.Instance.LastCatcher = childKey;
                DemonAI.Instance.Ambush();
                yield return new WaitForSeconds(3f);
                catching = false;
                yield break;
            }
            if (voiceSource != null && screamClip != null) voiceSource.PlayOneShot(screamClip);
            player.SetControlEnabled(false);
            GameEvents.RaisePlayerCaught();
            yield return new WaitForSeconds(0.3f);
            if (FiveDaysDirector.Instance != null) FiveDaysDirector.Instance.LastCatcher = demonHand ? null : childKey;
            if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.TriggerJumpscareSequence();
        }

        IEnumerator PushBack()
        {
            pushing = true;
            player.SetControlEnabled(false);
            BlackwoodHUD.Subtitle(T.Get("cycle.fog_push"), 3f);
            yield return CutsceneKit.Fade(1f, 1.2f);
            if (gatePoint != null)
            {
                var cc = player.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                player.transform.SetPositionAndRotation(gatePoint.position, Quaternion.Euler(0f, gatePoint.eulerAngles.y, 0f));
                if (cc != null) cc.enabled = true;
                player.SetPitch(0f);
            }
            yield return new WaitForSeconds(0.4f);
            yield return CutsceneKit.Fade(0f, 1.2f);
            player.SetControlEnabled(true);
            pushing = false;
        }

        IEnumerator RunHome()
        {
            running = true; counting = false;
            float t = 0f;
            var to = oak != null ? oak.position : transform.position - outward * 10f;
            while (t < 3f && visualRoot != null)
            {
                t += Time.deltaTime;
                var dir = to - transform.position;
                if (dir.sqrMagnitude > 0.05f) transform.position += dir.normalized * 6f * Time.deltaTime; // bay vụt về hốc cây sồi
                if (animator != null) animator.SetFloat("Speed", 3.2f / 0.6f);
                Flicker(2.4f);
                yield return null;
            }
            if (animator != null) animator.SetFloat("Speed", 0f);
            Show(false);
            running = false;
        }

        /// <summary>Gọi khi người chơi đặt lại búp bê vào hốc cây sồi (StoryClueSpot ResolveAt).</summary>
        public void Resolved(FiveDaysDirector d, ChildProgress c) => d.NotifyStage(c);

        // ---------------------------------------------------------------- chuông bạc
        public string Prompt
        {
            get
            {
                var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
                if (d == null || c == null || sd == null || !c.HasCounterItem) return "";
                var ch = d.ChargesFor(childKey);
                return ch != null ? string.Format(T.Get("cycle.counter_left"), StoryText.Counter(sd), ch.Left) : "";
            }
        }

        public bool CanInteract()
        {
            var d = FiveDaysDirector.Instance; var c = Progress;
            if (d == null || c == null || !counting || catching || !c.HasCounterItem) return false;
            var ch = d.ChargesFor(childKey);
            return ch != null && ch.Left > 0;
        }

        public void Interact()
        {
            var d = FiveDaysDirector.Instance; var c = Progress; var sd = d?.Story?.Child(childKey);
            var ch = d?.ChargesFor(childKey);
            if (c == null || sd == null || ch == null || !ch.TryUse()) return;
            bool effective = c.ApplyCounter(d.Clock.IsNight);
            if (effective)
            {
                BlackwoodHUD.Subtitle(StoryText.CounterEffect(sd), 4.5f);
                appeasedUntil = Time.time + appeasedFor;
                StartCoroutine(RunHome());
                if (DemonAI.Instance != null) DemonAI.Instance.LoseTrack();
            }
            else
            {
                BlackwoodHUD.Subtitle(T.Get("cycle.counter_weak"), 3.5f);
                pauseUntil = Time.time + 5f; // em chỉ khựng lại rồi đếm tiếp
            }
        }
    }
}
