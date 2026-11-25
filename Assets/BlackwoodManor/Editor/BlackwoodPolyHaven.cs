using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Nhập model Poly Haven (CC0, tải bằng Tools/PolyHaven/ph_fetch.py) với vật liệu URP Lit đầy đủ:
    ///  • màu (_diff_), normal OpenGL (_nor_gl_, đặt kiểu NormalMap), mask URP sinh từ ARM (R = kim loại ← B, G = AO ← R, A = độ nhẵn ← 1 − G);
    ///  • vật liệu "glass" thành trong suốt bóng, "flame" thành phát sáng cộng;
    ///  • FBX được gán lại vật liệu (AddRemap) — vật liệu và mask nằm trong Assets/BlackwoodManor, không ghi vào thư mục asset gốc.
    /// Chạy lại nhiều lần vẫn ra cùng kết quả. Builder lấy model qua <see cref="Model"/>.
    /// </summary>
    public static class BlackwoodPolyHaven
    {
        // Bản đã giảm lưới (Models/PolyHaven, dùng chung texture của bản gốc) được ưu tiên
        static readonly string[] Roots = { "Assets/BlackwoodManor/Models/PolyHaven", "Assets/ThirdParty/PolyHaven" };
        const string RawRoot = "Assets/ThirdParty/PolyHaven";
        const string MatDir = "Assets/BlackwoodManor/Materials/PolyHaven";
        const string MaskDir = "Assets/BlackwoodManor/Textures/PolyHaven";
        const int MaskMax = 1024;

        /// <summary>Model (FBX) theo id Poly Haven, vd. "vintage_grandfather_clock_01". Null nếu chưa tải.</summary>
        public static GameObject Model(string id)
        {
            foreach (var r in Roots)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{r}/{id}/{id}.fbx");
                if (go != null) return go;
            }
            return null;
        }

        [MenuItem("Blackwood/Build/2c. Import Poly Haven Models")]
        public static void Menu() => Debug.Log(ImportAll());

        public static string ImportAll()
        {
            var sb = new StringBuilder();
            int n = 0;
            AssetDatabase.StartAssetEditing();
            var fbxs = new List<string>();
            try
            {
                foreach (var r in Roots)
                {
                    if (!AssetDatabase.IsValidFolder(r)) continue;
                    foreach (var dir in Directory.GetDirectories(r))
                    {
                        string id = Path.GetFileName(dir);
                        string fbx = $"{r}/{id}/{id}.fbx".Replace('\\', '/');
                        if (!File.Exists(fbx)) continue;
                        fbxs.Add(fbx);
                        if (Directory.Exists(Path.Combine(dir, "textures")))
                        foreach (var t in Directory.GetFiles(Path.Combine(dir, "textures"), "*_nor_gl_*.jpg"))
                            SetNormal(t.Replace('\\', '/'));
                        SetModelSettings(fbx);
                    }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }

            foreach (var fbx in fbxs)
            {
                try { sb.AppendLine(Remap(fbx)); n++; }
                catch (System.Exception e) { sb.AppendLine("LỖI " + fbx + ": " + e.Message); }
            }
            AssetDatabase.SaveAssets();
            return $"Poly Haven: {n} model\n" + sb;
        }

        static void SetNormal(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || ti.textureType == TextureImporterType.NormalMap) return;
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }

        static void SetModelSettings(string fbx)
        {
            var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (mi == null) return;
            bool dirty = false;
            if (mi.animationType != ModelImporterAnimationType.None) { mi.animationType = ModelImporterAnimationType.None; dirty = true; }
            if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
            if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; dirty = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; dirty = true; }
            if (mi.materialLocation != ModelImporterMaterialLocation.InPrefab) { mi.materialLocation = ModelImporterMaterialLocation.InPrefab; dirty = true; }
            if (dirty) mi.SaveAndReimport();
        }

        // ------------------------------------------------------------------ vật liệu
        sealed class TexSet { public string bas, diff, nor, arm; }

        static Dictionary<string, TexSet> Sets(string texDir)
        {
            var d = new Dictionary<string, TexSet>();
            if (!Directory.Exists(texDir)) return d;
            foreach (var f in Directory.GetFiles(texDir, "*.jpg"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                string kind = null; int at = -1;
                foreach (var k in new[] { "_diff_", "_nor_gl_", "_arm_" })
                {
                    int i = name.LastIndexOf(k, System.StringComparison.Ordinal);
                    if (i > 0) { kind = k; at = i; break; }
                }
                if (kind == null) continue;
                string b = name.Substring(0, at);
                if (!d.TryGetValue(b, out var s)) d[b] = s = new TexSet { bas = b };
                string p = f.Replace('\\', '/');
                if (kind == "_diff_") s.diff = p; else if (kind == "_nor_gl_") s.nor = p; else s.arm = p;
            }
            return d;
        }

        static string[] Tok(string s) => s.ToLowerInvariant().Split(new[] { '_', '-', ' ', '.' }, System.StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Chọn bộ texture khớp tên vật liệu nhất: trùng hẳn → chứa đủ các từ của vật liệu, ít từ thừa nhất → bộ duy nhất.</summary>
        static TexSet Match(string mat, Dictionary<string, TexSet> sets)
        {
            string m = mat.ToLowerInvariant();
            var mt = Tok(mat);
            TexSet best = null; int bestScore = int.MinValue;
            foreach (var s in sets.Values)
            {
                if (s.diff == null) continue;
                if (s.bas.ToLowerInvariant() == m) return s;
                var bt = Tok(s.bas);
                int hit = mt.Count(t => bt.Contains(t));
                int extra = bt.Count(t => !mt.Contains(t));
                int miss = mt.Length - hit;
                // Vật liệu kính/lửa chỉ nhận bộ texture riêng của nó
                bool special = mt.Contains("glass") || mt.Contains("flame");
                if (special && miss > 0) continue;
                int score = hit * 10 - extra * 3 - miss * 12;
                if (score > bestScore) { bestScore = score; best = s; }
            }
            if (best != null && bestScore > 0) return best;
            var withDiff = sets.Values.Where(s => s.diff != null).ToList();
            return withDiff.Count == 1 && !(mt.Contains("glass") || mt.Contains("flame")) ? withDiff[0] : null;
        }

        static string Remap(string fbx)
        {
            string id = Path.GetFileNameWithoutExtension(fbx);
            string texDir = Path.Combine(Path.GetDirectoryName(fbx), "textures");
            if (!Directory.Exists(texDir)) texDir = $"{RawRoot}/{id}/textures";
            var sets = Sets(texDir);
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            var srcMats = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().Select(x => x.name).Distinct().ToList();
            // Vật liệu đã remap thì không còn là sub-asset → lấy thêm từ bảng remap cũ
            foreach (var kv in mi.GetExternalObjectMap())
                if (kv.Key.type == typeof(Material) && !srcMats.Contains(kv.Key.name)) srcMats.Add(kv.Key.name);
            Directory.CreateDirectory($"{MatDir}/{id}");
            var info = new StringBuilder($"{id}:");
            bool changed = false;
            foreach (var sm in srcMats)
            {
                var set = Match(sm, sets);
                var mat = BuildMaterial(id, sm, set);
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), sm);
                Object cur;
                mi.GetExternalObjectMap().TryGetValue(key, out cur);
                if (cur != mat) { mi.AddRemap(key, mat); changed = true; }
                info.Append($" [{sm} → {(set != null ? set.bas : "—")}]");
            }
            if (changed) mi.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (go != null)
            {
                var b = Bounds(go);
                int tris = go.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => f.sharedMesh.triangles.Length / 3);
                info.Append($" kích thước {b.size.x:0.00}×{b.size.y:0.00}×{b.size.z:0.00} m, {tris} tam giác");
            }
            return info.ToString();
        }

        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<MeshFilter>(true);
            bool any = false; var b = new Bounds();
            foreach (var f in rs)
            {
                if (f.sharedMesh == null) continue;
                var mb = f.sharedMesh.bounds;
                var m = Matrix4x4.Translate(-go.transform.position) * f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
            }
            return b;
        }

        static Material BuildMaterial(string id, string srcName, TexSet set)
        {
            string safe = string.Concat(srcName.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_'));
            string path = $"{MatDir}/{id}/PH_{safe}.mat";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            string low = srcName.ToLowerInvariant();
            bool glass = low.Contains("glass");
            bool flame = low.Contains("flame");

            var diff = set?.diff != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(set.diff) : null;
            var nor = set?.nor != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(set.nor) : null;
            m.SetTexture("_BaseMap", diff); m.SetTexture("_MainTex", diff);
            m.SetColor("_BaseColor", Color.white); m.SetColor("_Color", Color.white);
            m.SetTextureScale("_BaseMap", Vector2.one);
            if (nor != null) { m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }

            var mask = set?.arm != null ? MakeMask(id, set) : null;
            if (mask != null)
            {
                m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness", 1f); m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
            }
            else
            {
                m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
                m.SetTexture("_OcclusionMap", null); m.DisableKeyword("_OCCLUSIONMAP");
                m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", low.Contains("canvas") ? 0.15f : 0.22f);
            }

            // Mặc định: đục, không phát sáng
            m.SetFloat("_Surface", 0f); m.SetFloat("_Blend", 0f); m.SetFloat("_AlphaClip", 0f); m.SetFloat("_Cull", 2f);
            m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (glass)
            {
                // Kính: trong suốt, bóng, hơi ám màu texture
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetColor("_BaseColor", GlassTint(low));
                m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.94f);
                m.SetFloat("_ZWrite", 0f);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else if (flame)
            {
                // Ngọn lửa: cộng sáng, không đổ bóng
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_Cull", 0f);
                m.SetColor("_BaseColor", new Color(1f, 0.75f, 0.4f, 0.85f));
                BlackwoodMaterialUtil.Emissive(m, new Color(1f, 0.62f, 0.25f) * 2.2f, diff);
                m.SetFloat("_ZWrite", 0f);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else m.renderQueue = -1;
            m.SetShaderPassEnabled("ShadowCaster", !flame && !glass);
            BlackwoodMaterialUtil.Validate(m);
            return m;
        }

        static Color GlassTint(string low)
        {
            if (low.Contains("green")) return new Color(0.16f, 0.32f, 0.12f, 0.62f);
            if (low.Contains("orange")) return new Color(0.45f, 0.2f, 0.06f, 0.6f);
            if (low.Contains("yellow")) return new Color(0.5f, 0.42f, 0.12f, 0.55f);
            return new Color(0.85f, 0.9f, 0.88f, 0.2f);
        }

        /// <summary>ARM (AO, độ nhám, kim loại) → mask URP (R kim loại, G AO, A độ nhẵn), tối đa 1024 px, tuyến tính.</summary>
        static Texture2D MakeMask(string id, TexSet set)
        {
            string path = $"{MaskDir}/{id}/{set.bas}_mask.png";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            src.LoadImage(File.ReadAllBytes(set.arm));
            int w = src.width, h = src.height, step = 1;
            while (w / step > MaskMax) step *= 2;
            int ow = w / step, oh = h / step;
            var px = src.GetPixels32();
            var o = new Color32[ow * oh];
            for (int y = 0; y < oh; y++)
                for (int x = 0; x < ow; x++)
                {
                    var c = px[(y * step) * w + x * step];
                    o[y * ow + x] = new Color32(c.b, c.r, 0, (byte)(255 - c.g));
                }
            Object.DestroyImmediate(src);
            var t = new Texture2D(ow, oh, TextureFormat.RGBA32, false, true);
            t.SetPixels32(o); t.Apply();
            bool wrote = BlackwoodDataBuilder.WriteBytesIfChanged(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            if (wrote || AssetImporter.GetAtPath(path) == null) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.sRGBTexture || ti.alphaSource != TextureImporterAlphaSource.FromInput))
            {
                ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        /// <summary>Ảnh soát nhanh: mỗi model một ô (ánh sáng studio), ghi Temp/Blackwood/ph_sheet.png. Không đụng scene đang mở.</summary>
        [MenuItem("Blackwood/Build/2d. Preview Poly Haven Models")]
        public static void PreviewMenu() => Debug.Log(Preview(null));

        public static string Preview(string[] ids)
        {
            var list = new List<string>();
            if (ids != null && ids.Length > 0) list.AddRange(ids);
            else foreach (var r in Roots) if (AssetDatabase.IsValidFolder(r)) foreach (var d in Directory.GetDirectories(r)) { var id = Path.GetFileName(d); if (!list.Contains(id) && Model(id) != null) list.Add(id); }
            const int T = 320; int cols = Mathf.Min(6, list.Count), rows = (list.Count + cols - 1) / cols;
            var sheet = new Texture2D(cols * T, rows * T, TextureFormat.RGB24, false);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                var camGo = new GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>(); cam.scene = scene; cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.32f, 0.33f, 0.36f); cam.fieldOfView = 30f; cam.nearClipPlane = 0.01f; cam.farClipPlane = 500f;
                var lg = new GameObject("key"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lg, scene);
                var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f; lg.transform.rotation = Quaternion.Euler(40, 130, 0);
                var fg = new GameObject("fill"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fg, scene);
                var f2 = fg.AddComponent<Light>(); f2.type = LightType.Directional; f2.intensity = 0.7f; fg.transform.rotation = Quaternion.Euler(20, -60, 0);
                var rt = new RenderTexture(T, T, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
                cam.targetTexture = rt;
                for (int i = 0; i < list.Count; i++)
                {
                    var src = Model(list[i]);
                    var go = (GameObject)Object.Instantiate(src);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                    var b = Bounds(go);
                    float rad = Mathf.Max(0.05f, b.extents.magnitude);
                    var dir = Quaternion.Euler(18, 35, 0) * Vector3.back;
                    cam.transform.position = b.center + dir * rad / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
                    cam.transform.LookAt(b.center);
                    cam.Render();
                    RenderTexture.active = rt;
                    var tile = new Texture2D(T, T, TextureFormat.RGB24, false);
                    tile.ReadPixels(new Rect(0, 0, T, T), 0, 0); tile.Apply();
                    RenderTexture.active = null;
                    int cx = i % cols, cy = rows - 1 - i / cols;
                    sheet.SetPixels(cx * T, cy * T, T, T, tile.GetPixels());
                    Object.DestroyImmediate(tile); Object.DestroyImmediate(go);
                }
                cam.targetTexture = null; rt.Release();
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
            Directory.CreateDirectory("Temp/Blackwood");
            File.WriteAllBytes("Temp/Blackwood/ph_sheet.png", sheet.EncodeToPNG());
            return "ph_sheet: " + string.Join(", ", list);
        }
    }
}
