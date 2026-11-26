using Blackwood.Core;
using UnityEngine;

namespace Blackwood.Voice
{
    /// <summary>
    /// Con quỷ nhại giọng đồng đội (v11 AI_FEATURES "mimic", co-op): ghép vài khúc câu người kia vừa nói trong ván (kho
    /// <see cref="MicInput.Partner"/>, chỉ khi họ đã cho phép), làm méo (chậm giọng, lọc trầm, vọng) rồi phát 3D từ màn sương —
    /// sai chỗ, sai ngữ cảnh — để dụ người chơi đi lạc. Không sao chép giọng bằng AI.
    /// </summary>
    public static class MimicPlayer
    {
        static readonly System.Random rng = new System.Random();

        /// <summary>Phát tại vị trí <paramref name="at"/>. Trả về độ dài (giây), 0 nếu kho chưa có câu nào.</summary>
        public static float Play(Vector3 at)
        {
            var data = MicInput.Partner.Compose(rng);
            if (data == null || data.Length == 0) return 0f;
            var clip = AudioClip.Create("BW_Mimic", data.Length, 1, MicInput.Rate, false);
            clip.SetData(data, 0);
            var go = new GameObject("BW_DemonMimic");
            go.transform.position = at;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip; src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 4f; src.maxDistance = 45f;
            src.pitch = 0.86f; src.volume = AudioMix.Voice; src.dopplerLevel = 0f;
            var lp = go.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = 2600f;
            var echo = go.AddComponent<AudioEchoFilter>(); echo.delay = 140f; echo.decayRatio = 0.38f; echo.wetMix = 0.55f; echo.dryMix = 1f;
            src.Play();
            float len = data.Length / (float)MicInput.Rate / src.pitch;
            Object.Destroy(go, len + 1.5f);
            Object.Destroy(clip, len + 1.6f);
            return len;
        }
    }
}
