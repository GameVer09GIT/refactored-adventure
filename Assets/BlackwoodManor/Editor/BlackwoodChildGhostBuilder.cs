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
    /// Dựng hồn ma trẻ con của chế độ Năm Ngày (kịch bản v10) — bản thử M0: Ollie (Thủy, săn tầng trệt dinh thự)
    /// cùng các đạo cụ của em: bể nước có nắp (thuyền gỗ dưới đáy, vết cào), nhật ký trang 18/12, va li + túi đất mộ mẹ,
    /// sổ nhận nuôi, bức vẽ dưới gầm bàn, hốc cây sồi ở mép sương. Lưới Ollie: Tools/Blender/child_body.py → BW_Child_Ollie.fbx.
    /// </summary>
    public static class BlackwoodChildGhostBuilder
    {
        const string SrcDir = "../Tools/Blender/out/characters/";
        const string ModelDir = "Assets/BlackwoodManor/Models/Children";
        const string TexDir = "Assets/BlackwoodManor/Textures/Children";
        const string MatDir = "Assets/BlackwoodManor/Materials/Children";
        const float GF = 11f;
        // Tầng trệt dinh thự (khu của Ollie)
        static readonly Rect GroundFloor = Rect.MinMaxRect(62f, 4.2f, 112f, 31f);

        public static string Build(Transform root)
        {
            var g = new GameObject("BW_Children").transform;
            g.SetParent(root);
            var rep = new List<string>();
            var ollie = BuildGhost(g, "ollie", "Ollie", new Color(0.86f, 0.9f, 1f), 0.72f, rep);
            BuildOlliePropS(g, rep);
            return "Children: " + string.Join("; ", rep);
        }

        // =====================================================================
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

        static GameObject BuildGhost(Transform parent, string key, string name, Color tint, float smooth, List<string> rep)
        {
            string fbxPath = Copy("BW_Child_" + name + ".fbx", ModelDir);
            string texPath = Copy("T_CH_" + name + "_A.png", TexDir);
            if (fbxPath == null) { rep.Add($"WARN thiếu BW_Child_{name}.fbx (chạy Tools/Blender/child_body.py)"); return null; }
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
            BlackwoodDataBuilder.EnsureFolder(MatDir);
            var mat = Mat(MatDir + "/M_CH_" + name + ".mat", tex, tint, smooth);

            var cfg = BlackwoodDataBuilder.LoadOrCreate<ChildGhostConfig>("Assets/BlackwoodManor/Data/Configs/BW_ChildGhost_" + name + ".asset");
            var hk = AssetDatabase.LoadAssetAtPath<HousekeeperConfig>("Assets/BlackwoodManor/Data/Configs/BW_HousekeeperConfig.asset");
            if (hk != null) { cfg.walkClipSpeed = hk.walkClipSpeed; cfg.runClipSpeed = hk.runClipSpeed; }
            EditorUtility.SetDirty(cfg);

            var rootGo = new GameObject("BW_Child_" + name);
            rootGo.transform.SetParent(parent);
            var agent = rootGo.AddComponent<NavMeshAgent>();
            agent.radius = 0.25f; agent.height = 1.3f; agent.baseOffset = 0f; agent.angularSpeed = 360f; agent.acceleration = 12f;
            rootGo.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var cap = rootGo.AddComponent<CapsuleCollider>(); cap.isTrigger = true; cap.center = new Vector3(0f, 0.65f, 0f); cap.height = 1.3f; cap.radius = 0.32f;

            var visual = new GameObject("VisualRoot").transform; visual.SetParent(rootGo.transform, false);
            var girl = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/civilian_girl/Prefabs/civilian_girl.prefab"), visual);
            girl.name = "Body_" + name;
            PrefabUtility.UnpackPrefabInstance(girl, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            girl.transform.localPosition = Vector3.zero; girl.transform.localRotation = Quaternion.identity; girl.transform.localScale = Vector3.one;
            foreach (var mb in girl.GetComponentsInChildren<MonoBehaviour>(true)) if (mb == null || !(mb is Animator)) Object.DestroyImmediate(mb);
            foreach (var c in girl.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in girl.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r.gameObject);

            // Gắn lưới từ FBX vào xương của bản civilian_girl (bindpose = khung xương trong FBX, cùng hệ gốc)
            var bone = new Dictionary<string, Transform>();
            foreach (var t in girl.GetComponentsInChildren<Transform>(true)) if (!bone.ContainsKey(t.name)) bone[t.name] = t;
            Transform pelvis = bone.TryGetValue("pelvis", out var pv) ? pv : girl.transform;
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
            girl.transform.localScale = Vector3.one * cfg.bodyScale; // trẻ 9 tuổi ≈ 1,32 m

            var anim = girl.GetComponent<Animator>() ?? girl.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/BlackwoodManor/Animation/BW_Housekeeper.controller");
            anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            Transform head = bone.TryGetValue("head", out var hd) ? hd : girl.transform;

            AudioSource Src(string n, bool loop)
            {
                var go = new GameObject(n); go.transform.SetParent(rootGo.transform, false); go.transform.localPosition = new Vector3(0, 1f, 0);
                var s = go.AddComponent<AudioSource>(); s.spatialBlend = 1f; s.loop = loop; s.playOnAwake = false; s.minDistance = 1.5f; s.maxDistance = 18f; s.rolloffMode = AudioRolloffMode.Linear; s.volume = 0f;
                return s;
            }
            var loopSrc = Src("Loop", true); loopSrc.clip = BlackwoodAudioSynth.Load("sfx_scare_whispers");
            var voiceSrc = Src("Voice", false); voiceSrc.volume = 1f;

            // Tuần tra: Nhà Bếp – Phòng Khách – Tiền Sảnh (không lên cầu thang, không ra cửa chính)
            var wpRoot = new GameObject("Waypoints_" + name).transform; wpRoot.SetParent(parent);
            var raw = new[] { new Vector3(72.7f, GF, 21.5f), new Vector3(76.5f, GF, 25f), new Vector3(72.7f, GF, 15.5f), new Vector3(72.7f, GF, 10.5f),
                              new Vector3(80f, GF, 12f), new Vector3(86.7f, GF, 17.5f), new Vector3(86.7f, GF, 11f), new Vector3(96f, GF, 12f) };
            var wps = new List<Transform>();
            foreach (var p in raw)
            {
                if (!NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) continue;
                var w = new GameObject("WP_" + wps.Count.ToString("00")).transform; w.SetParent(wpRoot); w.position = hit.position; wps.Add(w);
            }
            rootGo.transform.position = wps.Count > 0 ? wps[0].position : new Vector3(72.7f, GF, 21.5f);

            var ai = rootGo.AddComponent<ChildGhostAI>();
            ai.Configure(key, cfg, wps.ToArray(), anim, head, visual, GroundFloor, new Vector2(9.5f, 14.5f), loopSrc, voiceSrc,
                         BlackwoodAudioSynth.Load("sfx_jumpscare"), BlackwoodAudioSynth.Load("sfx_radio_cry_loop"));
            EditorUtility.SetDirty(ai);
            rep.Add($"{name} waypoints {wps.Count}");
            return rootGo;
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

        // =====================================================================
        // Đạo cụ của Ollie (tầng trệt)
        static void BuildOlliePropS(Transform parent, List<string> rep)
        {
            var g = new GameObject("Props_Ollie").transform; g.SetParent(parent);
            var stone = Flat("M_CH_TankStone", new Color(0.36f, 0.35f, 0.33f), 0.15f);
            var wood = Flat("M_CH_OldWood", new Color(0.27f, 0.19f, 0.12f), 0.2f);
            var water = Flat("M_CH_DarkWater", new Color(0.03f, 0.05f, 0.06f), 0.95f);
            var paper = Flat("M_CH_Paper", new Color(0.78f, 0.73f, 0.6f), 0.05f);
            var leather = Flat("M_CH_Leather", new Color(0.24f, 0.13f, 0.07f), 0.35f);
            var burlap = Flat("M_CH_Burlap", new Color(0.4f, 0.32f, 0.2f), 0.05f);
            var boatWood = Flat("M_CH_BoatWood", new Color(0.5f, 0.33f, 0.18f), 0.45f);
            Physics.SyncTransforms();
            // GB.Box đặt vị trí theo hệ của cha: tạo ở gốc (g nằm ở gốc tọa độ) rồi gắn lại cha, giữ vị trí thế giới
            Transform BoxW(Transform p, string n, Vector3 w, Vector3 sz, Material m, bool col) { var t = GB.Box(g, n, w, sz, m, col, true); t.SetParent(p, true); return t; }

            // ---- bể nước có nắp (Nhà Bếp)
            var tankPos = FloorSpot(new Vector3(68.6f, GF + 2f, 18.6f), new Vector3(1.8f, 1.1f, 1.2f));
            var tank = new GameObject("Ollie_Tank").transform; tank.SetParent(g); tank.position = tankPos;
            BoxW(tank, "Wall_N", tankPos + new Vector3(0, 0.45f, 0.52f), new Vector3(1.6f, 0.9f, 0.16f), stone, true);
            BoxW(tank, "Wall_S", tankPos + new Vector3(0, 0.45f, -0.52f), new Vector3(1.6f, 0.9f, 0.16f), stone, true);
            BoxW(tank, "Wall_W", tankPos + new Vector3(-0.72f, 0.45f, 0), new Vector3(0.16f, 0.9f, 0.88f), stone, true);
            BoxW(tank, "Wall_E", tankPos + new Vector3(0.72f, 0.45f, 0), new Vector3(0.16f, 0.9f, 0.88f), stone, true);
            BoxW(tank, "Water", tankPos + new Vector3(0, 0.62f, 0), new Vector3(1.3f, 0.02f, 0.9f), water, false);
            var lid = BoxW(tank, "Lid", tankPos + new Vector3(0.25f, 0.93f, 0.05f), new Vector3(1.0f, 0.06f, 1.08f), wood, true);
            lid.localRotation = Quaternion.Euler(0f, 9f, 0f);
            var boat = new GameObject("Ollie_Boat").transform; boat.SetParent(tank); boat.position = tankPos + new Vector3(-0.45f, 0.66f, -0.1f);
            BoxW(boat, "Hull", boat.position + new Vector3(0, 0.03f, 0), new Vector3(0.28f, 0.07f, 0.1f), boatWood, false);
            BoxW(boat, "Mast", boat.position + new Vector3(0, 0.13f, 0), new Vector3(0.012f, 0.18f, 0.012f), wood, false);
            BoxW(boat, "Sail", boat.position + new Vector3(0.04f, 0.14f, 0), new Vector3(0.08f, 0.12f, 0.004f), paper, false);
            Spot(tank, "Relic_Boat", boat.position + Vector3.up * 0.08f, new Vector3(0.5f, 0.35f, 0.4f), "ollie", StoryClueSpot.Kind.Relic, 0, boat.gameObject);
            Spot(tank, "Clue_Scratches", lid.position + Vector3.up * 0.06f, new Vector3(0.9f, 0.25f, 0.9f), "ollie", StoryClueSpot.Kind.Clue, 1, null);

            // ---- nhật ký trang 18/12 (Nhà Bếp, trên bàn)
            var diaryPos = TopOf(new Vector3(70.2f, GF + 3f, 22.3f));
            var diary = GB.Box(g, "Ollie_Diary", diaryPos + new Vector3(0, 0.025f, 0), new Vector3(0.24f, 0.05f, 0.32f), leather, false, true);
            diary.localRotation = Quaternion.Euler(0, 17f, 0);
            Spot(g, "Clue_Diary", diaryPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f), "ollie", StoryClueSpot.Kind.Clue, 0, null);

            // ---- va li của Ollie + túi đất mộ mẹ (Tiền Sảnh, cạnh tủ áo khoác)
            var casePos = FloorSpot(new Vector3(91.5f, GF + 2f, 7.2f), new Vector3(0.8f, 0.6f, 0.6f));
            var suitcase = GB.Box(g, "Ollie_Suitcase", casePos + new Vector3(0, 0.2f, 0), new Vector3(0.62f, 0.4f, 0.2f), leather, true, true);
            suitcase.localRotation = Quaternion.Euler(0, 0, 90f);
            Spot(g, "Clue_Suitcase", casePos + new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.5f, 0.5f), "ollie", StoryClueSpot.Kind.Clue, 2, null);
            var sack = GB.Box(g, "Ollie_SoilSack", casePos + new Vector3(0.38f, 0.07f, 0.05f), new Vector3(0.16f, 0.14f, 0.14f), burlap, false, true);
            Spot(g, "Counter_Soil", sack.position + Vector3.up * 0.05f, new Vector3(0.35f, 0.3f, 0.35f), "ollie", StoryClueSpot.Kind.Counter, 0, sack.gameObject);

            // ---- sổ nhận nuôi trại Thánh Agnes (Phòng Làm Việc)
            var safe = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name.ToLower().Contains("safe") && GroundFloor.Contains(new Vector2(t.position.x, t.position.z)) && t.position.y < 14f);
            var ledgerGuess = safe != null ? safe.position + safe.forward * 0.7f : new Vector3(102.7f, GF, 13.5f);
            var ledgerPos = FloorSpot(new Vector3(ledgerGuess.x, GF + 2f, ledgerGuess.z), new Vector3(0.5f, 0.3f, 0.5f));
            GB.Box(g, "Ollie_Ledger", ledgerPos + new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.06f, 0.4f), Flat("M_CH_LedgerCloth", new Color(0.16f, 0.2f, 0.3f), 0.2f), false, true);
            Spot(g, "Clue_Ledger", ledgerPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f), "ollie", StoryClueSpot.Kind.Clue, 3, null);

            // ---- bức vẽ của Ollie (gầm bàn) — chỉ hiện khi em đã ở giai đoạn 3
            var drawPos = FloorSpot(new Vector3(70.2f, GF + 0.5f, 22.0f), new Vector3(0.4f, 0.1f, 0.4f), allowUnder: true);
            var drawing = GB.Box(g, "Ollie_Drawing", drawPos + new Vector3(0, 0.005f, 0), new Vector3(0.3f, 0.004f, 0.22f), paper, false, true);
            Spot(g, "Wish_Drawing", drawPos + Vector3.up * 0.1f, new Vector3(0.5f, 0.3f, 0.5f), "ollie", StoryClueSpot.Kind.WishItem, 0, drawing.gameObject);

            // ---- hốc cây sồi ở mép sương (nơi giao nguyện vọng cho Annie)
            var tree = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("TreeCreator") && t.parent != null && t.parent.name == "Map")
                .Where(t => t.position.x > 1f && t.position.x < 30f && t.position.z > -100f && t.position.z < 40f)
                .OrderBy(t => (t.position - new Vector3(6f, GF, -30f)).sqrMagnitude).FirstOrDefault();
            var hollowPos = tree != null ? tree.position + Vector3.up * 1.1f + (new Vector3(40f, 0, -10f) - tree.position).normalized * 0.45f : new Vector3(6f, 11.1f, -30f);
            var hollow = new GameObject("Oak_Hollow").transform; hollow.SetParent(g); hollow.position = hollowPos;
            BoxW(hollow, "Mailbox", hollowPos + new Vector3(0, -0.15f, 0), new Vector3(0.22f, 0.16f, 0.3f), Flat("M_CH_RustyTin", new Color(0.32f, 0.2f, 0.12f), 0.3f), false);
            Spot(hollow, "Wish_Deliver", hollowPos, new Vector3(0.8f, 0.8f, 0.8f), "ollie", StoryClueSpot.Kind.WishDeliver, 0, null);

            rep.Add($"tank {tankPos:F1}, diary {diaryPos:F1}, suitcase {casePos:F1}, ledger {ledgerPos:F1} (safe {(safe != null ? safe.name : "none")}), drawing {drawPos:F1}, hollow {hollowPos:F1}");
        }

        static void Spot(Transform parent, string name, Vector3 pos, Vector3 size, string key, StoryClueSpot.Kind kind, int index, GameObject visual)
        {
            var go = new GameObject(name); go.transform.SetParent(parent); go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            go.AddComponent<StoryClueSpot>().Configure(key, kind, index, visual);
        }

        /// <summary>Điểm sàn trống gần <paramref name="probe"/> (dò quanh theo vòng, tránh va chạm với vật khác).</summary>
        static Vector3 FloorSpot(Vector3 probe, Vector3 size, bool allowUnder = false)
        {
            for (float r = 0f; r <= 2.4f; r += 0.3f)
                for (int a = 0; a < (r == 0 ? 1 : 12); a++)
                {
                    var o = probe + new Vector3(Mathf.Cos(a * 30f * Mathf.Deg2Rad), 0, Mathf.Sin(a * 30f * Mathf.Deg2Rad)) * r;
                    if (!Physics.Raycast(o, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (allowUnder) return h.point;
                    if (h.point.y > GF + 0.3f) continue; // trúng mặt bàn/đồ đạc
                    var c = h.point + Vector3.up * (size.y * 0.5f + 0.02f);
                    if (!Physics.CheckBox(c, size * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return h.point;
                }
            return new Vector3(probe.x, GF, probe.z);
        }

        static Vector3 TopOf(Vector3 probe) =>
            Physics.Raycast(probe, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) ? h.point : new Vector3(probe.x, GF + 0.8f, probe.z);
    }
}
