using Blackwood.Core;
using Blackwood.UI;
using Blackwood.Voice;
using Unity.Netcode;
using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>
    /// Voice chat theo khoảng cách trong co-op (v11 AI_FEATURES "voicechat"), gắn trên hình người chơi (NetAvatar).
    /// Máy sở hữu: lấy mẫu micro, chỉ gửi khi đang nói (lọc theo độ to + giữ thêm 0,35 giây), nén μ-law 20 ms/gói, gửi thẳng sang máy
    /// đồng đội (gói không đảm bảo — mất gói thì bỏ qua). Máy kia: phát 3D tại đầu hình người chơi, to nhỏ theo khoảng cách (tối đa ~28 m).
    /// Nếu người nói cho phép, máy nghe gom vài câu vào <see cref="MicInput.Partner"/> để con quỷ nhại (chỉ trong bộ nhớ).
    /// Ai tắt voice chat thì không gửi và không nghe.
    /// </summary>
    public class NetVoice : NetworkBehaviour
    {
        public const int FrameSamples = MicInput.Rate / 50; // 20 ms
        const float GateDb = -50f, Hangover = 0.35f, LoudForMimic = -40f;

        AudioSource src;
        readonly VoiceJitterBuffer jitter = new VoiceJitterBuffer(MicInput.Rate * 2, MicInput.Rate / 10);
        readonly float[] frame = new float[FrameSamples];
        int frameFill; float hang, lastRecv = -1f;
        MicInput mic;

        /// <summary>Số gói đã gửi / nhận (kiểm thử).</summary>
        public int Sent { get; private set; }
        public int Received { get; private set; }
        public int Buffered => jitter.Buffered;
        public static NetVoice RemoteVoice { get; private set; }

        public override void OnNetworkSpawn()
        {
            if (IsOwner) return;
            RemoteVoice = this;
            var head = new GameObject("VoiceSource");
            head.transform.SetParent(transform, false);
            head.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            src = head.AddComponent<AudioSource>();
            src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 1.5f; src.maxDistance = 28f;
            src.dopplerLevel = 0f; src.loop = true; src.playOnAwake = false;
            src.clip = AudioClip.Create("BW_PartnerVoice", MicInput.Rate, 1, MicInput.Rate, true, OnAudioRead);
            src.Play();
        }

        public override void OnNetworkDespawn()
        {
            if (mic != null) mic.Samples -= OnMic;
            if (RemoteVoice == this) RemoteVoice = null;
        }

        void OnAudioRead(float[] data) => jitter.Read(data, data.Length);

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner)
            {
                if (mic == null && MicInput.Instance != null) { mic = MicInput.Instance; mic.Samples += OnMic; }
            }
            else
            {
                if (src != null) src.volume = BlackwoodSettings.VoiceChat ? AudioMix.Voice : 0f;
                // hết gói tới (người kia ngừng nói) → chốt câu đang gom cho con quỷ nhại
                if (lastRecv > 0f && Time.unscaledTime - lastRecv > 0.5f) { MicInput.Partner.EndUtterance(); lastRecv = -1f; }
            }
        }

        void OnMic(float[] s, int n)
        {
            if (!BlackwoodSettings.VoiceChat || !GameFlow.IsPlaying) { frameFill = 0; return; }
            for (int i = 0; i < n; i++)
            {
                frame[frameFill++] = s[i];
                if (frameFill < FrameSamples) continue;
                frameFill = 0;
                float db = MicLevel.Db(frame, FrameSamples);
                if (db > GateDb) hang = Hangover; else hang -= FrameSamples / (float)MicInput.Rate;
                if (hang > 0f) { VoiceRpc(VoiceCodec.Encode(frame, FrameSamples), BlackwoodSettings.AllowMimic); Sent++; }
            }
        }

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
        void VoiceRpc(byte[] data, bool mimicOk)
        {
            if (data == null || data.Length == 0) return;
            Received++;
            lastRecv = Time.unscaledTime;
            if (!BlackwoodSettings.VoiceChat) return;
            var pcm = VoiceCodec.Decode(data);
            jitter.Write(pcm, pcm.Length);
            if (mimicOk) MicInput.Partner.Feed(pcm, pcm.Length, MicLevel.Db(pcm, pcm.Length) > LoudForMimic);
        }
    }
}
