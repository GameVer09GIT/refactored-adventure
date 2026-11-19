using Blackwood.Core;
using UnityEngine;

namespace Blackwood.Horror
{
    /// <summary>
    /// Dải sương quanh khuôn viên: ra khỏi vùng chơi (vòng đỏ) thì sương dày dần, tiếng gió thì thầm và nhịp tim to dần;
    /// tới vòng xanh thì bị hù và chết (Luật Giữ Mồi). Chỉ chạy khi <see cref="GameFlow.IsPlaying"/>.
    /// Sương gốc của scene được giữ lại và trả về khi người chơi quay vào vùng chơi.
    /// </summary>
    public class FogBoundary : MonoBehaviour
    {
        [SerializeField] private FogBoundaryConfig config;
        [Tooltip("Tiếng gió/thì thầm lặp trong sương")]
        [SerializeField] private AudioClip whisperLoop;
        [Tooltip("Nhịp tim lặp khi trắng xóa")]
        [SerializeField] private AudioClip heartbeatLoop;

        private Transform player;
        private Camera cam;
        private float camFar;
        private CameraClearFlags camClear;
        private Color camBg;
        private AudioSource whisper, heart;
        private float baseDensity;
        private Color baseColor;
        private bool applied, caught;

        public FogBand.Stage CurrentStage { get; private set; }
        public float CurrentDistance { get; private set; }

        public void Configure(FogBoundaryConfig cfg, AudioClip whisperClip, AudioClip heartClip)
        {
            config = cfg; whisperLoop = whisperClip; heartbeatLoop = heartClip;
        }

        private void Awake()
        {
            whisper = MakeSource(whisperLoop);
            heart = MakeSource(heartbeatLoop);
        }

        private AudioSource MakeSource(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f;
            return s;
        }

        private void OnEnable() => DeathScreenManager.OnPlayerRespawned += OnRespawned;
        private void OnDisable() { DeathScreenManager.OnPlayerRespawned -= OnRespawned; Restore(); }

        private void OnRespawned() { caught = false; Restore(); }

        private void Update()
        {
            if (config == null) return;
            if (player == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc == null) return;
                player = pc.transform;
                cam = pc.playerCamera != null ? pc.playerCamera.GetComponent<Camera>() : null;
            }
            if (!GameFlow.IsPlaying) { Fade(0f); return; }

            var p = player.position;
            CurrentDistance = FogBand.DistanceOutside(config.playArea, new Vector2(p.x, p.z));
            CurrentStage = FogBand.StageAt(CurrentDistance, config.thickFrom, config.whiteFrom, config.caughtAt);

            if (CurrentStage == FogBand.Stage.Inside) { Restore(); return; }

            if (!applied)
            {
                baseDensity = RenderSettings.fogDensity; baseColor = RenderSettings.fogColor; applied = true;
                if (cam != null) { camFar = cam.farClipPlane; camClear = cam.clearFlags; camBg = cam.backgroundColor; }
            }
            float k = FogBand.Density01(CurrentDistance, config.caughtAt);
            RenderSettings.fogDensity = Mathf.Lerp(baseDensity, config.maxDensity, k);
            RenderSettings.fogColor = Color.Lerp(baseColor, config.deepColor, k);
            // Trời cũng chìm trong sương: nền camera = màu sương, tầm nhìn rút dần (sát vòng xanh chỉ còn vài mét)
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = RenderSettings.fogColor;
                cam.farClipPlane = Mathf.Lerp(camFar, config.minViewDistance, k);
            }
            Fade(k);

            if (CurrentStage == FogBand.Stage.Caught && !caught)
            {
                caught = true;
                if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.TriggerJumpscareSequence();
            }
        }

        private void Fade(float k)
        {
            float wv = config != null ? config.maxVolume * k : 0f;
            float hv = config != null && CurrentStage >= FogBand.Stage.WhiteOut ? config.maxVolume * k : 0f;
            Set(whisper, wv); Set(heart, hv);
        }

        private static void Set(AudioSource s, float v)
        {
            if (s == null || s.clip == null) return;
            s.volume = Mathf.MoveTowards(s.volume, v, Time.unscaledDeltaTime * 1.5f);
            if (s.volume > 0.001f && !s.isPlaying) s.Play();
            else if (s.volume <= 0.001f && s.isPlaying) s.Stop();
        }

        private void Restore()
        {
            if (applied)
            {
                RenderSettings.fogDensity = baseDensity; RenderSettings.fogColor = baseColor; applied = false;
                if (cam != null) { cam.farClipPlane = camFar; cam.clearFlags = camClear; cam.backgroundColor = camBg; }
            }
            Fade(0f);
        }
    }
}
