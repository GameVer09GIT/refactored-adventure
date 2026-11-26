using System;
using Blackwood.Core;
using Blackwood.UI;
using UnityEngine;

namespace Blackwood.Voice
{
    /// <summary>
    /// Micro của người chơi (v11 AI_FEATURES "mic" + "voicechat"). Chỉ mở thiết bị khi người chơi đã bật một tính năng micro trong
    /// Cài đặt (mặc định tắt) và đang chơi, hoặc khi bảng Cài đặt cần hiện mức micro. Đo độ to → tiếng động trong game (thì thầm an toàn,
    /// la hét thì quái quanh đó nghe thấy, đang trốn càng xa); phát mẫu âm cho voice chat. Âm thanh không được lưu.
    /// </summary>
    public class MicInput : MonoBehaviour
    {
        public const int Rate = 16000;
        public static MicInput Instance { get; private set; }
        /// <summary>Kiểm thử tự động: không bao giờ mở micro thật (chỉ nhận mẫu qua <see cref="Inject"/>).</summary>
        public static bool SimulatedOnly;
        /// <summary>Bảng Cài đặt đang hiện thanh mức micro.</summary>
        public static bool MeterRequested;
        /// <summary>Câu nói của đồng đội (co-op, khi họ cho phép) để con quỷ nhại — chỉ trong bộ nhớ.</summary>
        public static readonly MimicBank Partner = new MimicBank(Rate);

        /// <summary>Mẫu âm mới (16 kHz, mono).</summary>
        public event Action<float[], int> Samples;
        public float LevelDb { get; private set; } = -100f;
        public bool DeviceOpen => clip != null;
        public static bool HasDevice => Microphone.devices != null && Microphone.devices.Length > 0;
        /// <summary>Số lần đã phát tiếng động từ giọng nói (cho kiểm thử).</summary>
        public int NoiseEvents { get; private set; }
        public float LastNoiseRadius { get; private set; }

        AudioClip clip; int lastPos; float[] chunk = new float[Rate]; float lastSampleTime, noiseCooldown;
        PlayerController player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("BW_Mic");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MicInput>();
        }

        static bool FeatureOn => BlackwoodSettings.MicNoise || BlackwoodSettings.VoiceChat;

        void Update()
        {
            bool want = FeatureOn && GameFlow.IsPlaying || MeterRequested;
            if (want && !DeviceOpen && !SimulatedOnly) Open();
            else if ((!want || SimulatedOnly) && DeviceOpen) Close();
            if (DeviceOpen) Pull();
            if (Time.unscaledTime - lastSampleTime > 0.25f) LevelDb = Mathf.MoveTowards(LevelDb, -100f, 200f * Time.unscaledDeltaTime);
            EmitNoise();
        }

        void OnDisable() => Close();

        void Open()
        {
            if (!HasDevice) return;
            clip = Microphone.Start(null, true, 1, Rate);
            lastPos = 0;
        }

        void Close()
        {
            if (clip == null) return;
            Microphone.End(null);
            Destroy(clip);
            clip = null;
        }

        void Pull()
        {
            int pos = Microphone.GetPosition(null);
            if (pos < 0 || pos == lastPos) return;
            int total = clip.samples;
            int n = pos > lastPos ? pos - lastPos : total - lastPos + pos;
            if (n > chunk.Length) n = chunk.Length;
            // đọc tối đa hai khúc (vòng qua cuối clip)
            int first = Math.Min(n, total - lastPos);
            var a = new float[first];
            clip.GetData(a, lastPos);
            Array.Copy(a, 0, chunk, 0, first);
            if (n > first)
            {
                var b = new float[n - first];
                clip.GetData(b, 0);
                Array.Copy(b, 0, chunk, first, n - first);
            }
            lastPos = pos;
            Process(chunk, n);
        }

        /// <summary>Đưa mẫu âm vào như từ micro (kiểm thử tự động).</summary>
        public void Inject(float[] s, int n) => Process(s, n);

        void Process(float[] s, int n)
        {
            if (n <= 0) return;
            float db = MicLevel.Db(s, n);
            LevelDb = db > LevelDb ? db : Mathf.Lerp(LevelDb, db, 0.35f);
            lastSampleTime = Time.unscaledTime;
            Samples?.Invoke(s, n);
        }

        /// <summary>Giọng to → tiếng động tại chỗ người chơi; co-op thì báo cả máy kia (quái có thể đang do máy kia điều khiển).</summary>
        void EmitNoise()
        {
            if (!FeatureOn || !GameFlow.IsPlaying || Time.time < noiseCooldown) return;
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
            float r = MicLevel.NoiseRadius(LevelDb, AI.HidingSpot.Current != null);
            if (r <= 0f) return;
            noiseCooldown = Time.time + 0.6f;
            NoiseEvents++; LastNoiseRadius = r;
            var p = player.transform.position;
            GameEvents.RaiseNoise(p, r, NoiseType.Voice);
            Net.CoopWorldSync.Instance?.RelayNoise(p, r);
        }
    }
}
