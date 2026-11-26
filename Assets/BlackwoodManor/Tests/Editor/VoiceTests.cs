using System;
using Blackwood.Voice;
using NUnit.Framework;

namespace Blackwood.Tests
{
    /// <summary>Micro (v11): mã hóa μ-law, độ to → tiếng động, bộ đệm voice chat, kho câu cho con quỷ nhại.</summary>
    public class VoiceTests
    {
        static float[] Tone(float amp, int n, int rate = 16000)
        {
            var s = new float[n];
            for (int i = 0; i < n; i++) s[i] = amp * (float)Math.Sin(2 * Math.PI * 220 * i / rate);
            return s;
        }

        [Test]
        public void MuLawRoundTripsCloseEnough()
        {
            foreach (var x in new[] { 0f, 0.01f, -0.2f, 0.5f, -0.9f, 1f })
                Assert.AreEqual(x, VoiceCodec.Decode(VoiceCodec.Encode(x)), Math.Max(0.004f, Math.Abs(x) * 0.07f), "x=" + x);
            var t = Tone(0.3f, 320);
            var back = VoiceCodec.Decode(VoiceCodec.Encode(t, t.Length));
            Assert.AreEqual(320, back.Length);
            Assert.AreEqual(MicLevel.Db(t, t.Length), MicLevel.Db(back, back.Length), 0.5f);
        }

        [Test]
        public void WhisperIsSafeShoutIsLoudHidingIsLouder()
        {
            Assert.AreEqual(0f, MicLevel.NoiseRadius(MicLevel.Db(Tone(0.005f, 1600), 1600), false)); // thì thầm
            float talk = MicLevel.NoiseRadius(MicLevel.Db(Tone(0.05f, 1600), 1600), false);
            float shout = MicLevel.NoiseRadius(MicLevel.Db(Tone(0.6f, 1600), 1600), false);
            Assert.Greater(talk, 0f);
            Assert.Greater(shout, talk);
            Assert.AreEqual(MicLevel.MaxRadius, shout, 0.01f);
            Assert.AreEqual(shout * MicLevel.HidingFactor, MicLevel.NoiseRadius(MicLevel.Db(Tone(0.6f, 1600), 1600), true), 0.01f);
            Assert.AreEqual(-100f, MicLevel.Db(null, 0));
        }

        [Test]
        public void JitterBufferWaitsThenPlaysInOrderAndPadsSilence()
        {
            var j = new VoiceJitterBuffer(1000, 100);
            var outp = new float[50];
            j.Write(new float[] { 1, 2, 3 }, 3);
            Assert.AreEqual(0, j.Read(outp, 50)); // chưa đủ để phát
            var more = new float[100]; for (int i = 0; i < 100; i++) more[i] = 10 + i;
            j.Write(more, 100);
            Assert.AreEqual(50, j.Read(outp, 50));
            Assert.AreEqual(1f, outp[0]); Assert.AreEqual(3f, outp[2]); Assert.AreEqual(10f, outp[3]);
            Assert.AreEqual(53, j.Read(outp, 50) + j.Read(outp, 50));
            Assert.AreEqual(0f, outp[49]); // hết dữ liệu → im lặng
        }

        [Test]
        public void MimicBankKeepsOnlyRealSentences()
        {
            var b = new MimicBank(16000);
            var loud = Tone(0.3f, 1600); var quiet = new float[1600];
            for (int k = 0; k < 3; k++) b.Feed(loud, 1600, true);   // 0,3 giây — quá ngắn
            for (int k = 0; k < 5; k++) b.Feed(quiet, 1600, false);
            Assert.AreEqual(0, b.Count);
            for (int k = 0; k < 15; k++) b.Feed(loud, 1600, true);  // 1,5 giây
            for (int k = 0; k < 5; k++) b.Feed(quiet, 1600, false);
            Assert.AreEqual(1, b.Count);
            Assert.AreEqual(15 * 1600, b.Snippets[0].Length);       // đã bỏ đuôi im lặng
            for (int s = 0; s < 10; s++) { for (int k = 0; k < 12; k++) b.Feed(loud, 1600, true); for (int k = 0; k < 5; k++) b.Feed(quiet, 1600, false); }
            Assert.AreEqual(MimicBank.MaxSnippets, b.Count);
            var mix = b.Compose(new Random(3));
            Assert.IsNotNull(mix);
            foreach (var x in mix) Assert.LessOrEqual(Math.Abs(x), 0.81f);
            b.Clear();
            Assert.IsNull(b.Compose(new Random(1)));
            // voice chat ngừng gửi khi im lặng: chốt câu khi không còn gói tới
            for (int k = 0; k < 10; k++) b.Feed(loud, 1600, true);
            Assert.AreEqual(0, b.Count);
            b.EndUtterance();
            Assert.AreEqual(1, b.Count);
        }
    }
}
