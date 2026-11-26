using System;
using System.Collections.Generic;

namespace Blackwood.Voice
{
    /// <summary>Mã hóa μ-law (G.711) cho voice chat: mỗi mẫu 16-bit nén còn 1 byte (16 kHz → 16 KB/giây).</summary>
    public static class VoiceCodec
    {
        const int Bias = 0x84, Clip = 32635;

        public static byte Encode(float s)
        {
            int pcm = (int)(Math.Max(-1f, Math.Min(1f, s)) * 32767f);
            int sign = (pcm >> 8) & 0x80;
            if (sign != 0) pcm = -pcm;
            if (pcm > Clip) pcm = Clip;
            pcm += Bias;
            int exponent = 7;
            for (int mask = 0x4000; (pcm & mask) == 0 && exponent > 0; mask >>= 1) exponent--;
            int mantissa = (pcm >> (exponent + 3)) & 0x0F;
            return (byte)~(sign | (exponent << 4) | mantissa);
        }

        public static float Decode(byte b)
        {
            int u = ~b & 0xFF;
            int sign = u & 0x80, exponent = (u >> 4) & 0x07, mantissa = u & 0x0F;
            int pcm = ((mantissa << 3) + Bias) << exponent;
            pcm -= Bias;
            return (sign != 0 ? -pcm : pcm) / 32768f;
        }

        public static byte[] Encode(float[] s, int n)
        {
            var o = new byte[n];
            for (int i = 0; i < n; i++) o[i] = Encode(s[i]);
            return o;
        }

        public static float[] Decode(byte[] b)
        {
            var o = new float[b.Length];
            for (int i = 0; i < b.Length; i++) o[i] = Decode(b[i]);
            return o;
        }
    }

    /// <summary>
    /// Độ to giọng thật của người chơi → tiếng động trong game (v11 AI_FEATURES "mic"): thì thầm thì an toàn, nói to/la hét
    /// thì quái quanh đó nghe thấy; đang trốn mà la lên thì càng xa.
    /// </summary>
    public static class MicLevel
    {
        /// <summary>Dưới mức này coi như thì thầm / im lặng (dBFS).</summary>
        public const float Whisper = -36f;
        /// <summary>Từ mức này là la hét (bán kính tối đa).</summary>
        public const float Shout = -12f;
        public const float MinRadius = 6f, MaxRadius = 24f, HidingFactor = 1.5f;

        public static float Db(float[] s, int n)
        {
            if (s == null || n <= 0) return -100f;
            double sum = 0;
            for (int i = 0; i < n; i++) sum += s[i] * s[i];
            double rms = Math.Sqrt(sum / n);
            return (float)(20.0 * Math.Log10(Math.Max(rms, 1e-5)));
        }

        public static float NoiseRadius(float db, bool hiding)
        {
            if (db < Whisper) return 0f;
            float k = Math.Max(0f, Math.Min(1f, (db - Whisper) / (Shout - Whisper)));
            float r = MinRadius + (MaxRadius - MinRadius) * k;
            return hiding ? r * HidingFactor : r;
        }
    }

    /// <summary>
    /// Bộ đệm phát voice chat (an toàn đa luồng — luồng âm thanh đọc, luồng chính ghi). Chờ đủ ~100 ms mới phát để chống giật;
    /// hết dữ liệu thì phát im lặng và chờ đầy lại.
    /// </summary>
    public class VoiceJitterBuffer
    {
        readonly float[] ring;
        int read, write, count;
        readonly int prime;
        bool primed;
        readonly object gate = new object();

        public VoiceJitterBuffer(int capacity, int primeSamples) { ring = new float[capacity]; prime = primeSamples; }

        public int Buffered { get { lock (gate) return count; } }

        public void Write(float[] src, int n)
        {
            lock (gate)
            {
                for (int i = 0; i < n; i++)
                {
                    if (count == ring.Length) { read = (read + 1) % ring.Length; count--; } // đầy: bỏ mẫu cũ nhất (giữ độ trễ thấp)
                    ring[write] = src[i]; write = (write + 1) % ring.Length; count++;
                }
                if (count >= prime) primed = true;
            }
        }

        /// <summary>Đọc n mẫu; thiếu thì điền 0. Trả về số mẫu thật đã đọc.</summary>
        public int Read(float[] dst, int n)
        {
            lock (gate)
            {
                int got = 0;
                if (primed)
                    for (; got < n && count > 0; got++) { dst[got] = ring[read]; read = (read + 1) % ring.Length; count--; }
                for (int i = got; i < n; i++) dst[i] = 0f;
                if (count == 0) primed = false;
                return got;
            }
        }
    }

    /// <summary>
    /// Kho câu nói của đồng đội cho con quỷ nhại (v11 AI_FEATURES "mimic", chỉ khi người nói đã đồng ý): gom các đoạn nói liền
    /// 0,8–4 giây, giữ tối đa vài đoạn mới nhất trong bộ nhớ (không ghi ra đĩa, xóa khi rời phòng).
    /// </summary>
    public class MimicBank
    {
        public const int MaxSnippets = 6;
        public readonly int Rate;
        public float MinSeconds = 0.8f, MaxSeconds = 4f, SilenceToClose = 0.3f; // < thời gian giữ cổng voice chat (0,35 s)

        readonly List<float[]> snippets = new List<float[]>();
        readonly List<float> current = new List<float>();
        int silent;

        public MimicBank(int rate) { Rate = rate; }

        public int Count => snippets.Count;
        public IReadOnlyList<float[]> Snippets => snippets;

        public void Feed(float[] s, int n, bool loud)
        {
            if (loud)
            {
                for (int i = 0; i < n; i++) current.Add(s[i]);
                silent = 0;
                if (current.Count >= MaxSeconds * Rate) Close();
            }
            else if (current.Count > 0)
            {
                for (int i = 0; i < n; i++) current.Add(s[i]);
                silent += n;
                if (silent >= SilenceToClose * Rate) Close();
            }
        }

        void Close()
        {
            int keep = current.Count - silent; // bỏ đuôi im lặng
            if (keep >= MinSeconds * Rate)
            {
                snippets.Add(current.GetRange(0, keep).ToArray());
                while (snippets.Count > MaxSnippets) snippets.RemoveAt(0);
            }
            current.Clear(); silent = 0;
        }

        /// <summary>Người nói đã ngừng (không còn gói tới): chốt câu đang gom.</summary>
        public void EndUtterance() { if (current.Count > 0) Close(); }

        public void Clear() { snippets.Clear(); current.Clear(); silent = 0; }

        /// <summary>
        /// "Cắt ghép và làm méo": lấy một khúc ngẫu nhiên từ một hoặc hai đoạn, nối lại, thêm rung biên độ chậm và bão hòa nhẹ.
        /// Kết quả cùng tần số lấy mẫu; trả null nếu kho rỗng.
        /// </summary>
        public float[] Compose(Random rng)
        {
            if (snippets.Count == 0) return null;
            var parts = new List<float>();
            int pieces = snippets.Count > 1 ? 2 : 1;
            for (int p = 0; p < pieces; p++)
            {
                var sn = snippets[rng.Next(snippets.Count)];
                int len = Math.Min(sn.Length, (int)(Rate * (0.6 + rng.NextDouble() * 0.9)));
                int start = rng.Next(Math.Max(1, sn.Length - len + 1));
                for (int i = 0; i < len; i++) parts.Add(sn[start + i]);
                if (p + 1 < pieces) for (int i = 0; i < Rate / 8; i++) parts.Add(0f);
            }
            var o = parts.ToArray();
            for (int i = 0; i < o.Length; i++)
            {
                double t = (double)i / Rate;
                float wob = (float)(0.75 + 0.25 * Math.Sin(2 * Math.PI * 23 * t));
                float x = o[i] * 1.6f * wob;
                o[i] = (float)Math.Tanh(x) * 0.8f;
            }
            return o;
        }
    }
}
