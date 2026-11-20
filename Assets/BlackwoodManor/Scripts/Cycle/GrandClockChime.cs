using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Đồng hồ lớn tầng 2: con lắc đung đưa, ban đêm điểm chuông 15 phút một lần (Henry lao tới), ban ngày con lắc đứng yên
    /// (mới gỡ được đồng hồ bỏ túi). Henry được hóa giải thì đồng hồ ngừng điểm chuông (§5.2).
    /// </summary>
    public class GrandClockChime : MonoBehaviour
    {
        [SerializeField] private Transform pendulum;
        [SerializeField] private AudioSource tick;
        [SerializeField] private AudioSource bell;

        public void Configure(Transform pend, AudioSource tickSrc, AudioSource bellSrc) { pendulum = pend; tick = tickSrc; bell = bellSrc; }

        bool subscribed;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            if (!subscribed) { d.Chimed += OnChime; subscribed = true; }
            var henry = d.Child("henry");
            bool running = d.Clock.IsNight && (henry == null || henry.Stage < ChildStage.Helping);
            if (pendulum != null) pendulum.localRotation = Quaternion.Euler(0f, 0f, running ? Mathf.Sin(Time.time * Mathf.PI) * 9f : 0f);
            if (tick != null)
            {
                if (running && !tick.isPlaying) tick.Play();
                else if (!running && tick.isPlaying) tick.Stop();
            }
        }

        private void OnDestroy() { if (subscribed && FiveDaysDirector.Instance != null) FiveDaysDirector.Instance.Chimed -= OnChime; }

        void OnChime() { if (bell != null && bell.clip != null) bell.PlayOneShot(bell.clip, Core.AudioMix.Sfx); }
    }
}
