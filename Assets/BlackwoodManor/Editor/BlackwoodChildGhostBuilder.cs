using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blackwood.AI;
using Blackwood.Cycle;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using GB = Blackwood.EditorTools.BlackwoodGreyboxBuilder;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Dựng chế độ Năm Ngày (kịch bản v11): năm em là ĐỐM SÁNG hiền (không hình người) cùng toàn bộ đạo cụ, manh mối, vật gọi hồn,
    /// kỷ vật, vật nguyện vọng; hai con quái (Bà Peake trong nhà + dưới đất — dùng lại BW_Housekeeper; con quỷ ngoài trời — DemonAI);
    /// lối tắt của Toby, cửa 5 dấu ấn + xích nắp hầm, Sảnh Tế (đêm cuối), trại Julian ở Nhà Hale, kho dụng cụ, giếng, xích đu, trạm gác,
    /// đèn đường, mưa. Đạo cụ: model Poly Haven (CC0, BlackwoodPolyHaven) khi có, còn lại Tools/Blender/v10_props.py → BW10_*.fbx.
    /// </summary>
    public static class BlackwoodChildGhostBuilder
    {
        const string SrcDir = "../Tools/Blender/out/characters/";
        const string ModelDir = "Assets/BlackwoodManor/Models/Children";
        const string TexDir = "Assets/BlackwoodManor/Textures/Children";
        const string MatDir = "Assets/BlackwoodManor/Materials/Children";
        const string PropsDir = "Assets/BlackwoodManor/Models/Props";
        const float GF = 11f, F2 = 18f, Ground = 10f;
        static readonly Vector3 CellarOrigin = new Vector3(65.2f, GF, 20.3f);
        static readonly Bounds Mansion = new Bounds(new Vector3(88.7f, 16f, 17.5f), new Vector3(45f, 14f, 21f));

        static List<string> rep;
        static Transform props;
        static Bounds hale, under;
        static Vector3 gate, porch, haleCamp;
        static float porchYaw;

        public static string Build(Transform root)
        {
            rep = new List<string>();
            peakeGF.Clear(); peakeF2.Clear(); peakeUnder.Clear(); demonRoute.Clear(); kidsRoom = null; pathLamps = null;
            var g = new GameObject("BW_Children").transform;
            g.SetParent(root);
            props = new GameObject("BW_FiveDaysWorld").transform;
            props.SetParent(root);
            rep.Add(BlackwoodPolyHaven.ImportAll().Split((char)10)[0]); // model Poly Haven mới tải về cần vật liệu trước khi đặt
            Physics.SyncTransforms();
            Survey();

            var porchPts = new Transform[5];
            for (int i = 0; i < 5; i++)
            {
                var pt = new GameObject("Porch_" + i).transform; pt.SetParent(props);
                var right = Quaternion.Euler(0, porchYaw, 0) * Vector3.right;
                pt.SetPositionAndRotation(Snap(porch + right * (i - 2) * 1.1f, 1.5f), Quaternion.Euler(0, porchYaw, 0));
                porchPts[i] = pt;
            }

            BuildOllie(g, porchPts[0]);
            BuildAnnie(g, porchPts[1]);
            BuildRosie(g, porchPts[2]);
            BuildToby(g, porchPts[3]);
            BuildHenry(g, porchPts[4]);
            BuildHale();
            BuildFinalNight();
            BuildTapes();
            BuildWorldFX();
            BuildDemon(g);
            var dir = Object.FindFirstObjectByType<FiveDaysDirector>(FindObjectsInactive.Include);
            if (dir != null)
            {
                var classic = ClassicOnly();
                FiveDaysDirector.SetClassicOnly(dir, classic, new[] { props.gameObject });
                BuildPeake(g, dir);
                EditorUtility.SetDirty(dir);
                rep.Add($"classicOnly {classic.Length}");
            }
            else rep.Add("WARN không thấy FiveDaysDirector");
            return "Children: " + string.Join("; ", rep);
        }

        // =====================================================================
        // Khảo sát scene: Nhà Hale, tầng hầm, cổng, bậc thềm
        static void Survey()
        {
            var map = GameObject.Find("Map");
            hale = new Bounds(new Vector3(88f, 14f, -72f), new Vector3(50f, 10f, 50f)); bool hk = false;
            under = new Bounds(new Vector3(80f, 2f, -75f), new Vector3(40f, 8f, 40f)); bool uk = false;
            if (map != null)
            {
                foreach (Transform t in map.transform)
                {
                    var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                    string n = src != null ? src.name : t.name;
                    if ((n.StartsWith("Villa1_") || n.StartsWith("Villa2_")) && InHale(t.position))
                        foreach (var r in t.GetComponentsInChildren<Renderer>())
                        { if (r.bounds.size.magnitude > 40f) continue; if (!hk) { hale = r.bounds; hk = true; } else hale.Encapsulate(r.bounds); }
                }
                var ug = map.transform.Find("MapDuoiLongDat");
                if (ug != null)
                    foreach (var r in ug.GetComponentsInChildren<Renderer>(true))
                    { if (!uk) { under = r.bounds; uk = true; } else under.Encapsulate(r.bounds); }
            }
            // Khung Nhà Hale đo trên ảnh chụp từ trên cao (renderer gom theo tên lẫn cả hàng rào/đồ ngoài sân)
            hale = new Bounds(new Vector3(88f, 14f, -71f), new Vector3(47f, 10f, 43f));
            rep.Add($"hale {hale.min:F0}..{hale.max:F0}, under {(uk ? "" : "(fallback) ")}{under.min:F0}..{under.max:F0}");

            // Cổng = cổng hàng rào trước dinh thự (hai cánh Struct_Fence1_Gate_A_Door_DM ở z ≈ −9,4); ngoài cổng là đường (−z)
            var leaves = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Struct_Fence1_Gate_A_Door") && Mathf.Abs(t.position.z + 9.4f) < 1.5f && t.position.x > 65f && t.position.x < 100f).ToList();
            gate = leaves.Count > 0 ? new Vector3(leaves.Average(t => t.position.x), Ground, leaves.Average(t => t.position.z)) : new Vector3(82.2f, Ground, -9.4f);
            // Bậc thềm Nhà Hale: trước tiền sảnh nhô ra ở mặt bắc (x ≈ 89, z ≈ −50), các em quay mặt về phía dinh thự
            porch = new Vector3(89.4f, Ground, hale.max.z + 2.2f);
            porchYaw = 0f;
            rep.Add($"gate {gate:F1} ({leaves.Count} cánh), porch {porch:F1}");
        }

        static bool InHale(Vector3 p) => p.x > 58f && p.x < 118f && p.z > -105f && p.z < -40f && p.y > 8f;
        static bool InUnder(Vector3 p) => under.Contains(p) && p.y < 9f;

        // =====================================================================
        // Thân các em
        static string Copy(string name, string dstDir)
        {
            string src = Path.GetFullPath(Path.Combine(Application.dataPath, SrcDir + name));
            if (!File.Exists(src)) return null;
            BlackwoodDataBuilder.EnsureFolder(dstDir);
            string dst = dstDir + "/" + name;
            BlackwoodDataBuilder.WriteBytesIfChanged(dst, File.ReadAllBytes(src));
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
            return dst;
        }

        struct Wisp { public GameObject root; public Transform visual; public Light light; public ParticleSystem motes; public Renderer core; }

        /// <summary>Đốm sáng của một em (v11): lõi phát sáng nhỏ + quầng sáng mềm + hạt bụi sáng + đèn điểm màu theo hành.</summary>
        static Wisp MakeWisp(Transform parent, string name, Color c, bool embers = false, float size = 1f)
        {
            BlackwoodDataBuilder.EnsureFolder(MatDir);
            var w = new Wisp { root = new GameObject("BW_Wisp_" + name) };
            w.root.transform.SetParent(parent);
            w.visual = new GameObject("VisualRoot").transform; w.visual.SetParent(w.root.transform, false);
            // lõi
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere); core.name = "Core";
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.transform.SetParent(w.visual, false); core.transform.localScale = Vector3.one * 0.11f * size;
            var cm = WispCoreMat(name, c);
            var cr = core.GetComponent<MeshRenderer>(); cr.sharedMaterial = cm; cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cr.receiveShadows = false;
            w.core = cr;
            // quầng sáng + hạt
            var glowMat = WispGlowMat();
            w.motes = Motes(w.visual, "Motes", c, glowMat, embers, size);
            Halo(w.visual, "Halo", c, glowMat, size);
            // đèn
            var lg = new GameObject("WispLight"); lg.transform.SetParent(w.visual, false);
            var L = lg.AddComponent<Light>(); L.type = LightType.Point; L.color = Color.Lerp(c, Color.white, 0.15f); L.range = 4.2f * size; L.intensity = 1.4f; L.shadows = LightShadows.None;
            w.light = L;
            return w;
        }

        static Material WispCoreMat(string name, Color c)
        {
            string path = MatDir + "/M_Wisp_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.SetColor("_BaseColor", Color.Lerp(c, Color.white, 0.2f)); m.SetFloat("_Smoothness", 0.2f); m.SetFloat("_Metallic", 0f);
            BlackwoodMaterialUtil.Emissive(m, Color.Lerp(c, Color.white, 0.12f) * 3.2f); // đậm màu hành, không cháy trắng
            BlackwoodMaterialUtil.Validate(m); EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Vật liệu hạt cộng sáng với chấm tròn mềm (texture sinh một lần).</summary>
        static Material WispGlowMat()
        {
            string tp = TexDir + "/T_WispDot.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(tp) == null)
            {
                BlackwoodDataBuilder.EnsureFolder(TexDir);
                const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f);
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a); a *= a;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                t.Apply();
                BlackwoodDataBuilder.WriteBytesIfChanged(tp, t.EncodeToPNG()); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate);
                var ti = (TextureImporter)AssetImporter.GetAtPath(tp); ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            }
            string path = MatDir + "/M_WispGlow.mat";
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); // trong suốt, cộng sáng
            m.SetFloat("_ZWrite", 0f); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            BlackwoodMaterialUtil.Validate(m); EditorUtility.SetDirty(m);
            return m;
        }

        static ParticleSystem Motes(Transform parent, string n, Color c, Material mat, bool embers, float size)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.startLifetime = new ParticleSystem.MinMaxCurve(embers ? 1.0f : 1.4f, embers ? 1.8f : 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, embers ? 0.25f : 0.08f); main.startSize = new ParticleSystem.MinMaxCurve(0.025f * size, 0.07f * size);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(c, Color.white, 0.4f), c); main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = embers ? -0.08f : -0.01f;
            var em = ps.emission; em.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.07f * size;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                                 new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
            var noise = ps.noise; noise.enabled = true; noise.strength = embers ? 0.35f : 0.18f; noise.frequency = 0.8f; noise.scrollSpeed = 0.3f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        static void Halo(Transform parent, string n, Color c, Material mat, float size)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.startLifetime = 1.6f; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.42f * size, 0.6f * size); main.maxParticles = 6;
            var hc = c; hc.a = 0.42f; main.startColor = hc; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission; em.rateOverTime = 3f;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                                 new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        // =====================================================================
        // Model Poly Haven (CC0): đặt đáy vật vào điểm cho trước, giữ nguyên xoay/tỉ lệ gốc của FBX (gốc thường có scale 100 / xoay −90°).
        static GameObject PH(string id, Transform parent, Vector3 pos, float yaw, float scale = 1f, int collider = 0, string rename = null, string keepChild = null, bool centerXZ = true)
        {
            var src = BlackwoodPolyHaven.Model(id);
            if (src == null) { rep.Add("WARN thiếu Poly Haven " + id); return null; }
            var wrap = new GameObject(rename ?? "PH_" + id);
            wrap.transform.SetParent(parent, true);
            wrap.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            wrap.transform.localScale = Vector3.one * scale;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src, wrap.transform);
            inst.transform.localPosition = Vector3.zero;
            if (!string.IsNullOrEmpty(keepChild))
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) if (!r.name.Contains(keepChild)) r.enabled = false;
            foreach (var t in wrap.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var rs = inst.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                inst.transform.position += new Vector3(centerXZ ? pos.x - b.center.x : 0f, pos.y - b.min.y, centerXZ ? pos.z - b.center.z : 0f);
                if (collider > 0)
                {
                    b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var bc = wrap.AddComponent<BoxCollider>();
                    bc.center = wrap.transform.InverseTransformPoint(b.center);
                    var sz = Quaternion.Inverse(wrap.transform.rotation) * b.size;
                    bc.size = new Vector3(Mathf.Abs(sz.x), Mathf.Abs(sz.y), Mathf.Abs(sz.z)) / Mathf.Max(0.0001f, scale);
                    bc.isTrigger = collider == 2;
                }
            }
            return wrap;
        }

        /// <summary>Model Poly Haven nếu có, không thì model Blender BW10_*.</summary>
        static GameObject PHOr(string id, string fallback, Transform parent, Vector3 pos, float yaw, float scale, float fallbackScale = 1f, int collider = 0, string rename = null, string keepChild = null)
            => BlackwoodPolyHaven.Model(id) != null ? PH(id, parent, pos, yaw, scale, collider, rename, keepChild) : Prop(fallback, parent, pos, yaw, fallbackScale, collider, rename);

        static AudioSource Src(Transform parent, string n, bool loop, AudioClip clip = null, float maxDist = 18f)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(0, 1f, 0);
            var s = go.AddComponent<AudioSource>(); s.spatialBlend = 1f; s.loop = loop; s.playOnAwake = false; s.minDistance = 1.5f; s.maxDistance = maxDist;
            s.rolloffMode = AudioRolloffMode.Linear; s.volume = loop ? 0f : 1f; s.clip = clip;
            return s;
        }

        static ChildGhostConfig Config(string name, System.Action<ChildGhostConfig> firstTime, System.Action<ChildGhostConfig> always)
        {
            string path = "Assets/BlackwoodManor/Data/Configs/BW_ChildGhost_" + name + ".asset";
            bool isNew = AssetDatabase.LoadAssetAtPath<ChildGhostConfig>(path) == null;
            var cfg = BlackwoodDataBuilder.LoadOrCreate<ChildGhostConfig>(path);
            if (isNew) firstTime?.Invoke(cfg);
            always?.Invoke(cfg); // luật chơi theo kịch bản (không phải số cân chỉnh) — ép lại mỗi lần dựng
            var hk = AssetDatabase.LoadAssetAtPath<HousekeeperConfig>("Assets/BlackwoodManor/Data/Configs/BW_HousekeeperConfig.asset");
            if (hk != null) { cfg.walkClipSpeed = hk.walkClipSpeed; cfg.runClipSpeed = hk.runClipSpeed; }
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        /// <summary>Đốm sáng của một em (Ollie, Rosie, Toby, Henry): lượn quanh chỗ em ở, báo khi quái tới, hiện rõ khi dùng vật gọi hồn.</summary>
        static ChildGhostAI SpawnWisp(Transform parent, string key, string name, Color c, ChildGhostConfig cfg, ChildZone zone, Vector3[] homePts, Transform porchPt,
                                      ChildGhostAI.Hunter hunter, float hover, AudioClip loop, AudioClip sob, bool embers = false, float size = 1f)
        {
            var w = MakeWisp(parent, name, c, embers, size);
            var col = w.root.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 0.5f;
            var loopSrc = Src(w.root.transform, "Loop", true, loop ?? BlackwoodAudioSynth.Load("sfx_scare_whispers"), 12f); loopSrc.transform.localPosition = Vector3.zero;
            var voiceSrc = Src(w.root.transform, "Voice", false, null, 22f); voiceSrc.transform.localPosition = Vector3.zero;
            var wpRoot = new GameObject("Home_" + name).transform; wpRoot.SetParent(parent);
            var wps = new List<Transform>();
            foreach (var p in homePts) { var t = new GameObject("H_" + wps.Count.ToString("00")).transform; t.SetParent(wpRoot); t.position = p; wps.Add(t); }
            w.root.transform.position = homePts[0] + Vector3.up * hover;
            var ai = w.root.AddComponent<ChildGhostAI>();
            ai.Configure(key, cfg, wps.ToArray(), w.visual, w.light, w.motes, w.core, zone, porchPt, hunter, hover, c, loopSrc, voiceSrc,
                         BlackwoodAudioSynth.Load("sfx_wisp_warn") ?? BlackwoodAudioSynth.Load("sfx_scare_knock"), sob ?? BlackwoodAudioSynth.Load("sfx_radio_cry_loop"));
            EditorUtility.SetDirty(ai);
            rep.Add($"{name}: đốm sáng, {wps.Count} điểm quanh nhà");
            return ai;
        }

        /// <summary>Luật v11 chung cho mọi em: vật gọi hồn làm hiện rõ 30 giây (Toby 40), không săn.</summary>
        static void WispRules(ChildGhostConfig c, float reveal, float resolveDelay)
        {
            c.counterEffect = ChildGhostConfig.CounterEffect.Stun; c.counterStun = reveal; c.resolveDelay = resolveDelay; c.rushOnChime = false;
        }

        static readonly Color OllieC = new Color(0.25f, 0.55f, 1f), AnnieC = new Color(0.45f, 1f, 0.4f), RosieC = new Color(1f, 0.5f, 0.12f),
                              TobyC = new Color(0.85f, 0.65f, 0.3f), HenryC = new Color(0.86f, 0.9f, 1f);

        static Transform[] Waypoints(Transform parent, string name, Vector3[] raw, int areaMask)
        {
            var wpRoot = new GameObject("Waypoints_" + name).transform; wpRoot.SetParent(parent);
            var list = new List<Transform>();
            foreach (var p in raw)
            {
                if (!NavMesh.SamplePosition(p, out var hit, 2.5f, areaMask)) continue;
                var w = new GameObject("WP_" + list.Count.ToString("00")).transform; w.SetParent(wpRoot); w.position = hit.position; list.Add(w);
            }
            return list.ToArray();
        }

        static Material Mat(string path, Texture2D tex, Color tint, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            BlackwoodMaterialUtil.Validate(m); EditorUtility.SetDirty(m);
            return m;
        }

        static Material Flat(string name, Color c, float smooth)
        {
            BlackwoodDataBuilder.EnsureFolder(MatDir);
            return Mat(MatDir + "/" + name + ".mat", null, c, smooth);
        }

        static Material PropMat(string name) => AssetDatabase.LoadAssetAtPath<Material>(PropsDir + "/Materials/" + name + ".mat");

        // =====================================================================
        // Đạo cụ
        static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PropsDir + "/" + name + ".fbx");

        /// <summary>Đặt model Blender (gốc ở giữa đáy). collider: 0 = không, 1 = hộp bao, 2 = hộp bao trigger.</summary>
        static GameObject Prop(string model, Transform parent, Vector3 pos, float yaw, float scale = 1f, int collider = 0, string rename = null)
        {
            var src = Model(model);
            GameObject go;
            if (src != null) go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            else { go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.transform.SetParent(parent); go.transform.localScale = Vector3.one * 0.3f; rep.Add("WARN thiếu model " + model); }
            go.name = rename ?? model;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale *= scale;
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            if (collider > 0)
            {
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0)
                {
                    var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = go.transform.InverseTransformPoint(bb.center);
                    var ls = go.transform.lossyScale;
                    var sz = Quaternion.Inverse(go.transform.rotation) * bb.size;
                    bc.size = new Vector3(Mathf.Abs(sz.x) / ls.x, Mathf.Abs(sz.y) / ls.y, Mathf.Abs(sz.z) / ls.z);
                    bc.isTrigger = collider == 2;
                }
            }
            return go;
        }

        static StoryClueSpot Spot(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name); go.transform.SetParent(parent); go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            return go.AddComponent<StoryClueSpot>();
        }

        static Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(props); return t; }

        static void Blocker(Transform parent, string name, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var go = new GameObject(name); go.transform.SetParent(parent); go.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Hộp đặt theo tọa độ thế giới (GB.Box đặt theo hệ của cha).</summary>
        static Transform BoxW(Transform p, string n, Vector3 w, Vector3 sz, Material m, bool col)
        {
            var t = GB.Box(props, n, w, sz, m, col, true); t.SetParent(p, true); return t;
        }

        /// <summary>Điểm sàn trống gần <paramref name="probe"/>: dò quanh theo vòng, sàn cao xấp xỉ <paramref name="floorY"/>, không chạm vật khác.</summary>
        static Vector3 FloorSpot(Vector3 probe, Vector3 size, float floorY, bool allowUnder = false, float maxR = 2.4f)
        {
            for (float r = 0f; r <= maxR; r += 0.3f)
                for (int a = 0; a < (r == 0 ? 1 : 12); a++)
                {
                    var o = probe + new Vector3(Mathf.Cos(a * 30f * Mathf.Deg2Rad), 0, Mathf.Sin(a * 30f * Mathf.Deg2Rad)) * r;
                    o.y = floorY + 2.2f;
                    if (!Physics.Raycast(o, Vector3.down, out var h, 4.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (allowUnder) return h.point;
                    if (Mathf.Abs(h.point.y - floorY) > 0.45f) continue; // trúng mặt bàn/đồ đạc
                    var c = h.point + Vector3.up * (size.y * 0.5f + 0.03f);
                    if (!Physics.CheckBox(c, size * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return h.point;
                }
            return new Vector3(probe.x, floorY, probe.z);
        }

        static Vector3 TopOf(Vector3 probe, float fallbackY) =>
            Physics.Raycast(probe, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) ? h.point : new Vector3(probe.x, fallbackY, probe.z);

        static Vector3 Snap(Vector3 p, float up) =>
            Physics.Raycast(p + Vector3.up * up, Vector3.down, out var h, up + 3f, ~0, QueryTriggerInteraction.Ignore) ? h.point : p;

        static int NoFloor2 { get { int f = NavMesh.GetAreaFromName("Floor2"); return f >= 0 ? NavMesh.AllAreas & ~(1 << f) : NavMesh.AllAreas; } }
        static int OnlyFloor2 { get { int f = NavMesh.GetAreaFromName("Floor2"); return f >= 0 ? 1 << f : NavMesh.AllAreas; } }

        // =====================================================================
        // Ollie (Thủy) — tầng trệt dinh thự
        static void BuildOllie(Transform g, Transform porchPt)
        {
            var cfg = Config("Ollie", null, c => { c.navRule = ChildGhostConfig.NavRule.GroundFloorOnly; WispRules(c, 30f, 0f); c.resolveWhere = ChildGhostConfig.ResolveWhere.AtGhost; c.counterConsumes = ""; c.resolveNeedsRain = false; c.wishGivenOnResolve = false; });
            var zone = new ChildZone { include = new[] { new Bounds(new Vector3(87f, 12f, 17.6f), new Vector3(50f, 5f, 26.8f)) } };

            var p = Group("Props_Ollie");
            var paper = PropMat("M_PaperOld") ?? Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f);
            // ---- bể nước có nắp (Nhà Bếp): thành bể có va chạm riêng từng mặt để với được xuống lòng bể
            var tankPos = FloorSpot(new Vector3(68.6f, GF, 18.6f), new Vector3(1.8f, 1.1f, 1.2f), GF);
            var tank = Prop("BW10_WaterTank", p, tankPos, 0f, 1f, 0, "Ollie_Tank");
            Blocker(tank.transform, "Col_N", tankPos + new Vector3(0, 0.45f, 0.44f), new Vector3(1.72f, 0.92f, 0.12f));
            Blocker(tank.transform, "Col_S", tankPos + new Vector3(0, 0.45f, -0.44f), new Vector3(1.72f, 0.92f, 0.12f));
            Blocker(tank.transform, "Col_W", tankPos + new Vector3(-0.74f, 0.45f, 0), new Vector3(0.12f, 0.92f, 0.8f));
            Blocker(tank.transform, "Col_E", tankPos + new Vector3(0.74f, 0.45f, 0), new Vector3(0.12f, 0.92f, 0.8f));
            var lid = Prop("BW10_TankLid", tank.transform, tankPos + new Vector3(0.28f, 0.93f, 0.02f), 9f, 1f, 0, "Lid");
            var boat = PHOr("ship_pinnace", "BW10_ToyBoat", tank.transform, tankPos + new Vector3(-0.42f, 0.625f, -0.08f), 25f, 0.0085f, 1f, 0, "Ollie_Boat");
            Spot(tank.transform, "Relic_Boat", boat.transform.position + Vector3.up * 0.1f, new Vector3(0.5f, 0.35f, 0.42f)).Add("ollie", StoryClueSpot.Kind.Relic, 0, boat);
            var shellOnRim = PHOr("lambis_shell", "BW10_SeaShell", tank.transform, tankPos + new Vector3(0.62f, 0.93f, -0.4f), 40f, 1.1f, 1f, 0, "Delivered_Shell");
            Spot(tank.transform, "Clue_Scratches", lid.transform.position + Vector3.up * 0.08f, new Vector3(0.95f, 0.3f, 0.95f))
                .Add("henry", StoryClueSpot.Kind.WishDeliver, 0, shellOnRim)   // vỏ ốc của Henry cho Ollie
                .Add("ollie", StoryClueSpot.Kind.Clue, 1, null);
            // ---- nhật ký trang 18/12 (Nhà Bếp, trên bàn)
            var diaryPos = TopOf(new Vector3(70.2f, GF + 3f, 22.3f), GF + 0.8f);
            Prop("BW_Vademecum", p, diaryPos, 17f, 1f, 0, "Ollie_Diary");
            Spot(p, "Clue_Diary_1812", diaryPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f)).Add("ollie", StoryClueSpot.Kind.Clue, 0, null);
            // ---- va li + túi đất mộ mẹ (Tiền Sảnh, cạnh tủ áo khoác)
            var casePos = FloorSpot(new Vector3(91.5f, GF, 7.9f), new Vector3(0.7f, 0.5f, 0.3f), GF);
            PHOr("vintage_suitcase", "BW10_Suitcase", p, casePos, 90f, 0.85f, 1f, 1, "Ollie_Suitcase", "vintage_suitcase_02");
            Spot(p, "Clue_Suitcase", casePos + new Vector3(0, 0.5f, 0), new Vector3(0.75f, 0.45f, 0.5f)).Add("ollie", StoryClueSpot.Kind.Clue, 2, null);
            var sack = Prop("BW10_SoilSack", p, casePos + new Vector3(0.1f, 0f, 0.42f), 0f, 1f, 0, "Ollie_SoilSack");
            Spot(p, "Counter_Soil", sack.transform.position + Vector3.up * 0.1f, new Vector3(0.35f, 0.3f, 0.35f)).Add("ollie", StoryClueSpot.Kind.Counter, 0, sack);
            // ---- sổ nhận nuôi trong két sắt Phòng Làm Việc (mã 1924 ở chế độ Năm Ngày)
            var inside = GameObject.Find("SafeContents");
            var safe = Object.FindFirstObjectByType<Blackwood.Puzzles.SafeKeypad>();
            Vector3 ledgerPos = inside != null ? inside.transform.position : safe != null ? safe.transform.position + safe.transform.forward * 0.7f : new Vector3(102.7f, GF, 13.5f);
            if (inside == null) ledgerPos = FloorSpot(ledgerPos, new Vector3(0.5f, 0.3f, 0.5f), GF);
            var ledger = BoxW(p, "Ollie_Ledger", ledgerPos + new Vector3(0, 0.04f, 0), new Vector3(0.24f, 0.05f, 0.32f), PropMat("M_BW_Leather") ?? Flat("M_CH_LedgerCloth", new Color(0.16f, 0.2f, 0.3f), 0.2f), false);
            Spot(p, "Clue_Ledger", ledgerPos + Vector3.up * 0.12f, new Vector3(0.4f, 0.25f, 0.4f)).Add("ollie", StoryClueSpot.Kind.Clue, 3, null);
            // ---- bức vẽ của Ollie (gầm bàn) — chỉ hiện khi em đã ở giai đoạn 3
            var drawPos = FloorSpot(new Vector3(70.2f, GF, 22.0f), new Vector3(0.4f, 0.1f, 0.4f), GF, allowUnder: true);
            var drawing = BoxW(p, "Ollie_Drawing", drawPos + new Vector3(0, 0.004f, 0), new Vector3(0.3f, 0.004f, 0.22f), paper, false);
            Spot(p, "Wish_Drawing", drawPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f)).Add("ollie", StoryClueSpot.Kind.WishItem, 0, drawing.gameObject);
            // ---- đốm sáng xanh lam: hay đậu bên mép bể nước, lượn giữa Nhà Bếp và Phòng Ăn
            var home = new[] { tankPos + new Vector3(0.2f, 0.95f, 0f), new Vector3(70.2f, GF, 21.0f), new Vector3(72.7f, GF, 18.5f), new Vector3(76.5f, GF, 24f), new Vector3(72.7f, GF, 13.5f) };
            for (int i = 1; i < home.Length; i++) home[i] = Snap(home[i], 1f);
            SpawnWisp(g, "ollie", "Ollie", OllieC, cfg, zone, home, porchPt, ChildGhostAI.Hunter.Peake, 0.9f, BlackwoodAudioSynth.Load("sfx_wisp_water_loop"), null);
            peakeGF.AddRange(new[] { new Vector3(72.7f, GF, 21.5f), new Vector3(76.5f, GF, 25f), new Vector3(72.7f, GF, 15.5f), new Vector3(72.7f, GF, 10.5f),
                                     new Vector3(80f, GF, 12f), new Vector3(86.7f, GF, 17.5f), new Vector3(86.7f, GF, 11f), new Vector3(96f, GF, 12f), new Vector3(102.7f, GF, 13.5f) });
            rep.Add($"Ollie: tank {tankPos:F1}, diary {diaryPos:F1}, suitcase {casePos:F1}, ledger {ledgerPos:F1} ({(inside != null ? "trong két" : "cạnh két")}), drawing {drawPos:F1}");
        }

        // =====================================================================
        // Annie (Mộc) — mép sương và màn sương
        static void BuildAnnie(Transform g, Transform porchPt)
        {
            var b = MakeWisp(g, "Annie", AnnieC, false, 0.8f);
            var col = b.root.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 4f;
            var voice = Src(b.root.transform, "Voice", false, null, 30f); voice.transform.localPosition = Vector3.zero;

            var p = Group("Props_Annie");
            // ---- cây sồi già ở mép sương phía tây, ngoài nhà kính (cây cổ thụ khô của Flooded Grounds)
            var trunk = Snap(new Vector3(3.5f, Ground, -44f), 3f);
            var oakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Flooded_Grounds/Prefabs/Nature/Trees/TreeCreator_Tall_C_Dead.prefab");
            GameObject tree = null;
            if (oakPrefab != null)
            {
                tree = (GameObject)PrefabUtility.InstantiatePrefab(oakPrefab, p); tree.name = "Annie_OldOak";
                tree.transform.SetPositionAndRotation(trunk, Quaternion.Euler(0, 35f, 0)); tree.transform.localScale = Vector3.one * 1.25f;
                var tc = tree.AddComponent<CapsuleCollider>(); tc.radius = 0.45f; tc.height = 6f; tc.center = new Vector3(0, 3f, 0);
            }
            var toYard = (new Vector3(75f, trunk.y, -27f) - trunk).normalized;
            var hollowPos = trunk + Vector3.up * 0.9f + toYard * 0.62f;
            var oak = new GameObject("Oak_Hollow").transform; oak.SetParent(p); oak.position = hollowPos;
            var doll = Prop("BW_BupBe", oak, hollowPos + Vector3.down * 0.12f, 0f, 1f, 0, "Annie_Doll");
            var dollBack = Prop("BW_BupBe", oak, hollowPos + Vector3.down * 0.12f + toYard * 0.05f, 180f, 1f, 0, "Annie_Doll_Returned");
            var drawingIn = BoxW(oak, "Delivered_Drawing", hollowPos + Vector3.down * 0.16f + toYard * 0.1f, new Vector3(0.22f, 0.004f, 0.16f), PropMat("M_PaperOld") ?? Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f), false);
            Spot(oak, "Spot_Hollow", hollowPos, new Vector3(0.8f, 0.7f, 0.8f))
                .Add("annie", StoryClueSpot.Kind.ResolveAt, 0, dollBack)          // đặt búp bê lại → Annie giai đoạn 3
                .Add("ollie", StoryClueSpot.Kind.WishDeliver, 0, drawingIn.gameObject) // bức vẽ của Ollie cho Annie
                .Add("annie", StoryClueSpot.Kind.Relic, 0, doll);                  // ban ngày lấy búp bê
            var mailPos = trunk + Vector3.up * 1.45f + Quaternion.Euler(0, 70f, 0) * toYard * 0.62f;
            BoxW(oak, "Mailbox", mailPos, new Vector3(0.22f, 0.16f, 0.3f), PropMat("M_Rust") ?? Flat("M_CH_RustyTin", new Color(0.32f, 0.2f, 0.12f), 0.3f), false);
            Spot(oak, "Clue_Mailbox", mailPos, new Vector3(0.5f, 0.45f, 0.5f)).Add("annie", StoryClueSpot.Kind.Clue, 0, null);
            Prop("BW10_RopeCoil", oak, new Vector3(trunk.x, trunk.y, trunk.z), 0f, 1.6f, 0, "Annie_Rope");
            Spot(oak, "Clue_Rope", trunk + Vector3.up * 0.4f + toYard * 0.7f, new Vector3(0.9f, 0.6f, 0.9f)).Add("annie", StoryClueSpot.Kind.Clue, 1, null);
            // ---- xích đu cạnh cây sồi (thư sơ Agnes + vòng hoa dại)
            var swingPos = FloorSpot(trunk + toYard * 4.5f + Quaternion.Euler(0, 90, 0) * toYard * 2f, new Vector3(2.4f, 2.3f, 1.2f), Snap(trunk, 2f).y, false, 4f);
            float swingYaw = Quaternion.LookRotation(toYard).eulerAngles.y;
            swingSpot = swingPos; swingRight = Quaternion.Euler(0, swingYaw, 0) * Vector3.right;
            Prop("BW10_Swing", p, swingPos, swingYaw, 1f, 0, "Annie_Swing");
            var seat = swingPos + Vector3.up * 0.62f;
            var wreath = Prop("BW10_Wreath", p, seat, 0f, 1f, 0, "Annie_Wreath");
            Spot(p, "Clue_Swing", seat + Vector3.up * 0.1f, new Vector3(0.9f, 0.45f, 0.5f))
                .Add("annie", StoryClueSpot.Kind.WishItem, 0, wreath)
                .Add("annie", StoryClueSpot.Kind.Clue, 2, null);
            // ---- dấu chân trẻ con hướng vào rừng (mép sương phía nam, chỉ thấy ban đêm)
            var fp = Group("Annie_Footprints");
            var mud = Flat("M_CH_MudPrint", new Color(0.06f, 0.05f, 0.04f), 0.4f);
            var fStart = Snap(new Vector3(45f, Ground, -104f), 2f);
            for (int i = 0; i < 9; i++)
            {
                var q = Snap(fStart + new Vector3((i % 2 == 0 ? -0.12f : 0.12f), 0, -0.55f * i), 1f) + Vector3.up * 0.01f;
                var f = BoxW(fp, "Print_" + i, q, new Vector3(0.08f, 0.004f, 0.16f), mud, false);
            }
            Spot(fp, "Clue_Footprints", fStart + new Vector3(0, 0.3f, -1.5f), new Vector3(1.2f, 0.6f, 4f)).Add("annie", StoryClueSpot.Kind.Clue, 3, null);
            // ---- chuông bạc ở trạm gác cạnh cổng
            // Trạm gác ngay ngoài cổng (phía đông, giữa hàng rào và con đường)
            var gp = FloorSpot(gate + new Vector3(9f, 0f, -5f), new Vector3(3.2f, 2.6f, 3.2f), Ground, false, 5f);
            var gh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Flooded_Grounds/Prefabs/Buildings/GuardHouse/GuardHouse_A.prefab");
            Transform guard = null;
            if (gh != null) { var ghi = (GameObject)PrefabUtility.InstantiatePrefab(gh, p); ghi.transform.SetPositionAndRotation(gp, Quaternion.Euler(0, 180f, 0)); ghi.name = "GuardHouse_V10"; guard = ghi.transform; }
            var bellPos = FloorSpot(gp + new Vector3(-2.6f, 0f, 0f), new Vector3(0.5f, 1f, 0.5f), Ground, false, 2f) + Vector3.up * 0.9f;
            var stand = BoxW(p, "Bell_Stand", bellPos + Vector3.down * 0.45f, new Vector3(0.4f, 0.9f, 0.4f), PropMat("M_WoodDark") ?? Flat("M_CH_OldWood", new Color(0.27f, 0.19f, 0.12f), 0.2f), true);
            var bell = Prop("BW10_SilverBell", p, bellPos, 30f, 1f, 0, "Annie_Bell");
            Spot(p, "Counter_Bell", bellPos + Vector3.up * 0.1f, new Vector3(0.4f, 0.35f, 0.4f)).Add("annie", StoryClueSpot.Kind.Counter, 0, bell);

            var gatePt = new GameObject("FogPushPoint").transform; gatePt.SetParent(p);
            gatePt.SetPositionAndRotation(Snap(gate + Vector3.forward * 3f, 2f), Quaternion.Euler(0f, 0f, 0f));
            var game = b.root.AddComponent<AnnieFogGame>();
            game.Configure("annie", b.visual, null, gatePt, oak, voice, BlackwoodAudioSynth.Load("ghost_scare_01"), BlackwoodAudioSynth.Load("sfx_jumpscare"));
            game.SetPorch(porchPt);
            var restPt = new GameObject("Annie_Perch").transform; restPt.SetParent(p); restPt.position = seat;
            game.SetWisp(restPt, b.light);
            // ---- mép sương: gốc cây chết, rễ cây, đá rêu quanh cây sồi và xích đu (không khối)
            var edge = Group("FogEdge_Dressing");
            PH("dead_tree_trunk_02", edge, Snap(trunk + Quaternion.Euler(0, -70f, 0) * toYard * 6.5f, 3f), 37f, 1f, 1, "Edge_DeadTrunk_A");
            PH("dead_tree_trunk", edge, Snap(trunk + Quaternion.Euler(0, 120f, 0) * toYard * 5f, 3f), 113f, 1f, 1, "Edge_DeadTrunk_B");
            PH("root_cluster_01", edge, Snap(trunk + Quaternion.Euler(0, 40f, 0) * toYard * 1.6f, 3f), 210f, 0.9f, 0, "Edge_Roots");
            PH("rock_moss_set_01", edge, Snap(trunk + Quaternion.Euler(0, -150f, 0) * toYard * 8f, 3f), 15f, 0.6f, 1, "Edge_MossRocks");
            PH("tree_stump_01", edge, Snap(swingPos + Quaternion.Euler(0, 90f, 0) * toYard * 3.2f, 3f), 60f, 1f, 1, "Edge_Stump");
            PH("boulder_01", edge, Snap(fStart + new Vector3(2.5f, 0f, 1.5f), 3f), 20f, 0.9f, 1, "Edge_Boulder");
            EditorUtility.SetDirty(game);
            b.root.transform.position = trunk + toYard * -6f;
            rep.Add($"Annie: oak {trunk:F1}{(tree == null ? " (thiếu prefab cây)" : "")}, swing {swingPos:F1}, bell {bellPos:F1}{(guard != null ? " (trạm gác " + gp.ToString("F1") + ")" : " (thiếu prefab trạm gác)")}, prints {fStart:F1}");
        }

        // =====================================================================
        // Rosie (Hỏa) — ngoài trời
        static Vector3 wellPos, shedPos, ashPos;
        static Light ashLanternLight;

        static void BuildRosie(Transform g, Transform porchPt)
        {
            var cfg = Config("Rosie", c => { c.rainSpeedFactor = 0.75f; },
                c => { c.navRule = ChildGhostConfig.NavRule.Anywhere; WispRules(c, 30f, 0f); c.resolveWhere = ChildGhostConfig.ResolveWhere.AtSpot; c.counterConsumes = CycleInventory.BottleFull; c.resolveNeedsRain = true; c.wishGivenOnResolve = false; });
            var play = new Bounds(new Vector3(75f, 12f, -27.5f), new Vector3(150f, 8f, 165f));
            var zone = new ChildZone
            {
                include = new[] { play },
                exclude = new[] { Mansion, new Bounds(hale.center, hale.size + new Vector3(0.6f, 6f, 0.6f)) }, // khu ngầm nằm dưới y 8 nên tự ra ngoài
            };
            // Tuần tra quanh sân, đường, cổng, Nhà Hale, kho dụng cụ
            wellPos = FloorSpot(new Vector3(62f, Ground, -16f), new Vector3(1.6f, 2.4f, 1.6f), Ground, false, 5f);
            shedPos = FloorSpot(new Vector3(hale.min.x - 6f, Ground, hale.max.z - 6f), new Vector3(3.6f, 2.8f, 2.8f), Ground, false, 8f);
            ashPos = FloorSpot(new Vector3(101f, Ground, -89f), new Vector3(2.4f, 1.6f, 2.2f), Ground, false, 6f);
            // Đường con quỷ đi tuần: sân, đường, cổng, quanh Nhà Hale, kho dụng cụ
            demonRoute.Clear();
            demonRoute.AddRange(new[] { wellPos + Vector3.right * 3f, new Vector3(60f, Ground, 2f), new Vector3(115f, Ground, 2f), gate + (Mansion.center - gate).normalized * 4f,
                              gate - (Mansion.center - gate).normalized * 8f, new Vector3(hale.max.x + 4f, Ground, hale.center.z), ashPos + Vector3.forward * 3f,
                              new Vector3(hale.min.x - 3f, Ground, hale.center.z), shedPos + Vector3.forward * 3f, (porch + wellPos) * 0.5f, new Vector3(40f, Ground, -30f), new Vector3(125f, Ground, -30f) });
            rosieZone = zone;

            var p = Group("Props_Rosie");
            // ---- giếng giữa sân + thùng chai
            Prop("BW10_Well", p, wellPos, 20f, 1f, 0, "Rosie_Well");
            PH("wooden_bucket_01", p, FloorSpot(wellPos + new Vector3(-1.1f, 0f, 0.5f), new Vector3(0.4f, 0.55f, 0.4f), Ground), 35f, 1f, 1, "Rosie_WellBucket");
            var wc = new GameObject("Col_Well"); wc.transform.SetParent(p); wc.transform.position = wellPos + Vector3.up * 0.44f;
            var cc = wc.AddComponent<CapsuleCollider>(); cc.radius = 0.64f; cc.height = 0.9f;
            Spot(p, "Well_Fill", wellPos + Vector3.up * 1.0f, new Vector3(1.0f, 0.4f, 1.0f)).Add("rosie", StoryClueSpot.Kind.Well, 0, null);
            Spot(p, "Clue_WellDrawing", wellPos + new Vector3(0f, 0.45f, -0.7f), new Vector3(0.7f, 0.6f, 0.2f)).Add("rosie", StoryClueSpot.Kind.Clue, 2, null);
            BoxW(p, "WellDrawing", wellPos + new Vector3(0f, 0.45f, -0.625f), new Vector3(0.4f, 0.3f, 0.004f), Flat("M_CH_Charcoal", new Color(0.05f, 0.05f, 0.05f), 0.1f), false);
            var cratePos = FloorSpot(wellPos + new Vector3(1.4f, 0, 0.8f), new Vector3(0.7f, 0.4f, 0.5f), Ground);
            PHOr("wooden_crate_01", "BW10_BottleCrate", p, cratePos, 15f, 0.85f, 1f, 1, "Rosie_BottleCrate");
            BottleSpot(p, "Bottle_1", cratePos + new Vector3(0f, 0.02f, 0f));
            BottleSpot(p, "Bottle_2", FloorSpot(new Vector3(70f, Ground, 3.5f), new Vector3(0.2f, 0.3f, 0.2f), Ground, false, 3f));
            // ---- kho dụng cụ (xà beng, can dầu, chăn len, trang nhật ký 20/12)
            float shedYaw = Quaternion.LookRotation(new Vector3(wellPos.x - shedPos.x, 0, wellPos.z - shedPos.z)).eulerAngles.y + 180f;
            shedYawS = shedYaw;
            var shed = Prop("BW10_ToolShed", p, shedPos, shedYaw + 180f, 1f, 0, "ToolShed"); // cửa của model (Blender −Y) xuất ra +Z Unity → xoay 180° cho cửa nhìn về giếng
            var rot = Quaternion.Euler(0, shedYaw, 0);
            Vector3 S(float x, float y, float z) => shedPos + rot * new Vector3(x, y, z);
            Blocker(shed.transform, "Col_Back", S(0, 1.3f, 1.2f), new Vector3(3.2f, 2.6f, 0.1f), shedYaw);
            Blocker(shed.transform, "Col_L", S(-1.6f, 1.3f, 0), new Vector3(0.1f, 2.6f, 2.4f), shedYaw);
            Blocker(shed.transform, "Col_R", S(1.6f, 1.3f, 0), new Vector3(0.1f, 2.6f, 2.4f), shedYaw);
            Blocker(shed.transform, "Col_FrontL", S(-1.15f, 1.3f, -1.2f), new Vector3(0.9f, 2.6f, 0.1f), shedYaw);
            Blocker(shed.transform, "Col_FrontR", S(1.15f, 1.3f, -1.2f), new Vector3(0.9f, 2.6f, 0.1f), shedYaw);
            var crow = Prop("BW_XaBeng", p, S(-1.0f, 0.55f, 0.95f), shedYaw, 1f, 0, "Shed_Crowbar");
            Spot(p, "Item_Crowbar", S(-1.0f, 0.62f, 0.95f), new Vector3(0.7f, 0.3f, 0.4f)).Add("", StoryClueSpot.Kind.Item, 0, crow, CycleInventory.Crowbar);
            var oil = PHOr("metal_jerrycan", "BW10_OilCan", p, S(0.6f, 0.06f, 0.9f), shedYaw + 90f, 0.8f, 1f, 0, "Shed_OilCan");
            PH("wooden_ladder", p, S(1.25f, 0.02f, -0.6f), shedYaw + 90f, 1.15f, 0, "Shed_Ladder");
            PH("wicker_basket_01", p, S(-0.2f, 1.62f, 0.95f), shedYaw, 1f, 0, "Shed_Basket");
            Spot(p, "Item_Oil", S(0.6f, 0.2f, 0.9f), new Vector3(0.4f, 0.45f, 0.35f)).Add("", StoryClueSpot.Kind.Item, 0, oil, CycleInventory.Oil);
            var blanket = Prop("BW10_Blanket", p, S(0.3f, 1.72f, 0.95f), shedYaw, 1f, 0, "Shed_Blanket");
            Spot(p, "Wish_Blanket", S(0.3f, 1.82f, 0.95f), new Vector3(0.7f, 0.3f, 0.5f)).Add("rosie", StoryClueSpot.Kind.WishItem, 0, blanket);
            Prop("BW_Vademecum", p, S(-0.5f, 1.12f, 0.95f), shedYaw + 10f, 1f, 0, "Shed_Diary");
            Spot(p, "Clue_Diary_2012", S(-0.5f, 1.2f, 0.95f), new Vector3(0.45f, 0.3f, 0.4f)).Add("rosie", StoryClueSpot.Kind.Clue, 0, null);
            BottleSpot(p, "Bottle_3", S(1.2f, 0.06f, 0.6f));
            BoxW(p, "Shed_Board", S(-1.54f, 1.4f, 0.2f), new Vector3(0.02f, 0.4f, 0.55f), PropMat("M_WoodDark") ?? Flat("M_CH_OldWood", new Color(0.27f, 0.19f, 0.12f), 0.2f), false);
            Spot(p, "Note_Shed", S(-1.45f, 1.4f, 0.2f), new Vector3(0.25f, 0.5f, 0.6f)).Add("", StoryClueSpot.Kind.Note, 0, null, "v10note.shed");
            var shedLight = new GameObject("ShedLamp").AddComponent<Light>(); shedLight.transform.SetParent(p); shedLight.transform.position = S(0, 2.2f, 0.3f);
            shedLight.type = LightType.Point; shedLight.range = 4.5f; shedLight.intensity = 0.5f; shedLight.color = new Color(1f, 0.75f, 0.45f); shedLight.shadows = LightShadows.None;
            // ---- bãi tro + cọc cháy sau Nhà Hale, ruy băng, đèn lồng vỡ
            Prop("BW10_AshPile", p, ashPos, 0f, 1f, 0, "Rosie_AshPile");
            var ashMat = PropMat("M_V10_Ash");
            if (ashMat != null) { ashMat.SetColor("_BaseColor", new Color(0.42f, 0.41f, 0.4f)); BlackwoodMaterialUtil.Validate(ashMat); EditorUtility.SetDirty(ashMat); } // tro xám than, không trắng như tuyết
            Spot(p, "Clue_Ash", ashPos + new Vector3(0, 0.5f, 0), new Vector3(1.6f, 0.8f, 1.6f)).Add("rosie", StoryClueSpot.Kind.Clue, 1, null);
            var ribbon = Prop("BW10_Ribbon", p, Snap(ashPos + new Vector3(0.7f, 0f, -0.4f), 1f) + Vector3.up * 0.02f, 30f, 1f, 0, "Rosie_Ribbon");
            Spot(p, "Relic_Ribbon", ribbon.transform.position + Vector3.up * 0.1f, new Vector3(0.4f, 0.3f, 0.4f)).Add("rosie", StoryClueSpot.Kind.Relic, 0, ribbon);
            var lanternPos = Snap(ashPos + new Vector3(-1.4f, 0, 0.6f), 1f);
            var lantern = PHOr("wooden_lantern_01", "BW10_BrokenLantern", p, lanternPos, 160f, 0.75f, 1f, 0, "Rosie_Lantern");
            if (lantern.transform.childCount > 0) lantern.transform.GetChild(0).RotateAround(lanternPos, lantern.transform.right, 11f); // đèn vỡ, nghiêng
            var ribbonTied = Prop("BW10_Ribbon", lantern.transform, lanternPos + Vector3.up * 0.27f, 0f, 0.6f, 0, "Ribbon_Tied");
            var wreathOn = Prop("BW10_Wreath", lantern.transform, lanternPos + Vector3.up * 0.04f, 0f, 0.9f, 0, "Delivered_Wreath");
            Spot(p, "Spot_Lantern", lanternPos + Vector3.up * 0.18f, new Vector3(0.6f, 0.45f, 0.6f))
                .Add("rosie", StoryClueSpot.Kind.ResolveAt, 0, ribbonTied)       // tạt nước lúc mưa rồi buộc ruy băng
                .Add("annie", StoryClueSpot.Kind.WishDeliver, 0, wreathOn)        // vòng hoa của Annie cho Rosie
                .Add("rosie", StoryClueSpot.Kind.Clue, 3, null);
            ashLanternLight = new GameObject("AshLanternGlow").AddComponent<Light>();
            ashLanternLight.transform.SetParent(lantern.transform, false); ashLanternLight.transform.localPosition = Vector3.up * 0.12f;
            ashLanternLight.type = LightType.Point; ashLanternLight.range = 3f; ashLanternLight.intensity = 0.5f; ashLanternLight.color = new Color(1f, 0.5f, 0.2f); ashLanternLight.shadows = LightShadows.None;
            // cọc cháy + củi cháy dở quanh bãi tro
            PH("dead_tree_trunk", p, Snap(ashPos + new Vector3(1.6f, 0f, 1.1f), 1.5f), 64f, 0.7f, 0, "Rosie_CharredLog");
            PH("stone_fire_pit", p, Snap(ashPos + new Vector3(-0.2f, 0f, -0.1f), 1.5f), 0f, 1.25f, 0, "Rosie_PyreRing");
            // ---- đốm sáng cam đậu trên chiếc đèn lồng vỡ, tàn lửa bay quanh
            var home = new[] { lanternPos + Vector3.up * 0.55f, ashPos + Vector3.up * 0.3f, lanternPos + new Vector3(1.2f, 0.4f, 0.6f) };
            SpawnWisp(g, "rosie", "Rosie", RosieC, cfg, zone, home, porchPt, ChildGhostAI.Hunter.Demon, 0.25f, BlackwoodAudioSynth.Load("hk_burn_hiss_loop"), null, true);
            rep.Add($"Rosie: well {wellPos:F1}, shed {shedPos:F1} yaw {shedYaw:F0}, ash {ashPos:F1}");
        }

        static void BottleSpot(Transform p, string name, Vector3 pos)
        {
            var b = PHOr("wine_bottles_01", "BW10_Bottle", p, pos, (name.Sum(ch => ch) * 47) % 360, 1f, 1f, 0, name, "glass_green");
            Spot(p, "Item_" + name, pos + Vector3.up * 0.13f, new Vector3(0.3f, 0.32f, 0.3f)).Add("", StoryClueSpot.Kind.Item, 0, b, CycleInventory.BottleEmpty);
        }

        // =====================================================================
        // Toby (Thổ) — tầng hầm (hầm Nhà Hale + Đường Hầm Thợ Xây)
        static Transform tobyExit;

        static void BuildToby(Transform g, Transform porchPt)
        {
            var cfg = Config("Toby", null,
                c => { c.navRule = ChildGhostConfig.NavRule.Anywhere; WispRules(c, 40f, 30f); c.resolveWhere = ChildGhostConfig.ResolveWhere.AtGhost; c.counterConsumes = ""; c.resolveNeedsRain = false; c.wishGivenOnResolve = false; });
            var zone = UnderZone();
            // Điểm vào khu ngầm: chân cầu thang Nhà Hale (dốc chạm sàn ở x 81,3)
            // (sơ đồ chụp từ trên: cầu thang Nhà Hale đổ xuống ở x ≈ 82,7, z ≈ −77, mở vào hành lang rộng 5 m chạy về phía đông)
            var arrive = NavPoint(new Vector3(82.4f, 1f, -76.9f), 3f);
            // Lưới điểm NavMesh trong khu ngầm; NavMesh ở đây bị chia mảnh (ô cửa hẹp) → Toby dùng vùng liền lớn nhất
            var all = new List<Vector3>();
            for (float x = under.min.x + 1f; x < under.max.x; x += 3f)
                for (float z = under.min.z + 1f; z < under.max.z; z += 3f)
                    foreach (var y in new[] { under.min.y + 0.3f, 0f, 4.2f })
                        if (NavMesh.SamplePosition(new Vector3(x, y, z), out var h, 1.2f, NavMesh.AllAreas) && InUnder(h.position) && !all.Any(q => (q - h.position).sqrMagnitude < 4f)) all.Add(h.position);
            var grp = new int[all.Count]; for (int i = 0; i < grp.Length; i++) grp[i] = -1;
            int ng = 0; var np = new NavMeshPath();
            for (int i = 0; i < all.Count; i++)
            {
                if (grp[i] >= 0) continue; grp[i] = ng;
                for (int j = i + 1; j < all.Count; j++)
                    if (grp[j] < 0 && NavMesh.CalculatePath(all[i], all[j], NavMesh.AllAreas, np) && np.status == NavMeshPathStatus.PathComplete) grp[j] = ng;
                ng++;
            }
            int best = Enumerable.Range(0, Mathf.Max(1, ng)).OrderByDescending(k => grp.Count(x => x == k)).FirstOrDefault();
            var pts = all.Where((q, i) => grp[i] == best).ToList();
            var start = pts.Count > 0 ? pts.OrderBy(q => (q - (arrive + Vector3.right * 4f)).sqrMagnitude).First() : arrive;
            float PathLen(Vector3 to) { var path = new NavMeshPath(); if (!NavMesh.CalculatePath(start, to, NavMesh.AllAreas, path)) return 0f; float L = 0; for (int i = 1; i < path.corners.Length; i++) L += Vector3.Distance(path.corners[i - 1], path.corners[i]); return L; }
            var byDist = pts.OrderBy(PathLen).ToList();
            var far = byDist.Count > 0 ? byDist[byDist.Count - 1] : arrive + Vector3.forward * 10f;
            // Phòng Tám Người = phòng xếp hàng giường ở góc đông nam tổ hợp ngầm
            var mid = NavMesh.SamplePosition(new Vector3(98.4f, 1f, -103f), out var cotRoom, 3f, NavMesh.AllAreas) ? cotRoom.position : byDist.Count > 2 ? byDist[byDist.Count / 2] : arrive + Vector3.forward * 5f;
            var wps = byDist.Where((q, i) => i % Mathf.Max(1, byDist.Count / 9) == 0).Take(10).ToArray();
            if (wps.Length < 2) wps = new[] { arrive, mid, far };
            peakeUnder.Clear(); peakeUnder.AddRange(wps); peakeUnder.Add(mid);

            var p = Group("Props_Toby");
            // ---- ván chắn đầu đường hầm (cần xà beng) — ngay sau chân cầu thang, chắn lối vào khu ngầm
            // ngang miệng hành lang (rộng ~5 m) ngay chân cầu thang
            var bdir = Vector3.right;
            var boardsAt = new Vector3(83.7f, arrive.y, -77.0f);
            float byaw = 90f;
            var boards = new GameObject("Tunnel_Boards").transform; boards.SetParent(p); boards.SetPositionAndRotation(boardsAt, Quaternion.Euler(0, byaw, 0));
            var wood = PropMat("M_WoodDark") ?? Flat("M_CH_OldWood", new Color(0.27f, 0.19f, 0.12f), 0.2f);
            for (int i = 0; i < 6; i++)
            {
                var pl = GB.Box(props, "Plank_" + i, Vector3.zero, new Vector3(5.4f, 0.22f, 0.05f), wood, false, true);
                pl.SetParent(boards, false); pl.localPosition = new Vector3(0, 0.25f + i * 0.42f, 0); pl.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 4f : -5f));
            }
            var bcol = boards.gameObject.AddComponent<BoxCollider>(); bcol.center = new Vector3(0, 1.4f, 0); bcol.size = new Vector3(5.6f, 2.8f, 0.2f);
            var bspot = Spot(p, "Barrier_Boards", boardsAt - bdir * 0.35f + Vector3.up * 1.2f, new Vector3(2.4f, 1.6f, 0.4f));
            bspot.transform.rotation = Quaternion.Euler(0, byaw, 0);
            bspot.Add("", StoryClueSpot.Kind.Barrier, 0, boards.gameObject);
            // ---- trang nhật ký 21/12 ở hầm Nhà Hale (trước ván chắn)
            var dPos = FloorSpot(new Vector3(82.6f, arrive.y, -75.6f), new Vector3(0.4f, 0.2f, 0.4f), arrive.y, false, 1.2f);
            Prop("BW_Vademecum", p, dPos, 40f, 1f, 0, "Toby_Diary");
            Spot(p, "Clue_Diary_2112", dPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f)).Add("toby", StoryClueSpot.Kind.Clue, 0, null);
            // ---- Phòng Tám Người: bản nhạc ru
            var sheetPos = FloorSpot(mid, new Vector3(0.4f, 0.1f, 0.4f), mid.y, false, 2f);
            BoxW(p, "Toby_Lullaby", sheetPos + Vector3.up * 0.004f, new Vector3(0.22f, 0.004f, 0.3f), PropMat("M_PaperOld") ?? Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f), false);
            Spot(p, "Clue_Lullaby", sheetPos + Vector3.up * 0.12f, new Vector3(0.5f, 0.3f, 0.5f)).Add("toby", StoryClueSpot.Kind.Clue, 2, null);
            // ---- đoạn hầm sập (cuối khu): đất đá, bàn tay xương + viên bi, xẻng gãy, hình vẽ phấn, tấm ván bản đồ
            var farDir = far - (byDist.Count > 3 ? byDist[byDist.Count - 3] : mid); farDir.y = 0; if (farDir.sqrMagnitude < 0.01f) farDir = Vector3.forward; farDir.Normalize();
            var rubble = Prop("BW10_Rubble", p, far + farDir * 1.4f, Quaternion.LookRotation(farDir).eulerAngles.y, 1f, 1, "Toby_Collapse");
            foreach (var r in rubble.GetComponentsInChildren<Renderer>()) r.enabled = false; // chỉ giữ va chạm; hình là đá thật bên dưới
            var side = Quaternion.Euler(0, 90, 0) * farDir;
            PH("rock_moss_set_01", p, Snap(far + farDir * 1.5f, 1f), Quaternion.LookRotation(farDir).eulerAngles.y, 0.42f, 0, "Toby_RockPile");
            PH("dead_tree_trunk", p, Snap(far + farDir * 1.0f, 1f) + Vector3.up * 0.35f, Quaternion.LookRotation(side).eulerAngles.y + 12f, 0.75f, 0, "Toby_BrokenBeam");
            PH("boulder_01", p, Snap(far + farDir * 1.9f + side * 1.1f, 1f), 33f, 0.75f, 1, "Toby_Boulder_A");
            PH("boulder_01", p, Snap(far + farDir * 2.1f - side * 1.0f, 1f), 141f, 0.6f, 1, "Toby_Boulder_B");
            PH("root_cluster_01", p, far + farDir * 1.2f + Vector3.up * 2.2f, 75f, 0.5f, 0, "Toby_CeilingRoots", null, true);
            var handPos = Snap(far + farDir * 0.4f + Quaternion.Euler(0, 90, 0) * farDir * 0.5f, 1f);
            Prop("BW10_BoneHand", p, handPos, 0f, 1f, 0, "Toby_BoneHand");
            var marble = Prop("BW10_Marble", p, handPos + Vector3.up * 0.13f + farDir * 0.03f, 0f, 1f, 0, "Toby_Marble");
            Spot(p, "Relic_Marble", handPos + Vector3.up * 0.12f, new Vector3(0.35f, 0.35f, 0.35f)).Add("toby", StoryClueSpot.Kind.Relic, 0, marble);
            var shovelPos = Snap(far - Quaternion.Euler(0, 90, 0) * farDir * 0.7f, 1f);
            Prop("BW10_ToyShovel", p, shovelPos, 70f, 1f, 0, "Toby_Shovel");
            Spot(p, "Clue_Shovel", shovelPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f)).Add("toby", StoryClueSpot.Kind.Clue, 1, null);
            var boardPos = Snap(far - farDir * 0.8f + Quaternion.Euler(0, 90, 0) * farDir * 0.8f, 1f);
            var board = Prop("BW10_ChalkBoard", p, boardPos, 15f, 1f, 0, "Toby_ChalkMap");
            var blanketOn = Prop("BW10_Blanket", p, Snap(far - farDir * 0.3f, 1f), 0f, 0.8f, 0, "Delivered_Blanket");
            Spot(p, "Spot_TobyCorner", boardPos + Vector3.up * 0.15f, new Vector3(0.9f, 0.4f, 0.7f))
                .Add("rosie", StoryClueSpot.Kind.WishDeliver, 0, blanketOn)   // chăn len của Rosie đắp cho Toby
                .Add("toby", StoryClueSpot.Kind.WishItem, 0, board);
            var chalkPos = far + farDir * 0.2f + Vector3.up * 1.2f + Quaternion.Euler(0, -90, 0) * farDir * 1.0f;
            BoxW(p, "Toby_ChalkDrawing", chalkPos, new Vector3(0.5f, 0.35f, 0.01f), Flat("M_CH_ChalkWall", new Color(0.75f, 0.75f, 0.72f), 0.1f), false);
            Spot(p, "Clue_ChalkWall", chalkPos, new Vector3(0.8f, 0.6f, 0.5f)).Add("toby", StoryClueSpot.Kind.Clue, 3, null);
            // ---- lối tắt của Toby: đống đất mở ra → chiếu nghỉ hầm tế, nơi đoạn hầm sập năm 2009 (hai chiều)
            tobyExit = new GameObject("TobyShortcut_Exit").transform; tobyExit.SetParent(p);
            tobyExit.SetPositionAndRotation(CellarOrigin + new Vector3(-6.5f, -10f + 0.05f, 4.6f), Quaternion.Euler(0, 180f, 0));
            var entry = new GameObject("TobyShortcut_Entry").transform; entry.SetParent(p);
            entry.SetPositionAndRotation(far, Quaternion.LookRotation(-farDir));
            var tp = new GameObject("TobyShortcut").AddComponent<TunnelPassage>(); tp.transform.SetParent(p); tp.transform.position = far + farDir * 0.9f + Vector3.up * 1f;
            var tpc = tp.gameObject.AddComponent<BoxCollider>(); tpc.isTrigger = true; tpc.size = new Vector3(1.6f, 1.6f, 1.2f);
            tp.Configure(tobyExit, null, true);
            var back = new GameObject("TobyShortcut_Back").AddComponent<TunnelPassage>(); back.transform.SetParent(p);
            back.transform.position = CellarOrigin + new Vector3(-6.5f, -10f + 0.8f, 6.05f); // trước đống đá Rubble_2009Tunnel
            var bkc = back.gameObject.AddComponent<BoxCollider>(); bkc.isTrigger = true; bkc.size = new Vector3(2.0f, 1.4f, 0.6f);
            back.Configure(entry, null, true);
            // ---- đốm sáng vàng đất nằm sát mặt đất ở đoạn hầm sập
            var home = new[] { Snap(far + farDir * 0.3f, 1f), Snap(far - farDir * 0.6f + side * 0.5f, 1f), Snap(far - farDir * 1.2f, 1f) };
            SpawnWisp(g, "toby", "Toby", TobyC, cfg, zone, home, porchPt, ChildGhostAI.Hunter.Peake, 0.22f, BlackwoodAudioSynth.Load("sfx_scratch_loop"), null, false, 0.85f);
            rep.Add($"Toby: arrive {arrive:F1}, start {start:F1}, boards {boardsAt:F1}, mid {mid:F1}, collapse {far:F1}, vùng chính {pts.Count}/{all.Count} điểm ({ng} mảnh)");
        }

        static ChildZone UnderZone()
        {
            float top = Mathf.Min(under.max.y, 8.5f);
            return new ChildZone { include = new[] { new Bounds(new Vector3(under.center.x, (under.min.y + top) * 0.5f, under.center.z), new Vector3(under.size.x, top - under.min.y, under.size.z)) } };
        }

        static Vector3 NavPoint(Vector3 p, float r) => NavMesh.SamplePosition(p, out var h, r, NavMesh.AllAreas) ? h.position : p;

        // =====================================================================
        // Henry (Kim) — tầng 2 dinh thự
        static Vector3 clockPos;

        static void BuildHenry(Transform g, Transform porchPt)
        {
            var cfg = Config("Henry", null,
                c => { c.navRule = ChildGhostConfig.NavRule.Floor2Only; WispRules(c, 30f, 0f); c.resolveWhere = ChildGhostConfig.ResolveWhere.AtGhost; c.counterConsumes = ""; c.resolveNeedsRain = false; c.wishGivenOnResolve = true; });
            var zone = new ChildZone { include = new[] { new Bounds(new Vector3(88.7f, 19.5f, 17.5f), new Vector3(44.5f, 4f, 20.6f)) } };
            peakeF2.Clear();
            peakeF2.AddRange(new[] { new Vector3(80.7f, F2, 25.5f), new Vector3(100.7f, F2, 25.5f), new Vector3(100.7f, F2, 9.5f), new Vector3(80.7f, F2, 9.5f),
                              new Vector3(72.7f, F2, 23.5f), new Vector3(72.7f, F2, 11.5f), new Vector3(108.7f, F2, 17.5f), new Vector3(106.7f, F2, 9.5f) });

            var p = Group("Props_Henry");
            // ---- đồng hồ lớn ở hành lang tầng 2 (cạnh bắc, quay mặt vào giếng trời)
            clockPos = FloorSpot(new Vector3(90.7f, F2, 26.85f), new Vector3(0.65f, 2.3f, 0.5f), F2, false, 3f);
            var clock = PHOr("vintage_grandfather_clock_01", "BW10_GrandClock", p, clockPos, 180f, 1f, 1f, 1, "GrandClock");
            var tick = Src(clock.transform, "Tick", true, BlackwoodAudioSynth.Load("sfx_clock_tick"), 14f); tick.volume = 0.5f;
            var bell = Src(clock.transform, "Chime", false, BlackwoodAudioSynth.Load("sfx_clock_chime") ?? BlackwoodAudioSynth.Load("sfx_stinger_detect"), 60f);
            bell.transform.localPosition = new Vector3(0, 2.1f, 0);
            clock.AddComponent<GrandClockChime>().Configure(null, tick, bell);
            var fwd = Quaternion.Euler(0, 180f, 0) * Vector3.forward;
            var watch = PHOr("vintage_pocket_watch", "BW10_PocketWatch", p, clockPos + Vector3.up * 1.0f + fwd * 0.26f, 180f, 1f, 1f, 0, "Henry_Watch");
            Spot(p, "Relic_Watch", clockPos + Vector3.up * 1.0f + fwd * 0.3f, new Vector3(0.5f, 0.45f, 0.3f)).Add("henry", StoryClueSpot.Kind.Relic, 0, watch);
            Prop("BW10_Gears", p, clockPos + Vector3.up * 0.55f + fwd * 0.1f, 180f, 1f, 0, "Henry_Gears");
            Spot(p, "Clue_Gears", clockPos + Vector3.up * 0.55f + fwd * 0.3f, new Vector3(0.5f, 0.5f, 0.3f)).Add("henry", StoryClueSpot.Kind.Clue, 1, null);
            var mapAtClock = Prop("BW10_ChalkBoard", p, clockPos + fwd * 0.55f + Vector3.right * 0.6f, 200f, 0.9f, 0, "Delivered_ChalkMap");
            Spot(p, "Spot_ClockBase", clockPos + fwd * 0.5f + Vector3.up * 0.25f, new Vector3(1.2f, 0.5f, 0.6f)).Add("toby", StoryClueSpot.Kind.WishDeliver, 0, mapAtClock);
            // ---- Phòng Trẻ Em: hộp nhạc (khắc chế Toby), hộp nến (khắc chế Henry), ghi chú sơ Agnes
            // tủ đầu giường cạnh giường Phòng Trẻ Em: hộp nhạc + hộp nến
            var standAt = FloorSpot(new Vector3(72.0f, F2, 26.6f), new Vector3(0.5f, 0.6f, 0.45f), F2, false, 1.2f);
            float standTop = 0.56f;
            var stand = PH("painted_wooden_nightstand", p, standAt, 180f, 1f, 1, "Kids_Nightstand");
            if (stand != null) standTop = 0.62f;
            else BoxW(p, "Kids_Nightstand", standAt + Vector3.up * 0.28f, new Vector3(0.5f, 0.56f, 0.42f), PropMat("M_WoodDark") ?? Flat("M_CH_OldWood", new Color(0.27f, 0.19f, 0.12f), 0.2f), true);
            var mbPos = standAt + new Vector3(-0.1f, standTop, 0f);
            var mb = Prop("BW10_MusicBox", p, mbPos, 160f, 1f, 0, "Toby_MusicBox");
            Spot(p, "Counter_MusicBox", mbPos + Vector3.up * 0.1f, new Vector3(0.35f, 0.3f, 0.35f)).Add("toby", StoryClueSpot.Kind.Counter, 0, mb);
            var cbPos = standAt + new Vector3(0.14f, standTop, 0.05f);
            var cb = PHOr("wooden_candlestick", "BW10_CandleBox", p, cbPos, 180f, 1f, 1f, 0, "Henry_CandleBox");
            // Phòng Trẻ Em: ghế bập bênh, rương đồ chơi
            PH("Rockingchair_01", p, FloorSpot(new Vector3(74.6f, F2, 25.4f), new Vector3(0.75f, 1f, 0.85f), F2, false, 1.6f), 215f, 1f, 1, "Kids_RockingChair");
            PH("treasure_chest", p, FloorSpot(new Vector3(69.4f, F2, 24.8f), new Vector3(0.9f, 0.62f, 0.55f), F2, false, 1.6f), 90f, 0.8f, 1, "Kids_ToyChest");
            // Phòng Gia Nhân: guồng quay sợi
            PH("spinning_wheel_01", p, FloorSpot(new Vector3(71.5f, F2, 11.5f), new Vector3(0.6f, 1f, 1.05f), F2, false, 1.6f), 30f, 1f, 1, "Servant_SpinningWheel");
            Spot(p, "Counter_Candle", cbPos + Vector3.up * 0.08f, new Vector3(0.4f, 0.3f, 0.3f)).Add("henry", StoryClueSpot.Kind.Counter, 0, cb);
            var notePos = TopOrFloor(new Vector3(68.0f, F2, 21.0f), F2);
            BoxW(p, "Henry_AgnesNote", notePos + Vector3.up * 0.004f, new Vector3(0.16f, 0.004f, 0.22f), PropMat("M_PaperOld") ?? Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f), false);
            Spot(p, "Clue_AgnesNote", notePos + Vector3.up * 0.1f, new Vector3(0.4f, 0.3f, 0.4f)).Add("henry", StoryClueSpot.Kind.Clue, 2, null);
            // ---- Phòng Gia Nhân: nhật ký 22/12
            var d2 = TopOrFloor(new Vector3(70.0f, F2, 9.5f), F2);
            Prop("BW_Vademecum", p, d2, 120f, 1f, 0, "Henry_Diary");
            Spot(p, "Clue_Diary_2212", d2 + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f)).Add("henry", StoryClueSpot.Kind.Clue, 0, null);
            // ---- Thư Viện: sổ tay vẽ bánh răng (chữ ẩn — ban đêm)
            var nbPos = TopOrFloor(new Vector3(108.9f, F2, 15.0f), F2);
            Prop("BW_Vademecum", p, nbPos, 75f, 0.85f, 0, "Henry_Notebook");
            Spot(p, "Clue_Notebook", nbPos + Vector3.up * 0.1f, new Vector3(0.45f, 0.3f, 0.45f)).Add("henry", StoryClueSpot.Kind.Clue, 3, null);
            // ---- đốm sáng trắng bạc đứng trước đồng hồ lớn, sáng tối theo tiếng tích tắc
            var home = new[] { clockPos + fwd * 0.75f, clockPos + fwd * 1.3f + Vector3.right * 0.8f, clockPos + fwd * 1.3f - Vector3.right * 0.8f };
            SpawnWisp(g, "henry", "Henry", HenryC, cfg, zone, home, porchPt, ChildGhostAI.Hunter.Peake, 1.25f, BlackwoodAudioSynth.Load("ghost_breath_loop"), null);
            kidsRoom = new GameObject("Peake_KidsRoomCheck").transform; kidsRoom.SetParent(p); kidsRoom.position = Snap(new Vector3(72.7f, F2, 23.5f), 1f);
            rep.Add($"Henry: clock {clockPos:F1}, musicbox {mbPos:F1}, candles {cbPos:F1}, note {notePos:F1}, diary {d2:F1}, notebook {nbPos:F1}");
        }

        /// <summary>Mặt bàn/kệ nếu ngay dưới điểm dò có đồ đạc (cao ≤ 1,3 m), không thì sàn trống gần đó.</summary>
        static Vector3 TopOrFloor(Vector3 probe, float floorY)
        {
            if (Physics.Raycast(new Vector3(probe.x, floorY + 1.4f, probe.z), Vector3.down, out var h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && h.point.y > floorY + 0.35f && h.normal.y > 0.8f)
                return h.point;
            return FloorSpot(probe, new Vector3(0.4f, 0.2f, 0.4f), floorY);
        }

        // =====================================================================
        // Nhà Hale: trại của Julian (túi ngủ, ghi chú, đèn bão, trang nhật ký đầu, bức vẽ "Nhà mới 1924")
        static void BuildHale()
        {
            var p = Group("Hale_JulianCamp");
            float floorY = Snap(new Vector3(hale.center.x, hale.min.y + 4f, hale.center.z), 1f).y;
            // tầng trệt Nhà Hale: sàn thấp nhất có mái che phía trên (dò quanh tâm)
            var probe = new Vector3(Mathf.Lerp(hale.min.x, hale.max.x, 0.55f), hale.min.y + 3.5f, Mathf.Lerp(hale.min.z, hale.max.z, 0.55f));
            var camp = FloorSpot(probe, new Vector3(1.0f, 0.3f, 2.2f), Snap(probe, 0.5f).y, false, 6f);
            haleCamp = camp;
            Prop("BW10_SleepingBag", p, camp, 15f, 1f, 0, "Julian_SleepingBag");
            var lantern = PHOr("Lantern_01", "BW10_StormLantern", p, camp + new Vector3(0.7f, 0, 0.9f), 20f, 1.1f, 1f, 0, "Julian_StormLantern");
            PH("vintage_oil_lamp", p, camp + new Vector3(1.05f, 0f, -0.2f), 0f, 0.55f, 0, "Julian_OilLamp");
            Spot(p, "Item_Lantern", camp + new Vector3(0.7f, 0.15f, 0.9f), new Vector3(0.35f, 0.4f, 0.35f)).Add("", StoryClueSpot.Kind.Item, 0, lantern, CycleInventory.Lantern);
            var paper = PropMat("M_PaperOld") ?? Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f);
            BoxW(p, "Julian_Note", camp + new Vector3(-0.6f, 0.004f, 0.6f), new Vector3(0.15f, 0.004f, 0.2f), paper, false);
            Spot(p, "Note_Julian", camp + new Vector3(-0.6f, 0.12f, 0.6f), new Vector3(0.4f, 0.3f, 0.4f)).Add("", StoryClueSpot.Kind.Note, 0, null, "v10note.julian");
            Prop("BW_Vademecum", p, camp + new Vector3(-0.7f, 0f, -0.3f), 200f, 1f, 0, "Peake_FirstPage");
            Spot(p, "Diary_FirstPage", camp + new Vector3(-0.7f, 0.1f, -0.3f), new Vector3(0.45f, 0.3f, 0.45f)).Add("", StoryClueSpot.Kind.DiaryPage, 0, null);
            BoxW(p, "NewHome_Drawing", camp + new Vector3(0.2f, 0.004f, -0.9f), new Vector3(0.3f, 0.004f, 0.22f), paper, false);
            Spot(p, "Note_NewHome", camp + new Vector3(0.2f, 0.12f, -0.9f), new Vector3(0.45f, 0.3f, 0.4f)).Add("", StoryClueSpot.Kind.Note, 0, null, "v10note.newhome");
            // Vòng khép kín (v11 §13): ghi chú của chính người chơi + vạch khắc trên sàn cạnh túi ngủ (chỉ hiện khi đã tua lại)
            var loopGo = new GameObject("LoopNote"); loopGo.transform.SetParent(p); loopGo.transform.position = camp + new Vector3(0.35f, 0.12f, 1.25f);
            var lbc = loopGo.AddComponent<BoxCollider>(); lbc.isTrigger = true; lbc.size = new Vector3(0.4f, 0.3f, 0.4f);
            var loopPaper = BoxW(p, "LoopNote_Paper", camp + new Vector3(0.35f, 0.005f, 1.25f), new Vector3(0.16f, 0.004f, 0.21f), paper, false);
            loopPaper.rotation = Quaternion.Euler(0f, 27f, 0f);
            var tally = new GameObject("LoopNote_Tally").transform; tally.SetParent(p); tally.position = camp + new Vector3(-0.45f, 0.004f, 1.2f);
            var scratch = Flat("M_CH_Scratch", new Color(0.46f, 0.38f, 0.29f), 0.05f); // vết khắc lộ thớ gỗ sáng hơn sàn
            for (int g = 0; g < 3; g++)
                for (int k = 0; k < 5; k++)
                {
                    var m = BoxW(tally, "Mark" + (g * 5 + k), tally.position + new Vector3(g * 0.16f + (k < 4 ? k * 0.025f : 0.037f), 0f, 0f), new Vector3(0.012f, 0.003f, 0.1f), scratch, false);
                    if (k == 4) m.rotation = Quaternion.Euler(0f, 62f, 0f);
                }
            loopGo.AddComponent<LoopNote>().Configure(loopPaper.gameObject, tally.gameObject);
            var l = new GameObject("CampCandle").AddComponent<Light>(); l.transform.SetParent(p); l.transform.position = camp + new Vector3(0.7f, 0.5f, 0.9f);
            l.type = LightType.Point; l.range = 3.5f; l.intensity = 0.6f; l.color = new Color(1f, 0.7f, 0.4f); l.shadows = LightShadows.None;
            rep.Add($"Hale camp {camp:F1} (floor {floorY:F1})");
        }

        // =====================================================================
        // Đêm cuối: cửa 5 dấu ấn, xích nắp hầm, Sảnh Tế (con quỷ, bệ đá 5 góc)
        static void BuildFinalNight()
        {
            var p = Group("FinalNight");
            float yb = CellarOrigin.y - 10f;
            var hallCenter = CellarOrigin + new Vector3(-6.5f, -10f, -12f);
            // ---- cửa đá 5 dấu ấn ở lối vào Sảnh Tế (z thế giới 14,3), quay mặt về hành lang
            var doorPos = CellarOrigin + new Vector3(-6.5f, -10f, -6.05f);
            var door = Prop("BW10_SealDoor", p, doorPos, 0f, 1f, 0, "SealDoor");
            Blocker(door.transform, "Col_SealDoor", doorPos + Vector3.up * 1.5f, new Vector3(2.2f, 3f, 0.3f));
            var seals = new GameObject[5];
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.PI / 2f + 2f * Mathf.PI * k / 5f;
                var sp = doorPos + new Vector3(Mathf.Cos(a) * 0.45f, 1.35f + Mathf.Sin(a) * 0.45f, 0.11f);
                var s = Prop("BW10_Seal", door.transform, sp, 0f, 1f, 0, "Seal_" + k);
                s.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var sl = new GameObject("Glow").AddComponent<Light>(); sl.transform.SetParent(s.transform, false); sl.transform.localPosition = Vector3.up * 0.1f;
                sl.type = LightType.Point; sl.range = 1.6f; sl.intensity = 0.8f; sl.color = new Color(1f, 0.15f, 0.05f); sl.shadows = LightShadows.None;
                seals[k] = s;
            }
            var chains = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Chain_") && t.parent != null && t.parent.name == "CellarHatch_Closed").OrderBy(t => t.name).Select(t => t.gameObject).ToArray();
            // trang nhật ký cuối (23/12) trên sàn hành lang trước cửa đá — đọc được trước khi bước vào Sảnh Tế
            var pgPos = FloorSpot(doorPos + new Vector3(1.1f, 1.5f, 1.6f), new Vector3(0.35f, 0.2f, 0.35f), yb, false, 2.4f);
            var lastPaper = PropMat("M_PaperOld") ?? Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f);
            BoxW(p, "Diary_LastPage_Paper", pgPos + new Vector3(0f, 0.004f, 0f), new Vector3(0.15f, 0.004f, 0.21f), lastPaper, false).rotation = Quaternion.Euler(0f, -18f, 0f);
            Spot(p, "Diary_LastPage", pgPos + new Vector3(0f, 0.12f, 0f), new Vector3(0.45f, 0.3f, 0.45f)).Add("", StoryClueSpot.Kind.DiaryPage, 6, null);
            var sc = p.gameObject.AddComponent<SealsAndChains>();
            sc.Configure(chains, seals, door, BlackwoodAudioSynth.Load("sfx_chains_break"), BlackwoodAudioSynth.Load("sfx_rumble"));
            // ---- Sảnh Tế: bệ đá 5 góc thay bệ đá cũ, con quỷ, kỷ vật trên từng góc
            var beda = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "BeDa");
            var pedPos = beda != null ? new Vector3(beda.position.x, yb, beda.position.z) : hallCenter + new Vector3(0, 0, -1.5f);
            var ped = Prop("BW10_Pedestal", p, pedPos, 0f, 1f, 1, "V10_Pedestal");
            var corners = new Transform[5]; var cornerRelics = new GameObject[5];
            string[] relicModels = { "BW10_ToyBoat", "BW_BupBe", "BW10_Ribbon", "BW10_Marble", "BW10_PocketWatch" };
            for (int k = 0; k < 5; k++)
            {
                float a = 2f * Mathf.PI * k / 5f;
                var cp = pedPos + new Vector3(Mathf.Cos(a) * 0.72f, 0.785f, Mathf.Sin(a) * 0.72f);
                var c = new GameObject("Corner_" + k).transform; c.SetParent(ped.transform); c.position = cp; corners[k] = c;
                var r = k == 0 ? PHOr("ship_pinnace", "BW10_ToyBoat", c, cp, a * Mathf.Rad2Deg, 0.0085f, 1f, 0, "CornerRelic_" + k)
                      : k == 4 ? PHOr("vintage_pocket_watch", "BW10_PocketWatch", c, cp, a * Mathf.Rad2Deg, 1.3f, 1f, 0, "CornerRelic_" + k)
                      : Prop(relicModels[k], c, cp, a * Mathf.Rad2Deg, relicModels[k] == "BW10_Marble" ? 2.5f : 1f, 0, "CornerRelic_" + k);
                var gl = new GameObject("Glow").AddComponent<Light>(); gl.transform.SetParent(r.transform, false); gl.transform.localPosition = Vector3.up * 0.15f;
                gl.type = LightType.Point; gl.range = 1.4f; gl.intensity = 1.2f; gl.color = new Color(1f, 0.85f, 0.6f); gl.shadows = LightShadows.None;
                cornerRelics[k] = r;
            }
            var demon = Prop("BW10_Demon", p, hallCenter + new Vector3(0, 0, -4f), 0f, 1f, 0, "Demon_Blackwood");
            var coatMat = PropMat("M_V10_DemonCoat");
            if (coatMat != null) { coatMat.SetColor("_BaseColor", new Color(0.035f, 0.03f, 0.035f)); coatMat.SetFloat("_Smoothness", 0.3f); BlackwoodMaterialUtil.Validate(coatMat); EditorUtility.SetDirty(coatMat); } // lễ phục đen tuyền
            var dl = new GameObject("DemonAura").AddComponent<Light>(); dl.transform.SetParent(demon.transform, false); dl.transform.localPosition = new Vector3(0, 1.9f, -0.6f);
            dl.type = LightType.Point; dl.range = 4f; dl.intensity = 1.6f; dl.color = new Color(0.9f, 0.1f, 0.05f); dl.shadows = LightShadows.None;
            var relic = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "AnDong_Placeholder");
            var lord = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "LordBlackwood_Ghost");
            var trig = new GameObject("RitualV10Trigger"); trig.transform.SetParent(p);
            trig.transform.position = CellarOrigin + new Vector3(-6.5f, -8.8f, -7.4f);
            var tc = trig.AddComponent<BoxCollider>(); tc.isTrigger = true; tc.size = new Vector3(3f, 3f, 1.2f);
            var rv = trig.AddComponent<RitualV10>();
            rv.Configure(demon.transform, relic, lord != null ? lord.gameObject : null, corners, cornerRelics,
                         new Bounds(hallCenter + Vector3.up * 1.5f, new Vector3(10.5f, 3f, 10.5f)),
                         BlackwoodAudioSynth.Load("hk_scream"), BlackwoodAudioSynth.Load("sfx_shatter"), BlackwoodAudioSynth.Load("sfx_scare_whispers"));
            var tmpl = MakeWisp(p, "FinalTemplate", Color.white);
            tmpl.root.SetActive(false);
            rv.SetWispTemplate(tmpl.root);
            // cắt cảnh kết thúc Năm Ngày (xe ở cổng, dấu tay trên kính, đốm sáng bay lên, Bà Peake ở cửa)
            var porchT = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Porch_2");
            var demonEnd = Object.Instantiate(demon, p); demonEnd.name = "Demon_EndTemplate"; demonEnd.SetActive(false);
            p.gameObject.AddComponent<FiveDaysEnding>().Configure(AssetDatabase.LoadAssetAtPath<GameObject>(PropsDir + "/BW_Sedan.fbx"), tmpl.root, demonEnd, porchT,
                BlackwoodAudioSynth.Load("sfx_engine_loop"), BlackwoodAudioSynth.Load("mus_menu_musicbox_loop"), BlackwoodAudioSynth.Load("hk_keys_drag_loop"), BlackwoodAudioSynth.Load("sfx_rumble"));
            // nến đồng quanh Sảnh Tế
            PH("brass_candleholders", p, pedPos + new Vector3(2.6f, 0f, 2.2f), 200f, 1f, 0, "Hall_Candles_A");
            PH("brass_candleholders", p, pedPos + new Vector3(-2.6f, 0f, 2.2f), 160f, 1f, 0, "Hall_Candles_B");
            if (relic != null)
            {
                var at = relic.gameObject.AddComponent<ArtifactTarget>(); at.Configure(rv);
                if (relic.GetComponent<Collider>() == null) { var rc = relic.gameObject.AddComponent<SphereCollider>(); rc.isTrigger = true; rc.radius = 0.6f; }
            }
            // ---- bóng ma Lord / bệ đá cũ thuộc chiến dịch cũ
            classicExtra.Clear();
            if (beda != null) classicExtra.Add(beda.gameObject);
            rep.Add($"Diary last page {pgPos:F1}");
            rep.Add($"FinalNight: chains {chains.Length}, relic {(relic != null ? "ok" : "MISSING")}, lord {(lord != null ? "ok" : "MISSING")}, pedestal {pedPos:F1}");
        }

        internal static readonly List<GameObject> classicExtra = new List<GameObject>();

        // =====================================================================
        // v11: bảy cuộn băng của Julian (nghe đủ 7 + giải trói đủ 5 em → Julian cũng được về)
        static Vector3 swingSpot, swingRight; static float shedYawS;

        static void BuildTapes()
        {
            var p = Group("Julian_Tapes");
            var body = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "XacQuan");
            var shedRot = Quaternion.Euler(0, shedYawS, 0);
            var spots = new Vector3[]
            {
                FloorSpot(haleCamp + new Vector3(0.5f, 0f, -0.55f), new Vector3(0.2f, 0.1f, 0.2f), haleCamp.y, false, 1f),     // 1 trại Nhà Hale
                TopOrFloor(new Vector3(78.0f, GF, 25.4f), GF),                                                                 // 2 tủ chén Phòng Ăn
                FloorSpot(swingSpot + swingRight * 1.3f, new Vector3(0.2f, 0.1f, 0.2f), swingSpot.y, false, 1.5f),             // 3 xích đu mép sương
                shedPos + shedRot * new Vector3(0.9f, 1.13f, 0.95f),                                                           // 4 kho dụng cụ (kệ giữa)
                TopOrFloor(new Vector3(108.9f, F2, 13.2f), F2),                                                                // 5 Thư Viện tầng 2
                FloorSpot(new Vector3(81.8f, 1f, -78.3f), new Vector3(0.2f, 0.1f, 0.2f), 1f, false, 1.2f),                     // 6 hầm Nhà Hale
                body != null ? Snap(body.position + body.right * 0.6f, 1.5f) : CellarOrigin + new Vector3(-9f, -10f, 6f),        // 7 xà lim hầm tế
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var q = spots[i] + Vector3.up * 0.01f;
                Prop("BW_Cassette", p, q, 25f + i * 47f, 1f, 0, "Julian_Tape_" + (i + 1));
                Spot(p, "Tape_" + (i + 1), q + Vector3.up * 0.08f, new Vector3(0.4f, 0.25f, 0.4f)).Add("", StoryClueSpot.Kind.Tape, i, null);
            }
            // máy cassette của Julian cạnh cuộn băng 1, ghế băng gỗ cạnh bậc thềm Nhà Hale, rìu trong kho
            PH("cassette_player", p, spots[0] + new Vector3(0.32f, 0.01f, 0.12f), 200f, 1f, 0, "Julian_CassettePlayer");
            PH("painted_wooden_bench", p, FloorSpot(porch + new Vector3(4.2f, 0f, 1.6f), new Vector3(1.6f, 0.9f, 0.6f), porch.y, false, 2.5f), 180f, 1f, 1, "Hale_PorchBench");
            PH("hatchet", p, shedPos + shedRot * new Vector3(-1.05f, 0.07f, 0.2f), shedYawS + 70f, 1f, 0, "Shed_Hatchet");
            rep.Add($"Tapes: 7 cuộn ({(body != null ? "có" : "WARN thiếu")} thi thể Julian), " + string.Join(" ", spots.Select(v => v.ToString("F0"))));
        }

        // =====================================================================
        // Thế giới: mưa nửa đêm, đèn dọc đường (Rosie giúp), đèn bão, giọng nói
        static void BuildWorldFX()
        {
            var sys = Group("CycleSystems");
            // mưa: hạt rơi quanh camera
            var rainGo = new GameObject("RainFX"); rainGo.transform.SetParent(sys);
            var ps = rainGo.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 1.1f; main.startSpeed = 16f; main.startSize = 0.03f; main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(0.7f, 0.75f, 0.85f, 0.35f);
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(22f, 0.1f, 22f); sh.rotation = new Vector3(90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = new ParticleSystem.MinMaxCurve(-4f);
            var col = ps.collision; col.enabled = true; col.type = ParticleSystemCollisionType.World; col.lifetimeLoss = 1f; col.quality = ParticleSystemCollisionQuality.Low;
            var pr = rainGo.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.lengthScale = 3f; pr.velocityScale = 0.02f;
            var rainMat = Flat("M_CH_Rain", new Color(0.75f, 0.8f, 0.9f, 0.3f), 0.9f);
            var unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (unlit != null) { rainMat.shader = unlit; rainMat.SetColor("_BaseColor", new Color(0.75f, 0.8f, 0.9f, 0.3f)); rainMat.SetFloat("_Surface", 1f); }
            pr.sharedMaterial = rainMat;
            // đèn đường giữa dinh thự và Nhà Hale (Rosie thắp sau khi được hóa giải): cột gỗ + tay đòn treo đèn lồng, tay đòn chìa về phía lối đi
            var lamps = new List<Light>();
            var a = new Vector3(80.7f, Ground, 5.5f); var bpt = porch;
            var wood = PropMat("M_WoodDark") ?? Flat("M_CH_OldWood", new Color(0.27f, 0.19f, 0.12f), 0.2f);
            var dir = (bpt - a); dir.y = 0f; dir.Normalize();
            var side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < 5; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                var q = Vector3.Lerp(a, bpt, (i + 0.5f) / 5f) + side * 2.6f * s;
                q.y = Ground; // mặt đất ngoài trời (không bám lên bậc nền nhà)
                var toPath = -side * s;
                var post = new GameObject("PathLamp_" + i).transform; post.SetParent(sys, false);
                post.SetPositionAndRotation(q, Quaternion.LookRotation(toPath, Vector3.up));
                const float H = 2.5f, Arm = 0.6f;
                BoxW(post, "Post", q + Vector3.up * (H * 0.5f), new Vector3(0.13f, H, 0.13f), wood, true).rotation = post.rotation;
                BoxW(post, "Foot", q + Vector3.up * 0.12f, new Vector3(0.26f, 0.24f, 0.26f), wood, false).rotation = post.rotation;
                BoxW(post, "Arm", q + Vector3.up * (H - 0.12f) + toPath * (Arm * 0.5f), new Vector3(0.08f, 0.08f, Arm + 0.06f), wood, false).rotation = post.rotation;
                BoxW(post, "Brace", q + Vector3.up * (H - 0.36f) + toPath * 0.19f, new Vector3(0.05f, 0.05f, 0.54f), wood, false).rotation = post.rotation * Quaternion.Euler(-45f, 0f, 0f);
                var hook = q + Vector3.up * (H - 0.16f) + toPath * (Arm - 0.06f);
                var lan = PHOr("wooden_lantern_01", "BW10_BrokenLantern", post, hook + Vector3.down * 0.5f, i * 37f, 0.85f, 1f, 0, "Lantern");
                var lightAt = lan != null ? hook + Vector3.down * 0.3f : q + Vector3.up * 2.2f;
                var L = new GameObject("PathLampLight_" + i).AddComponent<Light>(); L.transform.SetParent(sys); L.transform.position = lightAt;
                L.type = LightType.Point; L.range = 9f; L.intensity = 0f; L.color = new Color(1f, 0.62f, 0.32f); L.shadows = LightShadows.None; L.enabled = false;
                lamps.Add(L);
            }
            sys.gameObject.AddComponent<CycleWorldFX>().Configure(ps, lamps.ToArray(), ashLanternLight);
            pathLamps = lamps;
            // đèn bão (theo camera người chơi, chỉ trong tầng hầm)
            var lampGo = new GameObject("StormLanternLight"); lampGo.transform.SetParent(sys);
            var ll = lampGo.AddComponent<Light>(); ll.type = LightType.Point; ll.range = 8f; ll.intensity = 1.6f; ll.color = new Color(1f, 0.72f, 0.4f); ll.shadows = LightShadows.Soft; ll.enabled = false;
            var zone = UnderZone();
            sys.gameObject.AddComponent<StormLanternLight>().Configure(zone, ll);
            // giọng các em + con quỷ (ElevenLabs, nếu có)
            var entries = VoiceEntries();
            sys.gameObject.AddComponent<ChildVoice>().Configure(entries.ToArray());
            sys.gameObject.AddComponent<PeakeVoice>();
            rep.Add($"voices {entries.Count}/48, lamps {lamps.Count}");
        }

        static List<ChildVoice.Entry> VoiceEntries()
        {
            var entries = new List<ChildVoice.Entry>();
            foreach (var k in new[] { "ollie", "annie", "rosie", "toby", "henry" })
                for (int i = 0; i < 5; i++) AddVoice(entries, $"kid_{k}_{i}");
            for (int i = 0; i < 8; i++) AddVoice(entries, $"demon_{i}");
            for (int i = 0; i < 7; i++) AddVoice(entries, $"julian_tape_{i}");
            for (int i = 0; i < 8; i++) AddVoice(entries, $"peake_{i}");
            return entries;
        }

        /// <summary>Gắn lại giọng (ElevenLabs) cho ChildVoice trong scene đang mở rồi lưu — dùng sau khi nhập thêm file giọng, khỏi dựng lại cả BW_Main.</summary>
        [MenuItem("Blackwood/Build/Refresh Voices (Five Days)")]
        public static void RefreshVoicesMenu() => Debug.Log(RefreshVoices());

        public static string RefreshVoices()
        {
            if (EditorApplication.isPlaying) return "Đang Play — dừng trước";
            var cv = Object.FindFirstObjectByType<ChildVoice>(FindObjectsInactive.Include);
            if (cv == null) return "Không thấy ChildVoice";
            var e = VoiceEntries();
            cv.Configure(e.ToArray());
            if (cv.GetComponent<PeakeVoice>() == null) cv.gameObject.AddComponent<PeakeVoice>();
            // Giọng Lord Blackwood của chiến dịch cũ (như converter): câu 1–4 + bản Alex 2a–4a
            var ritual = Object.FindFirstObjectByType<Blackwood.Sequences.RitualSequence>(FindObjectsInactive.Include);
            if (ritual != null)
            {
                AudioClip[] V(string lang) => new[] { "1", "2", "3", "4", "2a", "3a", "4a" }
                    .Select(k => BlackwoodAudioSynth.Load("lord_" + k + "_" + lang) ?? (lang == "en" && k == "4a" ? BlackwoodAudioSynth.Load("lord_4_en") : null)).ToArray();
                ritual.ConfigureVoice(V("vi"), V("en"));
                EditorUtility.SetDirty(ritual);
            }
            EditorUtility.SetDirty(cv);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cv.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cv.gameObject.scene);
            return $"Voices: {e.Count}/48 ({string.Join(", ", e.Select(x => x.name + (x.vi != null ? "·vi" : "") + (x.en != null ? "·en" : "")))})";
        }

        static void AddVoice(List<ChildVoice.Entry> list, string name)
        {
            var vi = BlackwoodAudioSynth.Load(name + "_vi"); var en = BlackwoodAudioSynth.Load(name + "_en");
            if (vi != null || en != null) list.Add(new ChildVoice.Entry { name = name, vi = vi, en = en });
        }

        // =====================================================================
        // Hai con quái (v11)
        static readonly List<Vector3> peakeGF = new List<Vector3>(), peakeF2 = new List<Vector3>(), peakeUnder = new List<Vector3>(), demonRoute = new List<Vector3>();
        static Transform kidsRoom;
        static List<Light> pathLamps;
        static ChildZone rosieZone;

        /// <summary>Bà Peake (BW_Housekeeper có sẵn): lãnh thổ hai tầng dinh thự + khu ngầm dưới Nhà Hale, điểm tuần tra cả ba khu.</summary>
        static void BuildPeake(Transform g, FiveDaysDirector dir)
        {
            var root = new GameObject("Peake_FiveDaysWaypoints").transform; root.SetParent(g);
            var list = new List<Transform>();
            void AddPts(IEnumerable<Vector3> pts, string tag)
            {
                foreach (var q in pts)
                {
                    if (!NavMesh.SamplePosition(q, out var h, 2.5f, NavMesh.AllAreas)) continue;
                    var t = new GameObject($"PK_{tag}_{list.Count:00}").transform; t.SetParent(root); t.position = h.position; list.Add(t);
                }
            }
            // xen kẽ: trệt → lầu → trệt → hầm… để bà không ở mãi một tầng
            AddPts(peakeGF.Take(4), "GF"); AddPts(peakeF2.Take(4), "F2"); AddPts(peakeUnder.Take(4), "UG");
            AddPts(peakeGF.Skip(4), "GF"); AddPts(peakeF2.Skip(4), "F2"); AddPts(peakeUnder.Skip(4), "UG");
            var under = UnderZone();
            var zone = new ChildZone { include = new[] { Mansion, under.include[0] } };
            var play = new Bounds(new Vector3(75f, 10f, -27.5f), new Vector3(150f, 60f, 165f));
            FiveDaysDirector.SetMonsters(dir, zone, list.ToArray(), kidsRoom, play);
            EditorUtility.SetDirty(dir);
            var hk = Object.FindFirstObjectByType<HousekeeperAI>(FindObjectsInactive.Include);
            rep.Add($"Peake: {list.Count} điểm tuần tra (trệt {peakeGF.Count}, lầu {peakeF2.Count}, hầm {peakeUnder.Count}){(hk == null ? " — WARN thiếu BW_Housekeeper" : "")}");
        }

        /// <summary>Con quỷ Blackwood ngoài trời: model BW10_Demon, NavMeshAgent, DemonAI; tránh nhà, tránh đèn Rosie, trốn được trong kho dụng cụ.</summary>
        static void BuildDemon(Transform g)
        {
            var cfgPath = "Assets/BlackwoodManor/Data/Configs/BW_DemonConfig.asset";
            var cfg = BlackwoodDataBuilder.LoadOrCreate<DemonConfig>(cfgPath);
            EditorUtility.SetDirty(cfg);
            var root = new GameObject("BW_Demon_Outdoor"); root.transform.SetParent(g);
            var start = demonRoute.Count > 0 ? demonRoute[0] : new Vector3(60f, Ground, 2f);
            root.transform.position = NavPoint(start, 4f);
            var visual = new GameObject("VisualRoot").transform; visual.SetParent(root.transform, false);
            var body = Prop("BW10_Demon", visual, root.transform.position, 0f, 1f, 0, "Demon_Body");
            var coat = PropMat("M_V10_DemonCoat");
            if (coat != null) { coat.SetColor("_BaseColor", new Color(0.035f, 0.03f, 0.035f)); coat.SetFloat("_Smoothness", 0.3f); BlackwoodMaterialUtil.Validate(coat); EditorUtility.SetDirty(coat); }
            float h = 2.6f;
            var rs = body.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); h = bb.size.y; }
            var head = new GameObject("Head").transform; head.SetParent(visual, false); head.localPosition = new Vector3(0f, h * 0.92f, 0.08f);
            var auraGo = new GameObject("DemonAura"); auraGo.transform.SetParent(visual, false); auraGo.transform.localPosition = new Vector3(0f, h * 0.8f, -0.6f); // sau lưng: thân tối, viền đỏ
            var aura = auraGo.AddComponent<Light>(); aura.type = LightType.Point; aura.range = 4.5f; aura.intensity = 0.9f; aura.color = new Color(0.85f, 0.1f, 0.05f); aura.shadows = LightShadows.None;
            var agent = root.AddComponent<NavMeshAgent>(); agent.radius = 0.4f; agent.height = h; agent.angularSpeed = 240f; agent.acceleration = 6f; agent.stoppingDistance = 0.6f;
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var cap = root.AddComponent<CapsuleCollider>(); cap.isTrigger = true; cap.center = new Vector3(0, h * 0.5f, 0); cap.height = h; cap.radius = 0.45f;
            var loop = Src(root.transform, "ColdBreath", true, BlackwoodAudioSynth.Load("sfx_demon_breath_loop") ?? BlackwoodAudioSynth.Load("ghost_breath_loop"), 20f); loop.transform.localPosition = new Vector3(0, h * 0.9f, 0);
            var voice = Src(root.transform, "Voice", false, null, 35f);
            var wpRoot = new GameObject("Demon_Route").transform; wpRoot.SetParent(g);
            var wps = new List<Transform>();
            foreach (var q in demonRoute) { var t = new GameObject("DR_" + wps.Count.ToString("00")).transform; t.SetParent(wpRoot); t.position = NavPoint(q, 4f); wps.Add(t); }
            // khối nhà nó không vào: dinh thự, Nhà Hale (dưới y 8 là khu ngầm — DemonAI tự loại)
            var indoorBoxes = new[] { new Bounds(Mansion.center, Mansion.size + new Vector3(1f, 6f, 1f)), new Bounds(hale.center, hale.size + new Vector3(0.6f, 6f, 0.6f)) };
            // chỗ trốn: trong kho dụng cụ
            var hideBoxes = new[] { new Bounds(shedPos + Vector3.up * 1.2f, new Vector3(3.0f, 2.4f, 2.2f)) };
            var ai = root.AddComponent<DemonAI>();
            ai.Configure(cfg, wps.ToArray(), visual, head, indoorBoxes, hideBoxes, aura, loop, voice,
                         BlackwoodAudioSynth.Load("sfx_twig_snap") ?? BlackwoodAudioSynth.Load("sfx_scare_creak"), BlackwoodAudioSynth.Load("hk_scream"), BlackwoodAudioSynth.Load("sfx_stinger_detect"));
            if (pathLamps != null) ai.SetLamps(pathLamps);
            EditorUtility.SetDirty(ai);
            rep.Add($"Demon: {wps.Count} điểm tuần tra, cao {h:F1} m");
        }

        /// <summary>Nội dung chỉ thuộc chiến dịch cũ (tắt khi chơi Năm Ngày): đồ trong BW_Content trừ nhãn phòng và két sắt, điểm lưu, chữ ẩn.</summary>
        public static GameObject[] ClassicOnly()
        {
            var list = new List<GameObject>(classicExtra.Where(x => x != null));
            var content = GameObject.Find("BW_Content");
            if (content != null)
                foreach (Transform t in content.transform)
                    if (t.name.StartsWith("Relic_") || t.name == "PhongTho_BanTho" || t.name == "Pickup_QuanBackpack" || t.name.StartsWith("Pickup_Tape")) list.Add(t.gameObject);
            var inside = GameObject.Find("SafeContents");
            if (inside != null) foreach (var pk in inside.GetComponentsInChildren<Blackwood.Interaction.Pickup>(true)) list.Add(pk.gameObject);
            foreach (var n in new[] { "BW_Checkpoints", "BW_HiddenInk" }) { var go = GameObject.Find(n); if (go != null) list.Add(go); }
            return list.Distinct().ToArray();
        }
    }
}
