using System.Collections.Generic;
using System.Linq;
using Blackwood.Core;
using Blackwood.Cycle;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Dựng phần cố định của chế độ Năm Ngày (kịch bản v10) trong BW_Main: phòng ngủ an toàn ở tầng trên Nhà Hale
    /// (giường thợ cả + chỗ tỉnh dậy + câu khắc), cuốn lịch bút sáp 5 ô, và bộ điều phối FiveDaysDirector.
    /// Ở chiến dịch cũ bộ điều phối tự tắt và giấu cuốn lịch.
    /// </summary>
    public static class BlackwoodCycleBuilder
    {
        const string TexDir = "Assets/BlackwoodManor/Textures/Cycle";
        const string MatDir = "Assets/BlackwoodManor/Materials/Cycle";
        // Góc phòng đông bắc tầng trên Nhà Hale: tường bắc z≈-59.1, tường đông x≈109.5, sàn y 16.5
        static readonly Vector3 BedHead = new Vector3(106.6f, 16.5f, -59.3f);
        static readonly Vector3 WakePos = new Vector3(104.2f, 16.55f, -61.4f);
        static readonly Vector3 CalendarPos = new Vector3(103.0f, 17.95f, -59.12f);

        public static string Build(Transform root)
        {
            var g = new GameObject("BW_FiveDays").transform;
            g.SetParent(root);
            var report = new List<string>();

            // ---- giường gỗ thợ cả
            var bedPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Bed_A.prefab");
            GameObject bed;
            if (bedPf != null)
            {
                bed = (GameObject)PrefabUtility.InstantiatePrefab(bedPf, g);
                bed.name = "BW_HaleBed";
                bed.transform.rotation = Quaternion.identity;
                var b0 = Bounds(bed);
                float k = 2.15f / Mathf.Max(b0.size.x, b0.size.z);
                bed.transform.localScale = Vector3.one * k;
                if (b0.size.x > b0.size.z) bed.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                var b1 = Bounds(bed);
                bed.transform.position += new Vector3(BedHead.x - b1.center.x, BedHead.y - b1.min.y, BedHead.z - b1.max.z);
            }
            else
            {
                bed = GameObject.CreatePrimitive(PrimitiveType.Cube); bed.name = "BW_HaleBed"; bed.transform.SetParent(g);
                bed.transform.localScale = new Vector3(1.2f, 0.5f, 2.1f); bed.transform.position = BedHead + new Vector3(0, 0.25f, -1.05f);
                report.Add("WARN Prop_Bed_A missing");
            }
            foreach (var t in bed.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            var bb = Bounds(bed);
            var trigger = new GameObject("SleepZone"); trigger.transform.SetParent(bed.transform, true);
            trigger.transform.position = bb.center; trigger.transform.rotation = Quaternion.identity;
            var col = trigger.AddComponent<BoxCollider>(); col.size = bb.size + new Vector3(0.1f, 0.1f, 0.1f);
            trigger.AddComponent<SleepBed>();
            trigger.layer = bed.layer;

            // câu khắc trên đầu giường: "Ngủ yên, chúng tôi gác."
            var carve = Label(g, "BedCarving", "cycle.bed_carving", new Vector3(bb.center.x, bb.max.y + 0.12f, BedHead.z + 0.15f), Quaternion.identity, 0.16f, new Color(0.24f, 0.17f, 0.11f), true);

            // ---- chỗ tỉnh dậy
            var wake = new GameObject("BedWakePoint").transform; wake.SetParent(g);
            wake.SetPositionAndRotation(WakePos, Quaternion.Euler(0f, 200f, 0f));

            // ---- cuốn lịch 5 ô
            var cal = BuildCalendar(g, out var crosses, out var bleed);
            var calendar = cal.AddComponent<CycleCalendar>();
            calendar.Configure(crosses, bleed);

            // ---- bộ điều phối
            var dir = g.gameObject.AddComponent<FiveDaysDirector>();
            var so = new SerializedObject(dir);
            so.FindProperty("bedSpawn").objectReferenceValue = wake;
            so.FindProperty("calendar").objectReferenceValue = calendar;
            var moon = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional && l.isActiveAndEnabled).OrderByDescending(l => l.intensity).FirstOrDefault();
            so.FindProperty("sky").objectReferenceValue = moon;
            so.ApplyModifiedPropertiesWithoutUndo();

            report.Add($"bed {bb.center:F1} size {bb.size:F1}, wake {WakePos:F1}, calendar {CalendarPos:F1}, sky {(moon != null ? moon.name : "none")}");
            return "FiveDays: " + string.Join("; ", report);
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        static GameObject Label(Transform parent, string name, string key, Vector3 pos, Quaternion rot, float size, Color c, bool serif)
        {
            var go = new GameObject(name); go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(pos, rot);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(serif ? "Assets/BlackwoodManor/Fonts/NotoSerif-Bold SDF.asset" : "Assets/BlackwoodManor/Fonts/BeVietnamPro-SemiBold SDF.asset");
            tmp.fontSize = size * 10f; tmp.color = c; tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(2.6f, 0.4f);
            tmp.enableWordWrapping = true;
            go.AddComponent<LocalizedLabel>().Configure(key);
            return go;
        }

        // =====================================================================
        // Cuốn lịch: giấy + 5 ô bút sáp (vẽ thủ tục), dấu gạch từng ô, vệt mực đỏ rỉ ở ô cuối, dòng chữ nguệch ngoạc.
        static GameObject BuildCalendar(Transform parent, out GameObject[] crosses, out GameObject bleed)
        {
            BlackwoodDataBuilder.EnsureFolder(TexDir); BlackwoodDataBuilder.EnsureFolder(MatDir);
            var paper = Mat("M_BW_Calendar", Tex("T_BW_Calendar", DrawCalendar(), false), false);
            var xMat = Mat("M_BW_CalendarCross", Tex("T_BW_CalendarCross", DrawCross(), true), true);
            var bleedMat = Mat("M_BW_CalendarBleed", Tex("T_BW_CalendarBleed", DrawBleed(), true), true);

            var root = new GameObject("BW_Calendar"); root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(FindWallSpot(), Quaternion.identity); // mặt Quad/TMP hướng -Z = nhìn vào phòng (phía nam)
            const float W = 1.5f, H = 0.75f;
            Quad(root.transform, "Paper", Vector3.zero, new Vector2(W, H), paper);
            crosses = new GameObject[5];
            for (int i = 0; i < 5; i++)
            {
                float cx = -W / 2f + W * (0.03f + 0.19f * i + 0.095f);
                crosses[i] = Quad(root.transform, "Cross" + (i + 1), new Vector3(cx, H * 0.1f, -0.004f), new Vector2(W * 0.17f, H * 0.56f), xMat);
                crosses[i].SetActive(false);
            }
            float bx = -W / 2f + W * (0.03f + 0.19f * 4 + 0.095f);
            bleed = Quad(root.transform, "Bleed", new Vector3(bx, -H * 0.42f, -0.003f), new Vector2(W * 0.16f, H * 0.5f), bleedMat);
            bleed.SetActive(false);
            var text = Label(root.transform, "Scrawl", "cycle.calendar", Vector3.zero, Quaternion.identity, 0.072f, new Color(0.62f, 0.12f, 0.1f), true);
            text.transform.localPosition = new Vector3(0f, -H * 0.34f, -0.006f);
            text.transform.localRotation = Quaternion.Euler(0f, 0f, -2.5f);
            text.GetComponent<TextMeshPro>().rectTransform.sizeDelta = new Vector2(W * 0.94f, H * 0.26f);
            text.GetComponent<TextMeshPro>().fontStyle = FontStyles.Italic;
            return root;
        }

        /// <summary>
        /// Tìm đoạn tường bắc trơn (không vướng cửa sổ — kính không có va chạm nên tia xuyên qua) rộng ≥ 1,6 m
        /// bên trái đầu giường để treo lịch; không tìm được thì dùng vị trí mặc định.
        /// </summary>
        static Vector3 FindWallSpot()
        {
            Physics.SyncTransforms();
            const float wallZ = -59.12f, need = 1.7f;
            bool Solid(float x) => new[] { 17.35f, 17.95f, 18.5f }.All(y =>
                Physics.Raycast(new Vector3(x, y, -60.6f), Vector3.forward, out var h, 3f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.z - wallZ) < 0.25f);
            float bedLeft = BedHead.x - 0.9f, best = float.NaN, runStart = float.NaN;
            for (float x = bedLeft; x >= 96f; x -= 0.1f)
            {
                if (Solid(x)) { if (float.IsNaN(runStart)) runStart = x; if (runStart - x >= need) { best = (runStart + x) / 2f; break; } }
                else runStart = float.NaN;
            }
            return float.IsNaN(best) ? CalendarPos : new Vector3(best, CalendarPos.y, wallZ + 0.02f);
        }

        static GameObject Quad(Transform parent, string name, Vector3 local, Vector2 size, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = name;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = local; q.transform.localRotation = Quaternion.identity;
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q;
        }

        static Texture2D Tex(string name, Color32[] px, bool alpha, int w = 1024, int h = 512)
        {
            if (px.Length != w * h) { w = h = (int)Mathf.Sqrt(px.Length); }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply();
            string p = TexDir + "/" + name + ".png";
            BlackwoodDataBuilder.WriteBytesIfChanged(p, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(p);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.alphaIsTransparency = alpha; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static Material Mat(string name, Texture2D tex, bool cutout)
        {
            string p = MatDir + "/" + name + ".mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh;
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_AlphaClip", cutout ? 1f : 0f); m.SetFloat("_Cutoff", 0.35f);
            if (cutout) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            BlackwoodMaterialUtil.Validate(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- vẽ bút sáp
        class Canvas2
        {
            public readonly int W, H; public readonly Color32[] Px; readonly System.Random rnd;
            public Canvas2(int w, int h, Color32 bg, int seed) { W = w; H = h; Px = new Color32[w * h]; rnd = new System.Random(seed); for (int i = 0; i < Px.Length; i++) Px[i] = bg; }
            public float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            public void Dot(float x, float y, float r, Color c, float alpha)
            {
                int x0 = Mathf.Max(0, (int)(x - r)), x1 = Mathf.Min(W - 1, (int)(x + r)), y0 = Mathf.Max(0, (int)(y - r)), y1 = Mathf.Min(H - 1, (int)(y + r));
                for (int yy = y0; yy <= y1; yy++)
                    for (int xx = x0; xx <= x1; xx++)
                    {
                        float d = ((xx - x) * (xx - x) + (yy - y) * (yy - y)) / (r * r);
                        if (d > 1f) continue;
                        float a = alpha * (1f - d * d) * (rnd.NextDouble() < 0.18 ? 0.35f : 1f); // vệt sáp lốm đốm
                        int i = yy * W + xx; var o = (Color)Px[i];
                        var n = Color.Lerp(o, c, a); n.a = Mathf.Max(o.a, a * c.a);
                        Px[i] = n;
                    }
            }
            public void Line(Vector2 a, Vector2 b, float r, Color c)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(a, b) / (r * 0.45f)) + 1;
                for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); Dot(p.x + R(-1.2f, 1.2f), p.y + R(-1.2f, 1.2f), r * R(0.85f, 1.1f), c, 0.85f); }
            }
            public void Poly(Color c, float r, params Vector2[] pts) { for (int i = 0; i + 1 < pts.Length; i++) Line(pts[i], pts[i + 1], r, c); }
            public void Circle(Vector2 o, float rad, float r, Color c, float a0 = 0f, float a1 = 360f)
            {
                int n = 28; Vector2 prev = Vector2.zero;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, i / (float)n);
                    var p = o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad * R(0.94f, 1.06f);
                    if (i > 0) Line(prev, p, r, c); prev = p;
                }
            }
        }

        static Color32[] DrawCalendar()
        {
            var cv = new Canvas2(1024, 512, new Color32(214, 202, 176, 255), 1924);
            for (int i = 0; i < cv.Px.Length; i++) { int v = (int)cv.R(-10, 10); var p = cv.Px[i]; cv.Px[i] = new Color32((byte)(p.r + v), (byte)(p.g + v), (byte)(p.b + v), 255); }
            var ink = new Color(0.16f, 0.12f, 0.1f);
            var cols = new[] { new Color(0.15f, 0.35f, 0.75f), new Color(0.2f, 0.5f, 0.2f), new Color(0.9f, 0.42f, 0.1f), new Color(0.45f, 0.28f, 0.14f), new Color(0.12f, 0.1f, 0.1f) };
            for (int k = 0; k < 5; k++)
            {
                float x0 = 1024 * (0.03f + 0.19f * k), x1 = x0 + 1024 * 0.17f, y0 = 512 * 0.3f, y1 = 512 * 0.9f;
                cv.Poly(ink, 3.2f, new Vector2(x0, y0), new Vector2(x1, y0 + cv.R(-4, 4)), new Vector2(x1 + cv.R(-3, 3), y1), new Vector2(x0 + cv.R(-3, 3), y1 + cv.R(-4, 4)), new Vector2(x0, y0));
                var c = cols[k]; float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, w = x1 - x0;
                switch (k)
                {
                    case 0: // Ollie: sóng nước + con thuyền nhỏ
                        for (int r = 0; r < 3; r++) { var pts = new List<Vector2>(); for (int s = 0; s <= 8; s++) pts.Add(new Vector2(x0 + 12 + s * (w - 24) / 8f, y0 + 40 + r * 34 + (s % 2 == 0 ? 10 : -10))); cv.Poly(c, 4f, pts.ToArray()); }
                        cv.Poly(new Color(0.45f, 0.25f, 0.1f), 4f, new Vector2(cx - 45, cy + 40), new Vector2(cx + 45, cy + 40), new Vector2(cx + 30, cy + 15), new Vector2(cx - 30, cy + 15), new Vector2(cx - 45, cy + 40));
                        cv.Poly(ink, 3f, new Vector2(cx, cy + 40), new Vector2(cx, cy + 110)); cv.Poly(Color.white * 0.95f, 4f, new Vector2(cx, cy + 105), new Vector2(cx + 34, cy + 60), new Vector2(cx, cy + 60));
                        break;
                    case 1: // Annie: cây sồi + xích đu
                        cv.Poly(new Color(0.4f, 0.25f, 0.12f), 7f, new Vector2(cx - 20, y0 + 20), new Vector2(cx - 15, cy + 50));
                        cv.Circle(new Vector2(cx - 15, cy + 85), 52, 5f, c); cv.Circle(new Vector2(cx - 15, cy + 85), 30, 5f, c);
                        cv.Poly(ink, 2.5f, new Vector2(cx + 15, cy + 55), new Vector2(cx + 25, y0 + 45)); cv.Poly(ink, 2.5f, new Vector2(cx + 48, cy + 55), new Vector2(cx + 52, y0 + 45));
                        cv.Poly(new Color(0.45f, 0.28f, 0.12f), 5f, new Vector2(cx + 18, y0 + 45), new Vector2(cx + 58, y0 + 45));
                        break;
                    case 2: // Rosie: đèn lồng + ngọn lửa
                        cv.Poly(ink, 4f, new Vector2(cx - 30, y0 + 40), new Vector2(cx + 30, y0 + 40), new Vector2(cx + 30, cy + 50), new Vector2(cx - 30, cy + 50), new Vector2(cx - 30, y0 + 40));
                        cv.Circle(new Vector2(cx, cy + 70), 18, 3f, ink, 0f, 180f);
                        cv.Poly(c, 6f, new Vector2(cx - 12, y0 + 70), new Vector2(cx, cy + 25), new Vector2(cx + 12, y0 + 70), new Vector2(cx, y0 + 60));
                        cv.Poly(new Color(1f, 0.85f, 0.2f), 4f, new Vector2(cx - 5, y0 + 72), new Vector2(cx, cy + 5), new Vector2(cx + 5, y0 + 72));
                        break;
                    case 3: // Toby: ụ đất + cái xẻng + hai que người nắm tay
                        cv.Circle(new Vector2(cx, y0 + 15), 70, 6f, c, 10f, 170f);
                        cv.Poly(ink, 4f, new Vector2(cx + 35, y0 + 60), new Vector2(cx + 62, cy + 60)); cv.Poly(new Color(0.55f, 0.55f, 0.6f), 6f, new Vector2(cx + 30, y0 + 52), new Vector2(cx + 40, y0 + 66));
                        cv.Circle(new Vector2(cx - 30, cy + 40), 12, 3f, ink); cv.Poly(ink, 3f, new Vector2(cx - 30, cy + 28), new Vector2(cx - 30, cy - 10)); cv.Circle(new Vector2(cx, cy + 46), 14, 3f, ink); cv.Poly(ink, 3f, new Vector2(cx, cy + 32), new Vector2(cx, cy - 10)); cv.Poly(ink, 3f, new Vector2(cx - 30, cy + 15), new Vector2(cx, cy + 18));
                        break;
                    case 4: // Henry: người đàn ông có sừng đang há miệng
                        cv.Circle(new Vector2(cx, cy + 45), 38, 5f, c);
                        cv.Poly(c, 5f, new Vector2(cx - 26, cy + 72), new Vector2(cx - 40, cy + 118), new Vector2(cx - 12, cy + 80));
                        cv.Poly(c, 5f, new Vector2(cx + 26, cy + 72), new Vector2(cx + 40, cy + 118), new Vector2(cx + 12, cy + 80));
                        cv.Circle(new Vector2(cx, cy + 32), 16, 4f, new Color(0.75f, 0.08f, 0.06f));
                        cv.Dot(cx - 13, cy + 56, 6, new Color(0.75f, 0.08f, 0.06f), 1f); cv.Dot(cx + 13, cy + 56, 6, new Color(0.75f, 0.08f, 0.06f), 1f);
                        cv.Poly(c, 5f, new Vector2(cx, cy + 7), new Vector2(cx, y0 + 25)); cv.Poly(c, 4f, new Vector2(cx - 40, cy - 15), new Vector2(cx + 40, cy - 15));
                        break;
                }
                cv.Poly(ink, 3f, new Vector2(cx - 8, y1 - 8), new Vector2(cx - 8, y1 - 32)); // số ô (vạch đếm)
                for (int t = 0; t < k; t++) cv.Poly(ink, 3f, new Vector2(cx + 4 + t * 9, y1 - 8), new Vector2(cx + 4 + t * 9, y1 - 32));
            }
            return cv.Px;
        }

        static Color32[] DrawCross()
        {
            var cv = new Canvas2(256, 256, new Color32(0, 0, 0, 0), 7);
            var red = new Color(0.7f, 0.06f, 0.05f, 1f);
            cv.Line(new Vector2(28, 30), new Vector2(228, 226), 11f, red); cv.Line(new Vector2(226, 34), new Vector2(34, 222), 11f, red);
            cv.Line(new Vector2(36, 40), new Vector2(218, 220), 7f, red);
            return cv.Px;
        }

        static Color32[] DrawBleed()
        {
            var cv = new Canvas2(256, 256, new Color32(0, 0, 0, 0), 13);
            var red = new Color(0.45f, 0.02f, 0.02f, 1f);
            for (int d = 0; d < 7; d++)
            {
                float x = 20 + d * 34 + cv.R(-8, 8), len = cv.R(60, 220);
                cv.Line(new Vector2(x, 250), new Vector2(x + cv.R(-4, 4), 250 - len), cv.R(4, 8), red);
                cv.Dot(x, 250 - len, cv.R(7, 11), red, 1f);
            }
            return cv.Px;
        }
    }
}
