using Blackwood.Horror;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Hiệu ứng thế giới của chế độ Năm Ngày: mưa to lúc nửa đêm (hạt mưa quanh camera khi ở ngoài trời), Rosie được hóa giải thì
    /// thắp các ngọn đèn dọc đường giữa các nhà (ngoài trời bớt tối), đèn lồng vỡ ở bãi tro tự sáng lờ mờ ban đêm.
    /// </summary>
    public class CycleWorldFX : MonoBehaviour
    {
        [SerializeField] private ParticleSystem rain;
        [SerializeField] private Light[] pathLamps = new Light[0];
        [SerializeField] private Light ashLantern;

        public void Configure(ParticleSystem rainFx, Light[] lamps, Light lantern) { rain = rainFx; pathLamps = lamps; ashLantern = lantern; }

        Transform cam;
        float lampK;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            if (cam == null) { var pc = FindFirstObjectByType<PlayerController>(); if (pc != null) cam = pc.playerCamera; }
            if (rain != null)
            {
                bool on = d.IsRaining && StormDirector.PlayerOutdoors;
                if (cam != null) rain.transform.position = cam.position + Vector3.up * 6f;
                var em = rain.emission;
                em.rateOverTime = Mathf.MoveTowards(em.rateOverTime.constant, on ? 1400f : 0f, Time.deltaTime * 700f);
                if (!rain.isPlaying) rain.Play();
            }
            var rosie = d.Child("rosie");
            bool lampsOn = d.Clock.IsNight && rosie != null && rosie.Stage >= ChildStage.Helping;
            lampK = Mathf.MoveTowards(lampK, lampsOn ? 1f : 0f, Time.deltaTime * 0.5f);
            foreach (var l in pathLamps)
            {
                if (l == null) continue;
                l.enabled = lampK > 0.01f;
                l.intensity = lampK * 2.2f * (0.92f + 0.08f * Mathf.PerlinNoise(Time.time * 3f, l.GetInstanceID() * 0.01f));
            }
            if (ashLantern != null)
            {
                bool glow = d.Clock.IsNight && (rosie == null || rosie.Stage < ChildStage.Ready);
                ashLantern.enabled = glow;
                if (glow) ashLantern.intensity = 0.45f + 0.25f * Mathf.PerlinNoise(Time.time * 2.3f, 7f);
            }
        }
    }
}
