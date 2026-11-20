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
    /// Dựng năm hồn ma trẻ con của chế độ Năm Ngày (kịch bản v10) cùng toàn bộ đạo cụ, manh mối, món khắc chế, kỷ vật, vật nguyện vọng,
    /// lối tắt của Toby, cửa 5 dấu ấn + xích nắp hầm, Sảnh Tế với con quỷ (đêm cuối), trại Julian ở Nhà Hale, kho dụng cụ, giếng,
    /// xích đu, trạm gác, đèn đường, mưa. Lưới các em: Tools/Blender/child_body.py → BW_Child_&lt;Tên&gt;.fbx (thiếu thì tạm dùng
    /// thân civilian_girl phủ vật liệu ma). Đạo cụ: Tools/Blender/v10_props.py → BW10_*.fbx.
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
            var g = new GameObject("BW_Children").transform;
            g.SetParent(root);
            props = new GameObject("BW_FiveDaysWorld").transform;
            props.SetParent(root);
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
            BuildWorldFX();
            var dir = Object.FindFirstObjectByType<FiveDaysDirector>(FindObjectsInactive.Include);
            if (dir != null)
            {
                var classic = ClassicOnly();
                FiveDaysDirector.SetClassicOnly(dir, classic, new[] { props.gameObject });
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

        struct Body { public GameObject root; public Transform visual, head; public Animator anim; }

        /// <summary>Dựng thân em trên khung xương civilian_girl (lưới TRELLIS.2 nếu có, không thì thân gốc phủ vật liệu ma).</summary>
        static Body MakeBody(Transform parent, string name, Color tint, float smooth, float scale)
        {
            string fbxPath = Copy("BW_Child_" + name + ".fbx", ModelDir);
            string texPath = Copy("T_CH_" + name + "_A.png", TexDir);
            BlackwoodDataBuilder.EnsureFolder(MatDir);
            var b = new Body { root = new GameObject("BW_Child_" + name) };
            b.root.transform.SetParent(parent);
            b.visual = new GameObject("VisualRoot").transform; b.visual.SetParent(b.root.transform, false);
            var girl = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/civilian_girl/Prefabs/civilian_girl.prefab"), b.visual);
            girl.name = "Body_" + name;
            PrefabUtility.UnpackPrefabInstance(girl, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            girl.transform.localPosition = Vector3.zero; girl.transform.localRotation = Quaternion.identity; girl.transform.localScale = Vector3.one;
            foreach (var mb in girl.GetComponentsInChildren<MonoBehaviour>(true)) if (mb == null || !(mb is Animator)) Object.DestroyImmediate(mb);
            foreach (var c in girl.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var bone = new Dictionary<string, Transform>();
            foreach (var t in girl.GetComponentsInChildren<Transform>(true)) if (!bone.ContainsKey(t.name)) bone[t.name] = t;
            Transform pelvis = bone.TryGetValue("pelvis", out var pv) ? pv : girl.transform;

            if (fbxPath != null)
            {
                foreach (var r in girl.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r.gameObject);
                var imp = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
                imp.animationType = ModelImporterAnimationType.Generic; imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.isReadable = true;
                imp.importBlendShapes = false; imp.importNormals = ModelImporterNormals.Import; imp.SaveAndReimport();
                Texture2D tex = null;
                if (texPath != null)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                    ti.sRGBTexture = true; ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 4;
                    ti.SaveAndReimport(); tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                }
                var mat = Mat(MatDir + "/M_CH_" + name + ".mat", tex, tint, smooth);
                // Gắn lưới từ FBX vào xương của bản civilian_girl (bindpose = khung xương trong FBX, cùng hệ gốc)
                var inst = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath));
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); inst.transform.localScale = Vector3.one;
                try
                {
                    foreach (var src in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        var sm = src.sharedMesh; var sb = src.bones; var sbind = sm.bindposes;
                        if (sb.Length == 0) continue;
                        var instInv = inst.transform.worldToLocalMatrix;
                        Matrix4x4 Ld = instInv * sb[0].localToWorldMatrix * sbind[0];
                        var nb = new Transform[sb.Length]; var nbind = new Matrix4x4[sb.Length]; int missing = 0;
                        for (int i = 0; i < sb.Length; i++)
                        {
                            if (sb[i] == null || !bone.TryGetValue(sb[i].name, out var ob)) { missing++; ob = pelvis; }
                            nb[i] = ob;
                            nbind[i] = (sb[i] != null ? instInv * sb[i].localToWorldMatrix : Matrix4x4.identity).inverse * Ld;
                        }
                        var mesh = Object.Instantiate(sm); mesh.name = "CH_" + name; mesh.bindposes = nbind; mesh.RecalculateBounds();
                        string mp = ModelDir + "/CH_" + name + ".asset";
                        AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh, mp);
                        var go = new GameObject("CH_" + name); go.transform.SetParent(girl.transform, false);
                        var smr = go.AddComponent<SkinnedMeshRenderer>();
                        smr.sharedMesh = mesh; smr.bones = nb; smr.rootBone = pelvis; smr.sharedMaterial = mat;
                        smr.updateWhenOffscreen = false; smr.localBounds = new Bounds(Vector3.zero, new Vector3(3f, 3f, 3f)); smr.quality = SkinQuality.Bone4;
                        rep.Add($"{name} {mesh.vertexCount}v" + (missing > 0 ? $" (thiếu {missing} xương)" : ""));
                    }
                }
                finally { Object.DestroyImmediate(inst); }
            }
            else
            {
                // Chưa có lưới riêng: thân civilian_girl phủ vật liệu ma theo màu của em (tạm, đợi TRELLIS.2)
                int k = 0;
                foreach (var r in girl.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        string mp = MatDir + $"/M_CH_{name}_Temp{k++}.mat";
                        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
                        if (m == null) { m = new Material(mats[i]); AssetDatabase.CreateAsset(m, mp); } else m.CopyPropertiesFromMaterial(mats[i]);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint * 0.85f);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                        BlackwoodMaterialUtil.Validate(m); EditorUtility.SetDirty(m);
                        mats[i] = m;
                    }
                    r.sharedMaterials = mats;
                }
                rep.Add($"WARN {name}: chưa có BW_Child_{name}.fbx — tạm dùng thân civilian_girl");
            }
            girl.transform.localScale = Vector3.one * scale;
            b.anim = girl.GetComponent<Animator>() ?? girl.AddComponent<Animator>();
            b.anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/BlackwoodManor/Animation/BW_Housekeeper.controller");
            b.anim.applyRootMotion = false; b.anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            b.head = bone.TryGetValue("head", out var hd) ? hd : girl.transform;
            return b;
        }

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

        /// <summary>Hồn ma săn trên NavMesh (Ollie, Rosie, Toby, Henry).</summary>
        static ChildGhostAI Hunter(Transform parent, string key, string name, Color tint, ChildGhostConfig cfg, ChildZone zone, Vector3[] wpRaw, int areaMask, Transform porchPt,
                                   AudioClip loop, AudioClip sob)
        {
            var b = MakeBody(parent, name, tint, 0.72f, cfg.bodyScale);
            var agent = b.root.AddComponent<NavMeshAgent>();
            agent.radius = 0.25f; agent.height = 1.3f; agent.baseOffset = 0f; agent.angularSpeed = 360f; agent.acceleration = 12f;
            b.root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var cap = b.root.AddComponent<CapsuleCollider>(); cap.isTrigger = true; cap.center = new Vector3(0f, 0.65f, 0f); cap.height = 1.3f; cap.radius = 0.32f;
            var loopSrc = Src(b.root.transform, "Loop", true, loop ?? BlackwoodAudioSynth.Load("sfx_scare_whispers"));
            var voiceSrc = Src(b.root.transform, "Voice", false);
            var wps = Waypoints(parent, name, wpRaw, areaMask);
            b.root.transform.position = wps.Length > 0 ? wps[0].position : wpRaw[0];
            var ai = b.root.AddComponent<ChildGhostAI>();
            ai.Configure(key, cfg, wps, b.anim, b.head, b.visual, zone, porchPt, loopSrc, voiceSrc,
                         BlackwoodAudioSynth.Load("sfx_jumpscare"), sob ?? BlackwoodAudioSynth.Load("sfx_radio_cry_loop"));
            EditorUtility.SetDirty(ai);
            rep.Add($"{name}: {wps.Length} waypoints");
            return ai;
        }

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
            var cfg = Config("Ollie", null, c => { c.navRule = ChildGhostConfig.NavRule.GroundFloorOnly; c.counterEffect = ChildGhostConfig.CounterEffect.Stun; c.resolveWhere = ChildGhostConfig.ResolveWhere.AtGhost; c.counterConsumes = ""; c.resolveNeedsRain = false; c.wishGivenOnResolve = false; c.rushOnChime = false; });
            var zone = new ChildZone { include = new[] { new Bounds(new Vector3(87f, 12f, 17.6f), new Vector3(50f, 5f, 26.8f)) } };
            var wps = new[] { new Vector3(72.7f, GF, 21.5f), new Vector3(76.5f, GF, 25f), new Vector3(72.7f, GF, 15.5f), new Vector3(72.7f, GF, 10.5f),
                              new Vector3(80f, GF, 12f), new Vector3(86.7f, GF, 17.5f), new Vector3(86.7f, GF, 11f), new Vector3(96f, GF, 12f) };
            Hunter(g, "ollie", "Ollie", new Color(0.86f, 0.9f, 1f), cfg, zone, wps, NoFloor2, porchPt, null, null);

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
            var boat = Prop("BW10_ToyBoat", tank.transform, tankPos + new Vector3(-0.42f, 0.625f, -0.08f), 25f, 1f, 0, "Ollie_Boat");
            Spot(tank.transform, "Relic_Boat", boat.transform.position + Vector3.up * 0.1f, new Vector3(0.5f, 0.35f, 0.42f)).Add("ollie", StoryClueSpot.Kind.Relic, 0, boat);
            var shellOnRim = Prop("BW10_SeaShell", tank.transform, tankPos + new Vector3(0.62f, 0.93f, -0.4f), 40f, 1f, 0, "Delivered_Shell");
            Spot(tank.transform, "Clue_Scratches", lid.transform.position + Vector3.up * 0.08f, new Vector3(0.95f, 0.3f, 0.95f))
                .Add("henry", StoryClueSpot.Kind.WishDeliver, 0, shellOnRim)   // vỏ ốc của Henry cho Ollie
                .Add("ollie", StoryClueSpot.Kind.Clue, 1, null);
            // ---- nhật ký trang 18/12 (Nhà Bếp, trên bàn)
            var diaryPos = TopOf(new Vector3(70.2f, GF + 3f, 22.3f), GF + 0.8f);
            Prop("BW_Vademecum", p, diaryPos, 17f, 1f, 0, "Ollie_Diary");
            Spot(p, "Clue_Diary_1812", diaryPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f)).Add("ollie", StoryClueSpot.Kind.Clue, 0, null);
            // ---- va li + túi đất mộ mẹ (Tiền Sảnh, cạnh tủ áo khoác)
            var casePos = FloorSpot(new Vector3(91.5f, GF, 7.9f), new Vector3(0.7f, 0.5f, 0.3f), GF);
            Prop("BW10_Suitcase", p, casePos, 90f, 1f, 1, "Ollie_Suitcase");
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
            rep.Add($"Ollie: tank {tankPos:F1}, diary {diaryPos:F1}, suitcase {casePos:F1}, ledger {ledgerPos:F1} ({(inside != null ? "trong két" : "cạnh két")}), drawing {drawPos:F1}");
        }

        // =====================================================================
        // Annie (Mộc) — mép sương và màn sương
        static void BuildAnnie(Transform g, Transform porchPt)
        {
            var b = MakeBody(g, "Annie", new Color(0.92f, 0.95f, 1f), 0.6f, 0.56f);
            var col = b.root.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 4f; col.center = new Vector3(0, 0.8f, 0);
            var voice = Src(b.root.transform, "Voice", false, null, 30f);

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
            game.Configure("annie", b.visual, b.anim, gatePt, oak, voice, BlackwoodAudioSynth.Load("ghost_scare_01"), BlackwoodAudioSynth.Load("sfx_jumpscare"));
            game.SetPorch(porchPt);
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
            var cfg = Config("Rosie", c => { c.sightLit = 30f; c.sightDark = 7f; c.patrolSpeed = 1.1f; c.huntSpeed = 3.2f; c.counterStun = 25f; c.rainSpeedFactor = 0.75f; },
                c => { c.navRule = ChildGhostConfig.NavRule.Anywhere; c.counterEffect = ChildGhostConfig.CounterEffect.Vanish; c.resolveWhere = ChildGhostConfig.ResolveWhere.AtSpot; c.counterConsumes = CycleInventory.BottleFull; c.resolveNeedsRain = true; c.wishGivenOnResolve = false; c.rushOnChime = false; });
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
            var wps = new[] { wellPos + Vector3.right * 3f, new Vector3(60f, Ground, 2f), new Vector3(115f, Ground, 2f), gate + (Mansion.center - gate).normalized * 4f,
                              new Vector3(hale.max.x + 4f, Ground, hale.center.z), ashPos + Vector3.forward * 3f, new Vector3(hale.min.x - 3f, Ground, hale.center.z), shedPos + Vector3.forward * 3f,
                              (porch + wellPos) * 0.5f };
            Hunter(g, "rosie", "Rosie", new Color(1f, 0.82f, 0.7f), cfg, zone, wps, NoFloor2, porchPt, BlackwoodAudioSynth.Load("hk_burn_hiss_loop"), null);

            var p = Group("Props_Rosie");
            // ---- giếng giữa sân + thùng chai
            Prop("BW10_Well", p, wellPos, 20f, 1f, 0, "Rosie_Well");
            var wc = new GameObject("Col_Well"); wc.transform.SetParent(p); wc.transform.position = wellPos + Vector3.up * 0.44f;
            var cc = wc.AddComponent<CapsuleCollider>(); cc.radius = 0.64f; cc.height = 0.9f;
            Spot(p, "Well_Fill", wellPos + Vector3.up * 1.0f, new Vector3(1.0f, 0.4f, 1.0f)).Add("rosie", StoryClueSpot.Kind.Well, 0, null);
            Spot(p, "Clue_WellDrawing", wellPos + new Vector3(0f, 0.45f, -0.7f), new Vector3(0.7f, 0.6f, 0.2f)).Add("rosie", StoryClueSpot.Kind.Clue, 2, null);
            BoxW(p, "WellDrawing", wellPos + new Vector3(0f, 0.45f, -0.625f), new Vector3(0.4f, 0.3f, 0.004f), Flat("M_CH_Charcoal", new Color(0.05f, 0.05f, 0.05f), 0.1f), false);
            var cratePos = FloorSpot(wellPos + new Vector3(1.4f, 0, 0.8f), new Vector3(0.7f, 0.4f, 0.5f), Ground);
            Prop("BW10_BottleCrate", p, cratePos, 15f, 1f, 1, "Rosie_BottleCrate");
            BottleSpot(p, "Bottle_1", cratePos + new Vector3(0f, 0.02f, 0f));
            BottleSpot(p, "Bottle_2", FloorSpot(new Vector3(70f, Ground, 3.5f), new Vector3(0.2f, 0.3f, 0.2f), Ground, false, 3f));
            // ---- kho dụng cụ (xà beng, can dầu, chăn len, trang nhật ký 20/12)
            float shedYaw = Quaternion.LookRotation(new Vector3(wellPos.x - shedPos.x, 0, wellPos.z - shedPos.z)).eulerAngles.y + 180f;
            var shed = Prop("BW10_ToolShed", p, shedPos, shedYaw, 1f, 0, "ToolShed");
            var rot = Quaternion.Euler(0, shedYaw, 0);
            Vector3 S(float x, float y, float z) => shedPos + rot * new Vector3(x, y, z);
            Blocker(shed.transform, "Col_Back", S(0, 1.3f, 1.2f), new Vector3(3.2f, 2.6f, 0.1f), shedYaw);
            Blocker(shed.transform, "Col_L", S(-1.6f, 1.3f, 0), new Vector3(0.1f, 2.6f, 2.4f), shedYaw);
            Blocker(shed.transform, "Col_R", S(1.6f, 1.3f, 0), new Vector3(0.1f, 2.6f, 2.4f), shedYaw);
            Blocker(shed.transform, "Col_FrontL", S(-1.15f, 1.3f, -1.2f), new Vector3(0.9f, 2.6f, 0.1f), shedYaw);
            Blocker(shed.transform, "Col_FrontR", S(1.15f, 1.3f, -1.2f), new Vector3(0.9f, 2.6f, 0.1f), shedYaw);
            var crow = Prop("BW_XaBeng", p, S(-1.0f, 0.55f, 0.95f), shedYaw, 1f, 0, "Shed_Crowbar");
            Spot(p, "Item_Crowbar", S(-1.0f, 0.62f, 0.95f), new Vector3(0.7f, 0.3f, 0.4f)).Add("", StoryClueSpot.Kind.Item, 0, crow, CycleInventory.Crowbar);
            var oil = Prop("BW10_OilCan", p, S(0.6f, 0.06f, 0.9f), shedYaw, 1f, 0, "Shed_OilCan");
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
            var lantern = Prop("BW10_BrokenLantern", p, lanternPos, 160f, 1f, 0, "Rosie_Lantern");
            var ribbonTied = Prop("BW10_Ribbon", lantern.transform, lanternPos + Vector3.up * 0.27f, 0f, 0.6f, 0, "Ribbon_Tied");
            var wreathOn = Prop("BW10_Wreath", lantern.transform, lanternPos + Vector3.up * 0.04f, 0f, 0.9f, 0, "Delivered_Wreath");
            Spot(p, "Spot_Lantern", lanternPos + Vector3.up * 0.18f, new Vector3(0.6f, 0.45f, 0.6f))
                .Add("rosie", StoryClueSpot.Kind.ResolveAt, 0, ribbonTied)       // tạt nước lúc mưa rồi buộc ruy băng
                .Add("annie", StoryClueSpot.Kind.WishDeliver, 0, wreathOn)        // vòng hoa của Annie cho Rosie
                .Add("rosie", StoryClueSpot.Kind.Clue, 3, null);
            ashLanternLight = new GameObject("AshLanternGlow").AddComponent<Light>();
            ashLanternLight.transform.SetParent(lantern.transform, false); ashLanternLight.transform.localPosition = Vector3.up * 0.12f;
            ashLanternLight.type = LightType.Point; ashLanternLight.range = 3f; ashLanternLight.intensity = 0.5f; ashLanternLight.color = new Color(1f, 0.5f, 0.2f); ashLanternLight.shadows = LightShadows.None;
            rep.Add($"Rosie: well {wellPos:F1}, shed {shedPos:F1} yaw {shedYaw:F0}, ash {ashPos:F1}");
        }

        static void BottleSpot(Transform p, string name, Vector3 pos)
        {
            var b = Prop("BW10_Bottle", p, pos, 0f, 1f, 0, name);
            Spot(p, "Item_" + name, pos + Vector3.up * 0.13f, new Vector3(0.3f, 0.32f, 0.3f)).Add("", StoryClueSpot.Kind.Item, 0, b, CycleInventory.BottleEmpty);
        }

        // =====================================================================
        // Toby (Thổ) — tầng hầm (hầm Nhà Hale + Đường Hầm Thợ Xây)
        static Transform tobyExit;

        static void BuildToby(Transform g, Transform porchPt)
        {
            var cfg = Config("Toby", c => { c.sightDark = 6f; c.sightLit = 10f; c.hearWalkRange = 6f; c.hearRunRange = 14f; c.patrolSpeed = 0.9f; c.huntSpeed = 3.0f; c.counterStun = 20f; c.resolveDelay = 12f; c.bodyScale = 0.6f; },
                c => { c.navRule = ChildGhostConfig.NavRule.Anywhere; c.counterEffect = ChildGhostConfig.CounterEffect.Stun; c.resolveWhere = ChildGhostConfig.ResolveWhere.AtGhost; c.counterConsumes = ""; c.resolveNeedsRain = false; c.wishGivenOnResolve = false; c.rushOnChime = false; });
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
            Hunter(g, "toby", "Toby", new Color(0.85f, 0.75f, 0.62f), cfg, zone, wps, NavMesh.AllAreas, porchPt, BlackwoodAudioSynth.Load("sfx_scratch_loop"), null);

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
            var cfg = Config("Henry", c => { c.bodyScale = 0.78f; c.patrolSpeed = 1.0f; c.huntSpeed = 3.4f; c.counterStun = 30f; c.hearWalkRange = 5f; },
                c => { c.navRule = ChildGhostConfig.NavRule.Floor2Only; c.counterEffect = ChildGhostConfig.CounterEffect.Stun; c.resolveWhere = ChildGhostConfig.ResolveWhere.AtGhost; c.counterConsumes = ""; c.resolveNeedsRain = false; c.wishGivenOnResolve = true; c.rushOnChime = true; });
            var zone = new ChildZone { include = new[] { new Bounds(new Vector3(88.7f, 19.5f, 17.5f), new Vector3(44.5f, 4f, 20.6f)) } };
            var wps = new[] { new Vector3(80.7f, F2, 25.5f), new Vector3(100.7f, F2, 25.5f), new Vector3(100.7f, F2, 9.5f), new Vector3(80.7f, F2, 9.5f),
                              new Vector3(72.7f, F2, 23.5f), new Vector3(72.7f, F2, 11.5f), new Vector3(108.7f, F2, 17.5f), new Vector3(106.7f, F2, 9.5f) };
            Hunter(g, "henry", "Henry", new Color(0.9f, 0.9f, 0.95f), cfg, zone, wps, OnlyFloor2, porchPt, BlackwoodAudioSynth.Load("ghost_breath_loop"), null);

            var p = Group("Props_Henry");
            // ---- đồng hồ lớn ở hành lang tầng 2 (cạnh bắc, quay mặt vào giếng trời)
            clockPos = FloorSpot(new Vector3(90.7f, F2, 26.85f), new Vector3(0.65f, 2.3f, 0.5f), F2, false, 3f);
            var clock = Prop("BW10_GrandClock", p, clockPos, 180f, 1f, 1, "GrandClock");
            var tick = Src(clock.transform, "Tick", true, BlackwoodAudioSynth.Load("sfx_clock_tick"), 14f); tick.volume = 0.5f;
            var bell = Src(clock.transform, "Chime", false, BlackwoodAudioSynth.Load("sfx_clock_chime") ?? BlackwoodAudioSynth.Load("sfx_stinger_detect"), 60f);
            bell.transform.localPosition = new Vector3(0, 2.1f, 0);
            clock.AddComponent<GrandClockChime>().Configure(null, tick, bell);
            var fwd = Quaternion.Euler(0, 180f, 0) * Vector3.forward;
            var watch = Prop("BW10_PocketWatch", p, clockPos + Vector3.up * 1.0f + fwd * 0.24f, 180f, 1f, 0, "Henry_Watch");
            watch.transform.rotation = Quaternion.Euler(-80f, 180f, 0f);
            Spot(p, "Relic_Watch", clockPos + Vector3.up * 1.0f + fwd * 0.3f, new Vector3(0.5f, 0.45f, 0.3f)).Add("henry", StoryClueSpot.Kind.Relic, 0, watch);
            Prop("BW10_Gears", p, clockPos + Vector3.up * 0.55f + fwd * 0.1f, 180f, 1f, 0, "Henry_Gears");
            Spot(p, "Clue_Gears", clockPos + Vector3.up * 0.55f + fwd * 0.3f, new Vector3(0.5f, 0.5f, 0.3f)).Add("henry", StoryClueSpot.Kind.Clue, 1, null);
            var mapAtClock = Prop("BW10_ChalkBoard", p, clockPos + fwd * 0.55f + Vector3.right * 0.55f, 200f, 0.9f, 0, "Delivered_ChalkMap");
            Spot(p, "Spot_ClockBase", clockPos + fwd * 0.5f + Vector3.up * 0.25f, new Vector3(1.2f, 0.5f, 0.6f)).Add("toby", StoryClueSpot.Kind.WishDeliver, 0, mapAtClock);
            // ---- Phòng Trẻ Em: hộp nhạc (khắc chế Toby), hộp nến (khắc chế Henry), ghi chú sơ Agnes
            // tủ đầu giường cạnh giường Phòng Trẻ Em: hộp nhạc + hộp nến
            var standAt = FloorSpot(new Vector3(72.0f, F2, 26.6f), new Vector3(0.5f, 0.6f, 0.45f), F2, false, 1.2f);
            BoxW(p, "Kids_Nightstand", standAt + Vector3.up * 0.28f, new Vector3(0.5f, 0.56f, 0.42f), PropMat("M_WoodDark") ?? Flat("M_CH_OldWood", new Color(0.27f, 0.19f, 0.12f), 0.2f), true);
            var mbPos = standAt + new Vector3(-0.1f, 0.56f, 0f);
            var mb = Prop("BW10_MusicBox", p, mbPos, 160f, 1f, 0, "Toby_MusicBox");
            Spot(p, "Counter_MusicBox", mbPos + Vector3.up * 0.1f, new Vector3(0.35f, 0.3f, 0.35f)).Add("toby", StoryClueSpot.Kind.Counter, 0, mb);
            var cbPos = standAt + new Vector3(0.14f, 0.56f, 0.05f);
            var cb = Prop("BW10_CandleBox", p, cbPos, 180f, 1f, 0, "Henry_CandleBox");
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
            var lantern = Prop("BW10_StormLantern", p, camp + new Vector3(0.7f, 0, 0.9f), 0f, 1f, 0, "Julian_StormLantern");
            Spot(p, "Item_Lantern", camp + new Vector3(0.7f, 0.15f, 0.9f), new Vector3(0.35f, 0.4f, 0.35f)).Add("", StoryClueSpot.Kind.Item, 0, lantern, CycleInventory.Lantern);
            var paper = PropMat("M_PaperOld") ?? Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f);
            BoxW(p, "Julian_Note", camp + new Vector3(-0.6f, 0.004f, 0.6f), new Vector3(0.15f, 0.004f, 0.2f), paper, false);
            Spot(p, "Note_Julian", camp + new Vector3(-0.6f, 0.12f, 0.6f), new Vector3(0.4f, 0.3f, 0.4f)).Add("", StoryClueSpot.Kind.Note, 0, null, "v10note.julian");
            Prop("BW_Vademecum", p, camp + new Vector3(-0.7f, 0f, -0.3f), 200f, 1f, 0, "Peake_FirstPage");
            Spot(p, "Diary_FirstPage", camp + new Vector3(-0.7f, 0.1f, -0.3f), new Vector3(0.45f, 0.3f, 0.45f)).Add("", StoryClueSpot.Kind.DiaryPage, 0, null);
            BoxW(p, "NewHome_Drawing", camp + new Vector3(0.2f, 0.004f, -0.9f), new Vector3(0.3f, 0.004f, 0.22f), paper, false);
            Spot(p, "Note_NewHome", camp + new Vector3(0.2f, 0.12f, -0.9f), new Vector3(0.45f, 0.3f, 0.4f)).Add("", StoryClueSpot.Kind.Note, 0, null, "v10note.newhome");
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
                var r = Prop(relicModels[k], c, cp, a * Mathf.Rad2Deg, relicModels[k] == "BW10_Marble" ? 2.5f : 1f, 0, "CornerRelic_" + k);
                var gl = new GameObject("Glow").AddComponent<Light>(); gl.transform.SetParent(r.transform, false); gl.transform.localPosition = Vector3.up * 0.15f;
                gl.type = LightType.Point; gl.range = 1.4f; gl.intensity = 1.2f; gl.color = new Color(1f, 0.85f, 0.6f); gl.shadows = LightShadows.None;
                cornerRelics[k] = r;
            }
            var demon = Prop("BW10_Demon", p, hallCenter + new Vector3(0, 0, -4f), 0f, 1f, 0, "Demon_Blackwood");
            var coatMat = PropMat("M_V10_DemonCoat");
            if (coatMat != null) { coatMat.SetColor("_BaseColor", new Color(0.035f, 0.03f, 0.035f)); coatMat.SetFloat("_Smoothness", 0.3f); BlackwoodMaterialUtil.Validate(coatMat); EditorUtility.SetDirty(coatMat); } // lễ phục đen tuyền
            var dl = new GameObject("DemonAura").AddComponent<Light>(); dl.transform.SetParent(demon.transform, false); dl.transform.localPosition = new Vector3(0, 1.9f, 0.5f);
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
            if (relic != null)
            {
                var at = relic.gameObject.AddComponent<ArtifactTarget>(); at.Configure(rv);
                if (relic.GetComponent<Collider>() == null) { var rc = relic.gameObject.AddComponent<SphereCollider>(); rc.isTrigger = true; rc.radius = 0.6f; }
            }
            // ---- bóng ma Lord / bệ đá cũ thuộc chiến dịch cũ
            classicExtra.Clear();
            if (beda != null) classicExtra.Add(beda.gameObject);
            rep.Add($"FinalNight: chains {chains.Length}, relic {(relic != null ? "ok" : "MISSING")}, lord {(lord != null ? "ok" : "MISSING")}, pedestal {pedPos:F1}");
        }

        internal static readonly List<GameObject> classicExtra = new List<GameObject>();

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
            // đèn đường giữa dinh thự và Nhà Hale (Rosie thắp sau khi được hóa giải)
            var lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Lamp_A.prefab");
            var lamps = new List<Light>();
            var a = new Vector3(80.7f, Ground, 5.5f); var bpt = porch;
            for (int i = 0; i < 5; i++)
            {
                var q = Vector3.Lerp(a, bpt, (i + 0.5f) / 5f) + Vector3.Cross(Vector3.up, (bpt - a).normalized) * (i % 2 == 0 ? 2.2f : -2.2f);
                q = Snap(q, 2f);
                if (lampPrefab != null) { var li = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab, sys); li.transform.position = q; li.name = "PathLamp_" + i; foreach (var t in li.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false; }
                var L = new GameObject("PathLampLight_" + i).AddComponent<Light>(); L.transform.SetParent(sys); L.transform.position = q + Vector3.up * 2.6f;
                L.type = LightType.Point; L.range = 9f; L.intensity = 0f; L.color = new Color(1f, 0.62f, 0.32f); L.shadows = LightShadows.None; L.enabled = false;
                lamps.Add(L);
            }
            sys.gameObject.AddComponent<CycleWorldFX>().Configure(ps, lamps.ToArray(), ashLanternLight);
            // đèn bão (theo camera người chơi, chỉ trong tầng hầm)
            var lampGo = new GameObject("StormLanternLight"); lampGo.transform.SetParent(sys);
            var ll = lampGo.AddComponent<Light>(); ll.type = LightType.Point; ll.range = 8f; ll.intensity = 1.6f; ll.color = new Color(1f, 0.72f, 0.4f); ll.shadows = LightShadows.Soft; ll.enabled = false;
            var zone = UnderZone();
            sys.gameObject.AddComponent<StormLanternLight>().Configure(zone, ll);
            // giọng các em + con quỷ (ElevenLabs, nếu có)
            var entries = new List<ChildVoice.Entry>();
            foreach (var k in new[] { "ollie", "annie", "rosie", "toby", "henry" })
                for (int i = 0; i < 5; i++) AddVoice(entries, $"kid_{k}_{i}");
            for (int i = 0; i < 7; i++) AddVoice(entries, $"demon_{i}");
            sys.gameObject.AddComponent<ChildVoice>().Configure(entries.ToArray());
            rep.Add($"voices {entries.Count}/32, lamps {lamps.Count}");
        }

        static void AddVoice(List<ChildVoice.Entry> list, string name)
        {
            var vi = BlackwoodAudioSynth.Load(name + "_vi"); var en = BlackwoodAudioSynth.Load(name + "_en");
            if (vi != null || en != null) list.Add(new ChildVoice.Entry { name = name, vi = vi, en = en });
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
