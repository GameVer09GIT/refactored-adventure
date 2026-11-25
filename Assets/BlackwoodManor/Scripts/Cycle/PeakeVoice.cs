using Blackwood.AI;
using Blackwood.Core;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Lời thoại Bà Peake ở chế độ Năm Ngày (kịch bản v11, PHẦN 20): đi tuần lẩm bẩm gọi tên các em, nghe tiếng động,
    /// thấy người chơi, bị rọi đèn, khi đồng hồ điểm, khi người chơi trốn thoát. Giọng phát 3D tại chỗ bà đứng
    /// (clip "peake_&lt;i&gt;_&lt;vi|en&gt;" qua <see cref="ChildVoice"/>); phụ đề chỉ hiện khi người chơi ở gần.
    /// </summary>
    public class PeakeVoice : MonoBehaviour
    {
        [Tooltip("Khoảng cách hiện phụ đề")] [SerializeField] private float subtitleRange = 16f;
        [Tooltip("Khoảng nghỉ giữa hai câu lẩm bẩm khi đi tuần (giây)")] [SerializeField] private Vector2 patrolGap = new Vector2(35f, 70f);

        /// <summary>Co-op: máy đang điều khiển Bà Peake vừa nói câu số i (NetMonster phát lại ở máy kia).</summary>
        public static event System.Action<int> Spoke;
        public static PeakeVoice Instance { get; private set; }
        void Awake() => Instance = this;

        HousekeeperAI hk; AudioSource src; PlayerController player;
        float nextPatrol, nextAny;

        void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            if (hk == null)
            {
                hk = HousekeeperAI.Instance;
                if (hk == null || !hk.FiveDaysMode) { hk = null; return; }
                hk.StateChanged += OnState; hk.Flinched += () => Say(4, true); hk.Summoned += () => Say(5, false);
                src = hk.gameObject.AddComponent<AudioSource>();
                src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 2f; src.maxDistance = 26f; src.playOnAwake = false; src.dopplerLevel = 0f;
                nextPatrol = Time.time + Random.Range(patrolGap.x, patrolGap.y);
            }
            if (!GameFlow.IsPlaying || hk.Dormant || hk.RemoteControlled) return;
            if (hk.State == HousekeeperState.Patrol && Time.time > nextPatrol)
            {
                nextPatrol = Time.time + Random.Range(patrolGap.x, patrolGap.y);
                Say(Random.value < 0.5f ? 0 : 1, false);
            }
        }

        void OnDestroy() { if (hk != null) hk.StateChanged -= OnState; }

        void OnState(HousekeeperState from, HousekeeperState to)
        {
            if (to == HousekeeperState.Suspicious && from == HousekeeperState.Patrol) Say(2, false);
            else if (to == HousekeeperState.Hunt && from != HousekeeperState.Stunned) Say(3, true);
            else if (from == HousekeeperState.Hunt && (to == HousekeeperState.Suspicious || to == HousekeeperState.Patrol)) Say(6, false);
        }

        /// <summary>Đêm cuối: các em gọi tên bà.</summary>
        public static void FinalNight()
        {
            var c = ChildVoice.Clip("peake_7");
            if (c != null) AudioSource.PlayClipAtPoint(c, Camera.main != null ? Camera.main.transform.position : Vector3.zero, AudioMix.Voice);
        }

        /// <summary>Co-op: phát câu máy kia vừa nói (không phát lại sự kiện).</summary>
        public void PlayRemote(int i) { if (hk != null) Play(i); }

        void Say(int i, bool urgent)
        {
            if (hk == null || hk.Dormant || hk.RemoteControlled || (!urgent && Time.time < nextAny)) return;
            Play(i);
            Spoke?.Invoke(i);
        }

        void Play(int i)
        {
            nextAny = Time.time + 8f;
            var d = FiveDaysDirector.Instance;
            var c = ChildVoice.Clip("peake_" + i);
            if (c != null && src != null) { src.Stop(); src.clip = c; src.volume = AudioMix.Voice; src.Play(); }
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player != null && Vector3.Distance(player.transform.position, hk.transform.position) < subtitleRange && d != null)
                BlackwoodHUD.Subtitle(T.Get("v11n.peake_name") + ": " + StoryText.Peake(d.Story, i), 3f);
        }
    }
}
