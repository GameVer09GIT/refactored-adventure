using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Kính sau mờ hơi sương: một tấm phủ sát mặt kính, texture hơi nước sinh ngẫu nhiên; dấu tay "lau" hơi nước thành hình bàn tay
    /// (thấy rõ cảnh bên ngoài qua dấu tay).
    /// </summary>
    public class MistGlass : MonoBehaviour
    {
        const int W = 512, H = 290;
        Texture2D tex; Color32[] px; float[] mist;

        // Mặt kính sau của BW_Sedan (đo từ lưới, hệ tọa độ của xe): mép dưới (y 0,87, z −1,53), mép trên (y 1,38, z −0,92), rộng ±0,78
        static readonly Vector3 Bottom = new Vector3(0f, 0.87f, -1.53f), Top = new Vector3(0f, 1.38f, -0.92f);

        public static MistGlass Create(Transform car)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "BW_MistGlass";
            q.transform.SetParent(car, false);
            var up = (Top - Bottom).normalized;
            var normalIn = Vector3.Cross(Vector3.right, up); // hướng vào trong xe
            q.transform.localPosition = (Top + Bottom) * 0.5f - normalIn * 0.02f; // sát mặt ngoài kính (cảnh quay từ phía sau xe)
            q.transform.localRotation = Quaternion.LookRotation(-normalIn, up);
            q.transform.localScale = new Vector3(1.5f, (Top - Bottom).magnitude * 1.05f, 1f);
            var g = q.AddComponent<MistGlass>();
            g.Build(q.GetComponent<Renderer>());
            return g;
        }

        void Build(Renderer r)
        {
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            px = new Color32[W * H]; mist = new float[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.018f, y * 0.018f) * 0.6f + Mathf.PerlinNoise(x * 0.09f + 7f, y * 0.09f) * 0.4f;
                    float edge = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y)) / 40f;
                    float a = Mathf.Lerp(0.5f, 0.72f, n) * Mathf.Clamp01(0.6f + edge);
                    // vệt nước chảy xuống: dải mảnh mờ hơn, mềm hai bên
                    float streak = Mathf.PerlinNoise(x * 0.35f, 3.1f);
                    if (streak > 0.78f) a *= Mathf.Lerp(1f, 0.6f, (streak - 0.78f) / 0.22f) * Mathf.Lerp(1f, 0.85f, (float)y / H);
                    mist[y * W + x] = a;
                }
            Apply();
            var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Apply()
        {
            for (int i = 0; i < px.Length; i++) { byte a = (byte)(Mathf.Clamp01(mist[i]) * 255f); px[i] = new Color32(108, 113, 119, a); }
            tex.SetPixels32(px); tex.Apply(false);
        }

        void OnDestroy() { if (tex != null) Destroy(tex); }

        /// <summary>Độ phủ hình bàn tay tại điểm (u, v) trong hệ tọa độ bàn tay (đơn vị: chiều dài bàn tay), 0..1.</summary>
        static float Hand(float u, float v)
        {
            float palm = Ellipse(u, v + 0.18f, 0.24f, 0.26f);
            float f = 0f;
            float[] fx = { -0.17f, -0.06f, 0.05f, 0.15f }, len = { 0.24f, 0.3f, 0.28f, 0.21f };
            for (int i = 0; i < 4; i++) f = Mathf.Max(f, Capsule(u, v, fx[i], 0.04f, fx[i] * 1.25f, 0.04f + len[i], 0.048f));
            float thumb = Capsule(u, v, 0.2f, -0.2f, 0.36f, -0.02f, 0.055f);
            return Mathf.Max(palm, Mathf.Max(f, thumb));
        }

        static float Ellipse(float u, float v, float rx, float ry)
        {
            float d = Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry));
            return Mathf.Clamp01((1f - d) * 6f);
        }

        static float Capsule(float u, float v, float ax, float ay, float bx, float by, float r)
        {
            var p = new Vector2(u, v); var a = new Vector2(ax, ay); var b = new Vector2(bx, by);
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, a + ab * t);
            return Mathf.Clamp01((r - d) / r * 3f);
        }

        /// <summary>Dấu tay hiện dần: tâm (u, v) trên tấm kính (0..1), cỡ (1 = tay trẻ con ~13 cm), góc nghiêng.</summary>
        public IEnumerator Print(Vector2 at, float size, float angle, float seconds)
        {
            var stamp = Stamp(at, size, angle);
            for (float t = 0f; t <= seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                foreach (var s in stamp) mist[s.Key] = Mathf.Min(mist[s.Key], Mathf.Lerp(s.Value.y, s.Value.x, k));
                Apply();
                yield return null;
            }
        }

        /// <summary>Hơi nước tan bớt (nhân độ mờ toàn tấm với factor), dấu tay vẫn còn rõ.</summary>
        public IEnumerator Thin(float factor, float seconds)
        {
            var start = (float[])mist.Clone();
            for (float t = 0f; t <= seconds; t += Time.deltaTime)
            {
                float k = Mathf.Lerp(1f, factor, Mathf.SmoothStep(0f, 1f, t / seconds));
                for (int i = 0; i < mist.Length; i++) mist[i] = Mathf.Min(mist[i], start[i] * k);
                Apply();
                yield return null;
            }
        }

        /// <summary>Dấu tay nhỏ nhất vẫy vẫy: in lại nghiêng qua nghiêng lại, để lại vệt quạt trên hơi nước.</summary>
        public IEnumerator Wave(Vector2 at, float size, float angle)
        {
            foreach (var a in new[] { angle + 16f, angle - 14f, angle + 12f, angle })
            {
                yield return Print(at + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad) * 0.01f, 0f), size * 0.98f, a, 0.28f);
            }
        }

        /// <summary>Các điểm ảnh bị dấu tay phủ: chỉ số → (độ mờ đích, độ mờ hiện tại).</summary>
        Dictionary<int, Vector2> Stamp(Vector2 at, float size, float angle)
        {
            var res = new Dictionary<int, Vector2>();
            float handPx = size * 0.13f / 1.5f * W; // chiều dài bàn tay theo điểm ảnh (tấm kính rộng 1,5 m)
            float cs = Mathf.Cos(angle * Mathf.Deg2Rad), sn = Mathf.Sin(angle * Mathf.Deg2Rad);
            int cx = (int)(at.x * W), cy = (int)(at.y * H), rad = (int)(handPx * 0.75f) + 2;
            for (int y = Mathf.Max(0, cy - rad); y < Mathf.Min(H, cy + rad); y++)
                for (int x = Mathf.Max(0, cx - rad); x < Mathf.Min(W, cx + rad); x++)
                {
                    float dx = (x - cx) / handPx, dy = (y - cy) / handPx;
                    float u = dx * cs + dy * sn, v = -dx * sn + dy * cs;
                    float h = Hand(u, v);
                    if (h <= 0f) continue;
                    int i = y * W + x;
                    res[i] = new Vector2(Mathf.Lerp(mist[i], 0.06f, h), mist[i]);
                }
            return res;
        }
    }
}
