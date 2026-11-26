using Blackwood.Core;
using Blackwood.Voice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Blackwood.UI
{
    /// <summary>
    /// Thanh mức micro trong Cài đặt: chỉ mở micro khi đã bật ít nhất một tính năng micro và bảng đang hiện; vạch dọc đánh dấu
    /// ngưỡng "thì thầm" (dưới vạch là an toàn) để người chơi tự thử.
    /// </summary>
    public class MicMeter : MonoBehaviour
    {
        Image fill; TextMeshProUGUI label; RectTransform bar;
        string title;

        public static MicMeter Create(Transform row, string title)
        {
            var l = UIKit.Label(row, title, 26, UIKit.Ink, TextAlignmentOptions.MidlineLeft);
            l.rectTransform.anchorMax = new Vector2(0.45f, 1);
            var bg = UIFactory.Panel("MicBar", row, new Color(1f, 1f, 1f, 0.08f), new Vector2(0.48f, 0.35f), new Vector2(1f, 0.65f), Vector2.zero, Vector2.zero);
            var fill = UIFactory.Panel("Fill", bg.transform, new Color(0.75f, 0.72f, 0.66f), new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, Vector2.zero);
            float wk = Mathf.InverseLerp(-60f, 0f, MicLevel.Whisper);
            UIFactory.Panel("Whisper", bg.transform, new Color(0.9f, 0.25f, 0.2f, 0.9f), new Vector2(wk, -0.3f), new Vector2(wk, 1.3f), new Vector2(-1, 0), new Vector2(1, 0));
            var m = row.gameObject.AddComponent<MicMeter>();
            m.fill = fill; m.label = l; m.bar = bg.rectTransform; m.title = title;
            return m;
        }

        void OnEnable() => MicInput.MeterRequested = BlackwoodSettings.MicNoise || BlackwoodSettings.VoiceChat;
        void OnDisable() => MicInput.MeterRequested = false;

        void Update()
        {
            MicInput.MeterRequested = BlackwoodSettings.MicNoise || BlackwoodSettings.VoiceChat;
            var mic = MicInput.Instance;
            bool live = MicInput.MeterRequested && mic != null && (mic.DeviceOpen || MicInput.SimulatedOnly);
            float k = live ? Mathf.InverseLerp(-60f, 0f, mic.LevelDb) : 0f;
            fill.rectTransform.anchorMax = new Vector2(k, 1f);
            fill.color = live && mic.LevelDb >= MicLevel.Whisper ? new Color(0.95f, 0.45f, 0.3f) : new Color(0.75f, 0.72f, 0.66f);
            label.text = MicInput.MeterRequested && !MicInput.HasDevice && !MicInput.SimulatedOnly ? title + " — " + T.Get("ui.mic_none") : title;
        }
    }
}
