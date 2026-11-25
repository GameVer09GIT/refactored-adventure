using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Blackwood.Core;
using Blackwood.Horror;
using Blackwood.Narrative;
using Blackwood.Sequences;
using Blackwood.UI;
using TMPro;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Sảnh Tế của chế độ Năm Ngày (kịch bản v11 §9.3): đủ 5 em sẵn sàng thì nắp hầm bếp mở; bước vào Sảnh Tế là con quỷ Blackwood
    /// (lễ phục, đầu là khoảng tối có sừng) cám dỗ. Nhận lời → Kết Tân Chủ Nhân. Từ chối → con quỷ đuổi theo, Bà Peake chắn cửa,
    /// năm ĐỐM SÁNG lần lượt (theo vòng tương sinh) giữ chân nó và đặt kỷ vật lên một góc bệ đá; đủ 5 góc, đập vỡ Cổ Vật → Kết Siêu Thoát.
    /// Bị con quỷ bắt thì tỉnh dậy trên giường như mọi đêm; quay lại Sảnh Tế là vào thẳng lựa chọn.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RitualV10 : MonoBehaviour
    {
        [SerializeField] private Transform demon;
        [SerializeField] private Transform relic;
        [Tooltip("Bóng ma Lord của chiến dịch cũ — ẩn ở chế độ Năm Ngày")]
        [SerializeField] private GameObject classicLord;
        [Tooltip("Năm góc bệ đá theo vòng tương sinh (Ollie, Annie, Rosie, Toby, Henry)")]
        [SerializeField] private Transform[] corners = new Transform[5];
        [Tooltip("Kỷ vật hiện trên từng góc bệ khi em đặt xuống")]
        [SerializeField] private GameObject[] cornerRelics = new GameObject[5];
        [SerializeField] private Color[] elementColors = { new Color(0.3f, 0.6f, 1f), new Color(0.4f, 0.9f, 0.4f), new Color(1f, 0.45f, 0.15f), new Color(0.75f, 0.55f, 0.3f), new Color(0.85f, 0.85f, 0.95f) };
        [Tooltip("Khung Sảnh Tế (con quỷ không ra khỏi đây)")]
        [SerializeField] private Bounds hall;
        [SerializeField] private float demonSpeed = 2.4f, catchRange = 1.3f, kidInterval = 6f;
        [SerializeField] private AudioClip roarClip, smashClip, whisperClip;
        [Tooltip("Mẫu đốm sáng (tắt sẵn) — nhân bản cho năm em ở trận cuối")]
        [SerializeField] private GameObject wispTemplate;
        public void SetWispTemplate(GameObject t) => wispTemplate = t;

        public void Configure(Transform demonT, Transform relicT, GameObject lord, Transform[] cornerT, GameObject[] cornerObjs, Bounds hallBounds,
                              AudioClip roar, AudioClip smash, AudioClip whisper)
        {
            demon = demonT; relic = relicT; classicLord = lord; corners = cornerT; cornerRelics = cornerObjs; hall = hallBounds;
            roarClip = roar; smashClip = smash; whisperClip = whisper;
        }

        enum Phase { Idle, Talk, Chase, Smash, Done }
        Phase phase;
        bool heardSpeech, prepared;
        int kidsDone;
        float slowUntil, demonFreezeUntil;
        GameObject choiceUI;
        readonly List<GameObject> spirits = new List<GameObject>();
        PlayerController pc;

        public bool CanSmash => phase == Phase.Smash;

        // ---------------------------------------------------------------- co-op
        public static RitualV10 Instance { get; private set; }
        void Awake() => Instance = this;
        int coopPick = -1;

        /// <summary>Co-op: chủ phòng bắt đầu nghi lễ cho cả hai — ai đang ở ngoài Sảnh Tế được đưa tới lối vào.</summary>
        public void CoopBegin()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active || phase != Phase.Idle) return;
            var p = FindFirstObjectByType<PlayerController>();
            if (p != null && !hall.Contains(p.transform.position) && UnityEngine.AI.NavMesh.SamplePosition(transform.position, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas))
            {
                var cc = p.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                p.transform.position = h.position;
                if (cc != null) cc.enabled = true;
            }
            coopPick = -1;
            StartCoroutine(Talk());
        }

        /// <summary>Co-op: lựa chọn của chủ phòng (0 từ chối, 1 nhận lời).</summary>
        public void CoopPick(int p) => coopPick = p;

        /// <summary>Co-op: một trong hai đã đập vỡ Cổ Vật.</summary>
        public void CoopSmash()
        {
            if (phase == Phase.Done) return;
            phase = Phase.Done;
            if (pc == null) pc = FindFirstObjectByType<PlayerController>();
            StopAllCoroutines();
            StartCoroutine(SmashRoutine());
        }

        private void OnEnable() => DeathScreenManager.OnPlayerRespawned += OnRespawned;
        private void OnDisable() => DeathScreenManager.OnPlayerRespawned -= OnRespawned;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            if (!prepared)
            {
                prepared = true;
                if (classicLord != null) classicLord.SetActive(false);
                if (demon != null) demon.gameObject.SetActive(false);
                foreach (var o in cornerRelics) if (o != null) o.SetActive(false);
            }
            if (relic != null && phase != Phase.Done) relic.localRotation = Quaternion.Euler(0f, Time.time * 12f, 0f);
            if (phase == Phase.Chase || phase == Phase.Smash) ChaseTick();
        }

        private void OnTriggerEnter(Collider other)
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active || phase != Phase.Idle || other.GetComponentInParent<PlayerController>() == null) return;
            if (d.ReadyCount < d.Children.Count || !GameFlow.IsPlaying) return;
            if (Net.CoopSession.Active) { Net.CoopWorldSync.Instance?.RequestRitual(); return; }
            StartCoroutine(Talk());
        }

        void OnRespawned()
        {
            // Bị con quỷ bắt: dọn sảnh để lần sau vào lại từ lựa chọn
            if (phase != Phase.Chase && phase != Phase.Smash) return;
            StopAllCoroutines();
            phase = Phase.Idle; kidsDone = 0;
            if (demon != null) demon.gameObject.SetActive(false);
            foreach (var o in cornerRelics) if (o != null) o.SetActive(false);
            foreach (var s in spirits) if (s != null) Destroy(s);
            spirits.Clear();
        }

        IEnumerator Talk()
        {
            phase = Phase.Talk;
            var d = FiveDaysDirector.Instance;
            GameFlow.Set(FlowState.Intro);
            pc = FindFirstObjectByType<PlayerController>();
            if (demon != null)
            {
                demon.gameObject.SetActive(true);
                var p = relic != null ? relic.position : transform.position;
                demon.position = new Vector3(p.x, hall.min.y, p.z) + (pc.transform.position - p).normalized * -1.2f;
                Face(demon, pc.transform.position);
            }
            var from = pc.playerCamera;
            var cam = CutsceneKit.Begin(from.position, from.rotation, 55f, true);
            var target = demon != null ? demon.position + Vector3.up * 1.8f : relic.position;
            float t = 0f; var r0 = cam.transform.rotation;
            while (t < 2f) { t += Time.deltaTime; cam.transform.rotation = Quaternion.Slerp(r0, Quaternion.LookRotation(target - cam.transform.position), Mathf.SmoothStep(0, 1, t / 2f)); yield return null; }
            if (roarClip != null) AmbientScares.Play2D(roarClip, 0.6f);
            HorrorPostFX.CinematicFocus = true;
            // Lần đầu: mở đầu → về các em → cám dỗ; lần sau (sau khi bị bắt) chỉ còn lời cám dỗ
            var lines = heardSpeech ? new[] { 4 } : d.Story.demonLines.Count > 7 ? new[] { 2, 3, 7, 4 } : new[] { 2, 3, 4 };
            heardSpeech = true;
            foreach (int i in lines) yield return Say(i);
            HorrorPostFX.CinematicFocus = false;

            int pick = -1;
            if (Net.CoopSession.IsClient)
            {
                // co-op: chủ phòng chọn cho cả hai
                var wait = CutsceneKit.Line(T.Get("coop.ritual_wait"), 999f);
                var waitRoutine = StartCoroutine(wait);
                while (coopPick < 0) yield return null;
                StopCoroutine(waitRoutine);
                foreach (var l in FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None)) if (l.name == "CutLine" && l.text == T.Get("coop.ritual_wait")) Destroy(l.gameObject);
                pick = coopPick;
            }
            else
            {
                ShowChoices(c => pick = c);
                while (pick < 0) yield return null;
                if (choiceUI != null) Destroy(choiceUI);
                ModalUI.Close(this);
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                if (Net.CoopSession.IsHost) Net.CoopWorldSync.Instance?.SendRitualPick(pick);
            }

            if (pick == 1)
            {
                // Nhận lời: Kết Tân Chủ Nhân
                yield return CutsceneKit.Line(T.Get("cycle.master_accept"), 4.5f, new Color(0.8f, 0.25f, 0.2f));
                PlayerPrefs.SetString("kh_v10_master_face", GameManager.Instance != null ? GameManager.Instance.Character.ToString() : "Evelyn");
                EndingDirector.Instance?.Play(EndingId.MasterV10);
                phase = Phase.Done;
                yield break;
            }
            yield return Say(5);
            // Bà Peake chắn cửa Sảnh Tế, không cho con quỷ lên nhà
            yield return CutsceneKit.Line(T.Get("v11n.peake_blocks"), 3.8f, new Color(0.8f, 0.82f, 0.9f));
            CutsceneKit.End(true);
            GameFlow.Set(FlowState.Playing);
            phase = Phase.Chase;
            demonFreezeUntil = Time.time + 1.5f;
            StartCoroutine(Kids(d));
        }

        IEnumerator Say(int i)
        {
            var d = FiveDaysDirector.Instance;
            float len = ChildVoice.PlayDemon(i);
            yield return CutsceneKit.Line("<color=#C0392B>" + T.Get("cycle.demon") + ":</color> " + StoryText.Demon(d.Story, i), Mathf.Max(4.2f, len + 0.6f));
        }

        IEnumerator Kids(FiveDaysDirector d)
        {
            yield return new WaitForSeconds(3f);
            for (int k = 0; k < d.Story.children.Count && k < 5; k++)
            {
                var sc = d.Story.children[k];
                var corner = corners.Length > k ? corners[k] : null;
                var at = corner != null ? corner.position : transform.position;
                // Đốm sáng của em hiện ra cạnh góc bệ, giữ chân con quỷ bằng hành của mình
                var spot = at + (at - (relic != null ? relic.position : at)).normalized * 0.8f + Vector3.up * 1.1f;
                GameObject wisp;
                if (wispTemplate != null) { wisp = Instantiate(wispTemplate, spot, Quaternion.identity); wisp.SetActive(true); }
                else wisp = new GameObject("SpiritWisp");
                wisp.transform.position = spot;
                var l = wisp.GetComponentInChildren<Light>();
                if (l == null) { l = wisp.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None; }
                l.range = 5f; l.intensity = 3f; l.color = elementColors[k % elementColors.Length];
                foreach (var ps in wisp.GetComponentsInChildren<ParticleSystem>()) { var m = ps.main; m.startColor = elementColors[k % elementColors.Length]; ps.Play(); }
                foreach (var r in wisp.GetComponentsInChildren<Renderer>()) if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", elementColors[k % elementColors.Length]);
                spirits.Add(wisp);
                StartCoroutine(Orbit(wisp.transform, spot));
                BlackwoodHUD.Subtitle(sc.shortName + ": " + StoryText.Final(sc), 4f);
                demonFreezeUntil = Time.time + 2.5f;
                slowUntil = Time.time + kidInterval;
                if (whisperClip != null) AmbientScares.Play2D(whisperClip, 0.4f);
                yield return new WaitForSeconds(1.2f);
                if (cornerRelics.Length > k && cornerRelics[k] != null) cornerRelics[k].SetActive(true);
                kidsDone = k + 1;
                yield return new WaitForSeconds(kidInterval - 1.2f);
            }
            phase = Phase.Smash;
            BlackwoodHUD.Toast(T.Get("cycle.smash_hint"));
        }

        /// <summary>Đốm sáng lượn quanh góc bệ của mình.</summary>
        IEnumerator Orbit(Transform w, Vector3 c)
        {
            float a = Random.value * 6f;
            while (w != null)
            {
                a += Time.deltaTime * 1.4f;
                w.position = c + new Vector3(Mathf.Cos(a) * 0.35f, Mathf.Sin(a * 1.7f) * 0.15f, Mathf.Sin(a) * 0.35f);
                yield return null;
            }
        }

        void ChaseTick()
        {
            if (demon == null || pc == null || !GameFlow.IsPlaying) return;
            if (Time.time < demonFreezeUntil) return;
            var to = pc.transform.position - demon.position; to.y = 0f;
            float speed = demonSpeed * (Time.time < slowUntil ? 0.55f : 1f) * (phase == Phase.Smash ? 0.4f : 1f);
            if (to.magnitude <= catchRange && phase == Phase.Chase)
            {
                // Bị bắt: tỉnh dậy trên giường như mọi đêm; OnRespawned dọn sảnh
                pc.SetControlEnabled(false);
                GameEvents.RaisePlayerCaught();
                if (FiveDaysDirector.Instance != null) FiveDaysDirector.Instance.LastCatcher = null;
                if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.TriggerJumpscareSequence();
                demonFreezeUntil = Time.time + 999f;
                return;
            }
            var next = demon.position + to.normalized * speed * Time.deltaTime;
            next.x = Mathf.Clamp(next.x, hall.min.x + 0.4f, hall.max.x - 0.4f);
            next.z = Mathf.Clamp(next.z, hall.min.z + 0.4f, hall.max.z - 0.4f);
            demon.position = next;
            Face(demon, pc.transform.position);
        }

        /// <summary>Đập vỡ Cổ Vật (gọi từ <see cref="ArtifactTarget"/>).</summary>
        public void Smash()
        {
            if (phase != Phase.Smash) return;
            if (Net.CoopSession.Active) { Net.CoopWorldSync.Instance?.RequestSmash(); return; }
            phase = Phase.Done;
            StartCoroutine(SmashRoutine());
        }

        IEnumerator SmashRoutine()
        {
            var d = FiveDaysDirector.Instance;
            pc.SetControlEnabled(false);
            if (smashClip != null) AmbientScares.Play2D(smashClip, 1f);
            CameraShake.Shake(1.8f, 0.8f);
            yield return CutsceneKit.Fade(1f, 0.35f, Color.white);
            if (relic != null) relic.gameObject.SetActive(false);
            if (demon != null) demon.gameObject.SetActive(false);
            foreach (var s in spirits) if (s != null) Destroy(s);
            foreach (var c in d.Children.Values) c.Depart();
            yield return new WaitForSeconds(0.6f);
            yield return CutsceneKit.Fade(1f, 0.8f, Color.black);
            var ollie = d.Story.Child("ollie");
            yield return CutsceneKit.Line((ollie != null ? ollie.shortName : "Ollie") + ": " + T.Get("cycle.shell_line"), 5f, new Color(0.7f, 0.85f, 1f));
            // Julian được giải thoát khi đủ 5 em + đủ 7 cuộn băng; Bà Peake được tha khi đọc đủ 7 trang nhật ký
            bool julian = d.TapesHeard >= CycleInventory.TapeCount;
            bool peake = d.DiaryPagesRead >= FiveDaysDirector.DiaryPageCount;
            if (julian) AchievementService.Unlock("v11_julian_free");
            if (peake) AchievementService.Unlock("v11_peake_free");
            FiveDaysEnding.JulianFreed = julian; FiveDaysEnding.PeakeFreed = peake;
            if (FiveDaysEnding.Instance == null)
            {
                // không có cắt cảnh hình ảnh: kể bằng chữ trên nền đen
                for (int i = 1; i <= 4; i++)
                {
                    if (i == 4 && julian) yield return CutsceneKit.Line(T.Get("v11.free.julian"), 4.5f, new Color(0.85f, 0.9f, 0.95f));
                    if (i == 4 && peake) yield return CutsceneKit.Line(T.Get("v11.free.peake"), 4.5f, new Color(0.85f, 0.88f, 0.95f));
                    yield return CutsceneKit.Line(T.Get("cycle.free." + i), 4.2f, new Color(0.9f, 0.88f, 0.8f));
                }
            }
            if (d.Clock.Day <= 4) AchievementService.Unlock("v11_four_nights");
            if (Net.CoopSession.Active) AchievementService.Unlock("v11_together");
            if (d.Deaths == 0) AchievementService.Unlock("v11_sane");
            if (d.Nightmare) AchievementService.Unlock("v11_nightmare");
            // Thắng: vòng lặp khép lại (xóa ghi chú ván trước) và mở chế độ Ác Mộng
            LoopMemoryStore.MarkWon();
            LoopMemoryStore.Clear();
            EndingDirector.Instance?.Play(EndingId.Liberation);
        }

        static void Face(Transform t, Vector3 p) { var dir = p - t.position; dir.y = 0f; if (dir.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(dir); }

        void ShowChoices(System.Action<int> picked)
        {
            ModalUI.Open(this);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var dim = UIFactory.Panel("BW_RitualV10Choice", UIKit.TopLayer, new Color(0, 0, 0, 0.78f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            choiceUI = dim.gameObject;
            var title = UIKit.Label(dim.transform, T.Get("cycle.choose"), 40, UIKit.Ink, TextAlignmentOptions.Center, true, true);
            title.rectTransform.anchorMin = new Vector2(0.1f, 0.62f); title.rectTransform.anchorMax = new Vector2(0.9f, 0.74f);
            var col = UIKit.Column(dim.transform, "Choices", new Vector2(0.22f, 0.3f), new Vector2(0.78f, 0.58f), Vector2.zero, Vector2.zero, 10);
            UIKit.MenuButton(col, T.Get("cycle.choice_refuse"), () => picked(0), 32, 64);
            UIKit.MenuButton(col, T.Get("cycle.choice_accept"), () => picked(1), 32, 64);
        }
    }
}
