using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Âm thanh tổng hợp cho kịch bản v11: đốm sáng báo (tiếng gõ ly), đốm sáng của Ollie (giọt nước), hơi thở lạnh và tiếng cành gãy
    /// của con quỷ ngoài trời. Chạy riêng: <see cref="BuildV11"/> (menu Blackwood/Build/Audio v11).
    /// </summary>
    public static partial class BlackwoodAudioSynth
    {
        [UnityEditor.MenuItem("Blackwood/Build/Audio v11 (wisps + demon)")]
        public static void BuildV11Menu() => Debug.Log("Audio v11: " + string.Join(", ", BuildV11()));

        public static List<string> BuildV11()
        {
            var made = new List<string>();
            void W(string n, float[] d) { Write(n, d); made.Add(n); }
            W("sfx_wisp_warn", WispWarn());
            W("sfx_wisp_water_loop", WispWater(6f));
            W("sfx_demon_breath_loop", DemonBreath(8f));
            W("sfx_twig_snap", TwigSnap());
            UnityEditor.AssetDatabase.Refresh();
            return made;
        }

        // Hai tiếng gõ ly trong trẻo (bội âm lệch, tắt nhanh) + vệt lấp lánh mỏng
        static float[] WispWarn()
        {
            float sec = 1.1f; int n = (int)(SR * sec); var b = new float[n]; var r = new System.Random(1101);
            float[] partials = { 2637f, 4186f, 5920f, 7460f };
            float[] amps = { 0.55f, 0.3f, 0.18f, 0.08f };
            foreach (float at in new[] { 0.02f, 0.21f })
                for (int i = (int)(at * SR); i < n; i++)
                {
                    float t = (float)i / SR - at;
                    float s = 0f;
                    for (int k = 0; k < partials.Length; k++) s += Mathf.Sin(TAU * partials[k] * t) * amps[k] * Mathf.Exp(-t * (9f + k * 5f));
                    b[i] += s * (t < 0.002f ? t / 0.002f : 1f);
                }
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                b[i] += Mathf.Sin(TAU * (1800f + 600f * t) * t) * 0.05f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / sec)) + Noise(r) * 0.004f;
            }
            return Normalize(b, 0.7f);
        }

        // Giọt nước rơi lách tách + tiếng ngân rất nhỏ (vòng lặp)
        static float[] WispWater(float sec)
        {
            int n = (int)(SR * sec); var b = new float[n]; var r = new System.Random(808);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                b[i] = (Mathf.Sin(TAU * 220f * t) * 0.5f + Mathf.Sin(TAU * 221.3f * t) * 0.5f) * 0.035f * (0.8f + 0.2f * Mathf.Sin(TAU * 0.25f * t));
            }
            float next = 0.3f;
            while (next < sec - 0.3f)
            {
                int s0 = (int)(next * SR);
                float f0 = 900f + (float)r.NextDouble() * 700f;
                for (int i = 0; i < (int)(0.18f * SR) && s0 + i < n; i++)
                {
                    float t = (float)i / SR;
                    float f = f0 * (1f + 1.2f * Mathf.Exp(-t * 60f));
                    b[s0 + i] += Mathf.Sin(TAU * f * t) * Mathf.Exp(-t * 28f) * 0.5f;
                }
                next += 0.35f + (float)r.NextDouble() * 1.1f;
            }
            return Normalize(LoopFade(b, 0.3f), 0.4f);
        }

        // Hơi thở lạnh, rất chậm, sâu: nhiễu lọc thấp theo nhịp hít/thở 4 giây + tiếng ù dưới 40 Hz
        static float[] DemonBreath(float sec)
        {
            int n = (int)(SR * sec); var b = new float[n]; var r = new System.Random(1953);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float ph = Mathf.Repeat(t / 4f, 1f);
                float env = ph < 0.45f ? Mathf.Sin(Mathf.PI * ph / 0.45f) : ph < 0.55f ? 0f : Mathf.Sin(Mathf.PI * (ph - 0.55f) / 0.45f) * 0.8f;
                float w = Noise(r); lp += (w - lp) * 0.035f; lp2 += (lp - lp2) * 0.08f;
                float sub = Mathf.Sin(TAU * 38f * t) * 0.35f + Mathf.Sin(TAU * 57f * t) * 0.12f;
                b[i] = lp2 * 2.2f * env + sub * (0.6f + 0.4f * env);
            }
            return Normalize(LoopFade(b, 0.5f), 0.55f);
        }

        // Cành khô gãy: hai tiếng tách sắc + vụn gỗ
        static float[] TwigSnap()
        {
            float sec = 0.45f; int n = (int)(SR * sec); var b = new float[n]; var r = new System.Random(4242);
            float hp = 0f, prev = 0f;
            foreach (float at in new[] { 0.0f, 0.055f })
                for (int i = (int)(at * SR); i < n; i++)
                {
                    float t = (float)i / SR - at;
                    float w = Noise(r); hp = 0.92f * (hp + w - prev); prev = w;
                    b[i] += (hp * 0.9f + Mathf.Sin(TAU * 1700f * t) * 0.3f) * Mathf.Exp(-t * (at == 0f ? 70f : 45f));
                }
            for (int i = 0; i < n; i++) { float t = (float)i / SR; if (t > 0.08f) b[i] += Noise(r) * 0.12f * Mathf.Exp(-(t - 0.08f) * 18f) * (r.NextDouble() < 0.08 ? 1f : 0.2f); }
            return Normalize(b, 0.85f);
        }
    }
}
