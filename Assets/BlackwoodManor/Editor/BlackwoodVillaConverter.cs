using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Notebook;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using GB = Blackwood.EditorTools.BlackwoodGreyboxBuilder;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Hướng B: chuyển MapKinhDi_Ver1 thành BW_Main (bản sao, không sửa file gốc).
    /// Biệt thự Villa1: sàn tầng trệt y=11, tầng 2 y=18, khung x[66.7,110.7] z[7.5,27.5], giếng trời x[82.7,94.7] z[11.5,23.5].
    /// Bố cục phòng: xem Docs/Blackwood/PLAN.md mục "Hướng B".
    /// </summary>
    public static class BlackwoodVillaConverter
    {
        const string SourcePath = "Assets/BlackwoodManor/Scenes/Source/MapKinhDi/MapKinhDi_Ver1.unity";
        const string GreyboxPath = "Assets/BlackwoodManor/Scenes/BW_Greybox.unity";
        const string ModelsDir = "Assets/BlackwoodManor/Models/Props";
        const string V1 = "Assets/ThirdParty/Flooded_Grounds/Prefabs/Buildings/Villa1/";
        const float GF = 11f, F2 = 18f;

        static readonly List<string> log = new List<string>();
        static BlackwoodDataBuilder.Result data;
        static Transform root;
        static Material wallMat;

        [MenuItem("Blackwood/Build/3. Convert MapKinhDi → BW_Main (Hướng B)")]
        public static void Menu() => Debug.Log(Convert());

        public static string Convert()
        {
            log.Clear();
            if (EditorApplication.isPlaying) return "Đang Play.";

            data = BlackwoodDataBuilder.Build();
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(BlackwoodAudioSynth.Dir + "/sfx_window_pry.wav") == null) BlackwoodAudioSynth.BuildAll();
            GB.Init(data);
            ImportBlenderModels();
            ImportIconsAndHeldModels();
            int floor2Area = GB.EnsureNavArea("Floor2", 3);

            // Giữ lại greybox để tham khảo
            if (File.Exists(GB.ScenePath) && !File.Exists(GreyboxPath))
            {
                var cur = SceneManager.GetActiveScene();
                if (cur.path == GB.ScenePath) EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Single);
                log.Add("Greybox → " + GreyboxPath + ": " + (AssetDatabase.MoveAsset(GB.ScenePath, GreyboxPath) == "" ? "ok" : "fail"));
                AssetDatabase.MoveAsset("Assets/BlackwoodManor/Scenes/BW_Main_NavMesh.asset", "Assets/BlackwoodManor/Scenes/BW_Greybox_NavMesh.asset");
            }

            // Bản sao MapKinhDi (đọc file gốc từ đĩa, không lưu đè)
            var src = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Single);
            EditorSceneManager.SaveScene(src, GB.ScenePath, true);
            var scene = EditorSceneManager.OpenScene(GB.ScenePath, OpenSceneMode.Single);
            root = new GameObject("BW_Conversion").transform;
            wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/Flooded_Grounds/Materials/BLD_Villa1.mat")
                      ?? FindMaterial("BLD_Villa1");

            RemoveDemo();
            TrimPlayArea();
            var systems = GB.BuildSystems();
            systems.AddComponent<Blackwood.Narrative.TapePlayer>().Configure(Sfx("sfx_tape_hiss_loop"), Sfx("sfx_tape_click"));
            systems.AddComponent<Blackwood.Narrative.EndingDirector>();
            systems.AddComponent<Blackwood.Characters.LivestreamChat>();
            systems.AddComponent<Blackwood.Sanity.SanitySystem>().Configure(Sfx("sfx_scare_whispers"), Sfx("hk_keys_drag_loop"));
            var mind = systems.AddComponent<Blackwood.Characters.DetectiveMindMap>();
            mind.Configure(
                System.Array.ConvertAll(BlackwoodContent.MindNodes, n => new Blackwood.Characters.DetectiveMindMap.Node { id = n.id, pos = n.pos }),
                System.Array.ConvertAll(BlackwoodContent.MindLinks, l => new Blackwood.Characters.DetectiveMindMap.Link { from = l.from, to = l.to, captionKey = l.key }));
            var player = GameObject.Find("Player");
            GB.ConfigurePlayer(player, GameObject.Find("Canvas"), GameObject.Find("SpawnPoint"), systems, new Vector3(80.7f, 10f, -6f), 0f, false);
            if (player.GetComponent<Blackwood.Characters.CharacterLoadout>() == null) player.AddComponent<Blackwood.Characters.CharacterLoadout>();
            // Thay pin bằng phím R (mỗi dụng cụ một loại pin)
            var reload = player.GetComponent<Blackwood.Items.BatteryReload>();
            if (reload == null) reload = player.AddComponent<Blackwood.Items.BatteryReload>();
            reload.Configure(Sfx("sfx_battery_eject"), Sfx("sfx_battery_insert"));
            if (player.GetComponent<Blackwood.Interaction.PlayerPushProps>() == null) player.AddComponent<Blackwood.Interaction.PlayerPushProps>();
            log.Add(BlackwoodPlayerLook.Build(player));
            log.Add(BlackwoodPlayerGarments.Build(player)); // tay áo + găng 3D (sau PlayerLook: cần component để khai báo găng)
            log.Add(BlackwoodAlexBody.Build(player)); // thân 3D riêng của Alex (sau Garments: nối thêm vào alexOnly)
            // Camera người chơi: bật hậu kỳ (bản MapKinhDi để tắt) + tag MainCamera
            var pcam = player.GetComponent<PlayerController>().playerCamera.GetComponent<Camera>();
            pcam.tag = "MainCamera";
            var acd = pcam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (acd == null) acd = pcam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            acd.renderPostProcessing = true;
            acd.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;
            acd.stopNaN = true;
            // Ngoài vùng dinh thự chỉ còn sương: không vẽ xa hơn mức sương đã nuốt hết (đỡ lag)
            pcam.farClipPlane = 170f;

            var doors = ConvertDoors();
            BuildFloor2Partitions();
            BuildExteriorBlockers();
            BuildKitchenHatchAndCellar();
            PlaceContent(doors);
            BuildCheckpoints(doors);
            AddAtmosphere();
            PatchFloorHoles();
            ClearStairBarricade();
            BuildStairRamps();
            BakeNavMesh(scene, floor2Area);
            log.Add(BlackwoodHousekeeperBuilder.Build(root, F2));
            log.Add(BlackwoodHorrorBuilder.Build(root, CellarOrigin));
            BuildSequences(systems);
            FixPlacement();
            log.Add(BlackwoodCycleBuilder.Build(root)); // chế độ Năm Ngày (kịch bản v10): giường Nhà Hale, cuốn lịch, bộ điều phối
            log.Add(BlackwoodChildGhostBuilder.Build(root)); // hồn ma trẻ con của chế độ Năm Ngày (bản thử: Ollie) + đạo cụ
            log.Add(BlackwoodCoopBuilder.Build(root)); // co-op 2 người: prefab mạng + CoopBootstrap
            // Vật gắn trên cánh cửa (giấy, đinh, máu…) phải theo cửa xoay: bỏ cờ Static (static batching đóng băng vị trí lúc chạy)
            int unstatic = 0;
            foreach (var d in Object.FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var t in d.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); unstatic++; }
            log.Add("Door children made non-static: " + unstatic);
            BakeReflectionProbes();

            EditorSceneManager.SaveScene(scene);
            FixBuildSettings();
            AssetDatabase.SaveAssets();
            log.Add("Saved " + GB.ScenePath);
            return string.Join("\n", log);
        }

        // =====================================================================
        static void ImportBlenderModels()
        {
            BlackwoodDataBuilder.EnsureFolder(ModelsDir);
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/Blender/out"));
            if (!Directory.Exists(outDir)) { log.Add("WARN: chưa có Tools/Blender/out"); return; }
            int n = 0;
            foreach (var f in Directory.GetFiles(outDir, "*.fbx"))
            {
                string dst = ModelsDir + "/" + Path.GetFileName(f);
                File.Copy(f, dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
                var imp = (ModelImporter)AssetImporter.GetAtPath(dst);
                if (imp != null)
                {
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    imp.animationType = ModelImporterAnimationType.None;
                    imp.importAnimation = false;
                    imp.addCollider = false;
                    imp.SaveAndReimport();
                    // Tách vật liệu nhúng thành file .mat dùng chung (URP Lit) để chỉnh được
                    BlackwoodDataBuilder.EnsureFolder(ModelsDir + "/Materials");
                    foreach (var m in AssetDatabase.LoadAllAssetsAtPath(dst).OfType<Material>().ToArray())
                    {
                        string mp = ModelsDir + "/Materials/" + m.name + ".mat";
                        var ex = AssetDatabase.LoadAssetAtPath<Material>(mp);
                        if (ex == null) { ex = new Material(m); AssetDatabase.CreateAsset(ex, mp); }
                        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(m), ex);
                    }
                    imp.SaveAndReimport();
                }
                n++;
            }
            log.Add("Imported Blender models: " + n);
            log.Add(BlackwoodPropTextures.Apply());
        }

        /// <summary>Chỉ nhập lại model Blender + chất liệu PBR (không dựng lại scene).</summary>
        [MenuItem("Blackwood/Build/2b. Import Blender Models")]
        public static void ImportModelsMenu()
        {
            if (EditorApplication.isPlaying) { Debug.Log("Đang Play."); return; }
            log.Clear();
            ImportBlenderModels();
            Debug.Log(string.Join("\n", log));
        }

        /// <summary>Icon hotbar render từ Blender + thay khối primitive của vật cầm tay bằng model Blender.</summary>
        static void ImportIconsAndHeldModels()
        {
            string iconSrc = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/Blender/out/icons"));
            string iconDir = "Assets/BlackwoodManor/Textures/Icons";
            BlackwoodDataBuilder.EnsureFolder(iconDir);
            if (Directory.Exists(iconSrc))
                foreach (var f in Directory.GetFiles(iconSrc, "*.png"))
                {
                    string dst = iconDir + "/" + Path.GetFileName(f);
                    File.Copy(f, dst, true);
                    AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(dst);
                    ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                }
            void Icon(Blackwood.Inventory.ItemData item, string model)
            {
                if (item == null) return;
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(iconDir + "/" + model + ".png");
                var so = new SerializedObject(item);
                so.FindProperty("icon").objectReferenceValue = sp;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Icon(data.recorder, "BW_MayGhiAm"); Icon(data.filmCamera, "BW_MayAnh"); Icon(data.crowbar, "BW_XaBeng");

            void Held(string prefabPath, string model, Vector3 euler, string ledChild, float scale = 1f, Material screen = null)
            {
                var root = PrefabUtility.LoadPrefabContents(prefabPath);
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                var m = Model(model);
                if (m != null)
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(m, root.transform);
                    g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.Euler(euler); g.transform.localScale = Vector3.one * scale;
                    foreach (var r in g.GetComponentsInChildren<Renderer>())
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        if (screen == null) continue;
                        // màn hình thiết bị: thay ô phát sáng trơn bằng ảnh giao diện riêng của từng món
                        var ms = r.sharedMaterials;
                        for (int k = 0; k < ms.Length; k++) if (ms[k] != null && ms[k].name == "M_BW_Screen") ms[k] = screen;
                        r.sharedMaterials = ms;
                    }
                    if (ledChild != null)
                    {
                        var led = g.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains(ledChild));
                        var rec = root.GetComponent<Blackwood.Items.RecorderItem>();
                        if (rec != null) { var so = new SerializedObject(rec); so.FindProperty("ledRenderer").objectReferenceValue = led; so.ApplyModifiedPropertiesWithoutUndo(); }
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Held("Assets/BlackwoodManor/Prefabs/Items/BW_Recorder.prefab", "BW_MayGhiAm", new Vector3(0, 180, 0), "LED");
            Held("Assets/BlackwoodManor/Prefabs/Items/BW_FilmCamera.prefab", "BW_MayAnh", new Vector3(0, 180, 0), null);
            Held("Assets/BlackwoodManor/Prefabs/Items/BW_Crowbar.prefab", "BW_XaBeng", Vector3.zero, null);
            Held("Assets/BlackwoodManor/Prefabs/Items/BW_Phone.prefab", "BW_Phone", new Vector3(0, 0, 0), null, 0.9f, BlackwoodPropTextures.ScreenMaterial(true));
            Held("Assets/BlackwoodManor/Prefabs/Items/BW_NightVision.prefab", "BW_Camcorder", new Vector3(0, 180, 0), null, 0.6f, BlackwoodPropTextures.ScreenMaterial(false));
            Icon(data.phone, "BW_Phone"); Icon(data.nightVision, "BW_Camcorder");
            // Âm thanh công cụ (prefab)
            void Clips(string prefabPath, System.Action<GameObject> f)
            {
                var root = PrefabUtility.LoadPrefabContents(prefabPath);
                f(root);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                PrefabUtility.UnloadPrefabContents(root);
            }
            void SetClip(Component c, string field, string clip) { var so = new SerializedObject(c); so.FindProperty(field).objectReferenceValue = Sfx(clip); so.ApplyModifiedPropertiesWithoutUndo(); }
            Clips("Assets/BlackwoodManor/Prefabs/Items/BW_Recorder.prefab", r => { var c = r.GetComponent<Blackwood.Items.RecorderItem>(); SetClip(c, "toggleClip", "sfx_tape_click"); SetClip(c, "evpLoop", "hk_keys_drag_loop"); SetClip(c, "staticLoop", "sfx_tape_hiss_loop"); });
            Clips("Assets/BlackwoodManor/Prefabs/Items/BW_FilmCamera.prefab", r => SetClip(r.GetComponent<Blackwood.Items.FilmCameraItem>(), "shutterClip", "sfx_tape_click"));
            Clips("Assets/BlackwoodManor/Prefabs/Items/BW_Phone.prefab", r => SetClip(r.GetComponent<Blackwood.Characters.PhoneItem>(), "flashClip", "sfx_safe_tick"));
            Clips("Assets/BlackwoodManor/Prefabs/Items/BW_NightVision.prefab", r => SetClip(r.GetComponent<Blackwood.Characters.NightVisionItem>(), "toggleClip", "sfx_tape_click"));
            // Xà beng: thân dày bằng đèn pin để nắm tay ôm kín, thép sơn đỏ sẫm đã gỉ
            Clips("Assets/BlackwoodManor/Prefabs/Items/BW_Crowbar.prefab", r =>
            {
                if (r.transform.childCount == 0) return;
                var m = r.transform.GetChild(0);
                m.localScale = new Vector3(1.35f, 1f, 1.35f);
                var mat = CrowbarSteel();
                foreach (var mr in m.GetComponentsInChildren<MeshRenderer>()) mr.sharedMaterial = mat;
            });
            TuneHeldGrips(data);
            log.Add("Icons + held models updated");
        }

        static Material CrowbarSteel()
        {
            string p = "Assets/BlackwoodManor/Materials/M_BW_CrowbarSteel.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, p); }
            mat.SetColor("_BaseColor", new Color(0.16f, 0.05f, 0.04f));
            mat.SetFloat("_Metallic", 0.6f);
            mat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Tư thế cầm đồ đã chỉnh bằng mắt trong Play (ảnh Temp/Blackwood/i_*.png):
        /// xà beng nắm kín như cán đèn pin (dùng chung HandPose/IK của đèn pin), máy ảnh lưng hướng về người chơi,
        /// máy ghi âm/điện thoại mặt trước hướng về người chơi, tay phải ôm cạnh phải.
        /// </summary>
        static void TuneHeldGrips(BlackwoodDataBuilder.Result data)
        {
            var fl = data.flashlight;
            void Set(Blackwood.Inventory.ItemData d, Vector3 gp, Vector3 gr, float th, float ix, float mi, float ri, float pi, bool fistLikeFlashlight)
            {
                if (d == null) return;
                var so = new SerializedObject(d);
                so.FindProperty("gripOffsetPosition").vector3Value = gp;
                so.FindProperty("gripOffsetRotation").vector3Value = gr;
                so.FindProperty("thumbCurl").floatValue = th;
                so.FindProperty("indexCurl").floatValue = ix;
                so.FindProperty("middleCurl").floatValue = mi;
                so.FindProperty("ringCurl").floatValue = ri;
                so.FindProperty("pinkyCurl").floatValue = pi;
                if (fistLikeFlashlight && fl != null)
                {
                    so.FindProperty("rightPose").objectReferenceValue = fl.RightPose;
                    so.FindProperty("ikTargetLocalPosition").vector3Value = new Vector3(0.17f, -0.17f, 0.24f);
                    so.FindProperty("ikTargetLocalRotation").vector3Value = fl.IkTargetLocalRotation;
                    so.FindProperty("elbowHintLocal").vector3Value = fl.ElbowHintLocal;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(d);
            }
            Set(data.crowbar, new Vector3(-0.0395f, -0.0339f, 0.0988f), new Vector3(292.24f, 54.74f, 294.65f), 0.6f, 0.95f, 1f, 1f, 0.95f, true);
            Set(data.recorder, new Vector3(-0.0375f, 0.0066f, -0.0188f), new Vector3(11.3f, 181.8f, 205.5f), 0.45f, 0.55f, 0.75f, 0.8f, 0.8f, false);
            Set(data.filmCamera, new Vector3(-0.0406f, 0.0129f, -0.0184f), new Vector3(7.8f, 359.4f, 157.8f), 0.45f, 0.55f, 0.75f, 0.8f, 0.8f, false);
            Set(data.phone, new Vector3(-0.0329f, -0.0108f, -0.0206f), new Vector3(23.2f, 349.0f, 153.0f), 0.45f, 0.55f, 0.75f, 0.8f, 0.8f, false);
            Set(data.nightVision, new Vector3(-0.0382f, -0.0166f, -0.0334f), new Vector3(6.8f, 351.0f, 159.8f), 0.45f, 0.6f, 0.8f, 0.85f, 0.85f, false);
            AssetDatabase.SaveAssets();
            log.Add("Held grips tuned (crowbar fist, recorder/camera/phone facing)");
        }

        /// <summary>Không khí: đèn chập chờn hành lang tầng 2 (PeriodicFlickerLight có sẵn), ánh trăng lạnh qua cửa sổ sảnh.</summary>
        static void AddAtmosphere()
        {
            var g = new GameObject("BW_Atmosphere").transform;
            g.SetParent(root);
            foreach (var p in new[] { new Vector3(80.7f, 22.3f, 25.5f), new Vector3(80.7f, 22.3f, 9.5f), new Vector3(98.7f, 22.3f, 9.5f), new Vector3(98.7f, 22.3f, 25.5f) })
            {
                var l = new GameObject("Flicker_F2").AddComponent<Light>();
                l.transform.SetParent(g); l.transform.position = p;
                // Đèn treo tầng 2: bóng đổ mềm để hành lang có khối, tán xạ trong sương
                l.type = LightType.Point; l.range = 8.5f; l.intensity = 0.9f; l.color = new Color(1f, 0.70f, 0.42f);
                l.shadows = LightShadows.Soft; l.shadowStrength = 0.9f; l.shadowNearPlane = 0.2f;
                l.gameObject.AddComponent<Blackwood.Lighting.PeriodicFlickerLight>();
            }
            foreach (var p in new[] { new Vector3(88.7f, 16f, 5.5f), new Vector3(72.7f, 16f, 5.5f), new Vector3(100.7f, 16f, 5.5f) })
            {
                var l = new GameObject("MoonShaft").AddComponent<Light>();
                l.transform.SetParent(g); l.transform.position = p;
                l.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.55f, 1f));
                l.type = LightType.Spot; l.spotAngle = 38f; l.innerSpotAngle = 12f; l.range = 16f; l.intensity = 1.6f;
                l.color = new Color(0.55f, 0.66f, 0.95f); l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
            }
            TuneSceneLighting();
            log.Add("Atmosphere lights added");
        }

        /// <summary>
        /// Ánh sáng tổng thể kiểu "một nguồn sáng": trăng lạnh có bóng mềm (tạo tia sáng qua cửa sổ trong sương),
        /// môi trường gần như đen, phản chiếu thấp. Gỡ LightingSettings/LightingData cũ trỏ vào asset pack.
        /// </summary>
        static void TuneSceneLighting()
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional) continue;
                l.color = new Color(0.52f, 0.62f, 0.86f);
                l.intensity = Mathf.Clamp(l.intensity, 0.18f, 0.35f);
                l.shadows = LightShadows.Soft; l.shadowStrength = 1f;
                l.lightmapBakeType = LightmapBakeType.Realtime;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.010f, 0.013f, 0.02f);
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.017f; // ~4% còn thấy ở 100 m: ngoài vùng dinh thự (VisibleArea) chìm hẳn trong sương
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.078f); // xám xanh dưới trăng: ngoài vùng là màn sương, không phải màn đen

            // Không ghi vào LightingSettings/LightingData của Flooded_Grounds
            string lsPath = "Assets/BlackwoodManor/Settings/BW_LightingSettings.lighting";
            BlackwoodDataBuilder.EnsureFolder("Assets/BlackwoodManor/Settings");
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (ls == null) { ls = new LightingSettings { name = "BW_LightingSettings" }; AssetDatabase.CreateAsset(ls, lsPath); }
            ls.bakedGI = false; ls.realtimeGI = false;
            Lightmapping.lightingSettings = ls;
            Lightmapping.lightingDataAsset = null;
            log.Add("Scene lighting tuned (moon soft shadows, own LightingSettings)");
        }

        /// <summary>
        /// Bake từng reflection probe thành cubemap riêng (chế độ Custom) trong Assets/BlackwoodManor/Textures/Probes,
        /// không cần LightingData và không ghi vào asset pack.
        /// </summary>
        /// <summary>Thử mở độc quyền file (chờ tối đa ~3 s). False = vẫn bị tiến trình khác giữ.</summary>
        static bool WaitWritable(string path)
        {
            for (int i = 0; i < 20; i++)
            {
                // Phải thử cắt file thật (FileMode.Create): file đang bị ánh xạ bộ nhớ (lỗi 1224) vẫn mở ReadWrite được
                // nhưng không cắt/ghi đè được — chính lúc Unity bake đè lên thì bật hộp thoại treo converter.
                byte[] keep = null;
                try
                {
                    keep = File.ReadAllBytes(path);
                    using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None)) fs.Write(keep, 0, keep.Length);
                    return true;
                }
                catch (IOException) { System.Threading.Thread.Sleep(150); }
                catch (System.UnauthorizedAccessException) { return false; }
            }
            return false;
        }

        /// <summary>
        /// Probe phản chiếu cho từng khu của dinh thự (40 probe của map gốc nằm trong tầng hầm cũ dưới sân nam — đã gỡ cùng tầng hầm,
        /// vốn không phục vụ các phòng trong nhà). Hộp chiếu theo kích thước phòng để phản chiếu khớp tường.
        /// </summary>
        static void AddHouseProbes()
        {
            var g = new GameObject("BW_ReflectionProbes").transform;
            g.SetParent(root);
            void P(string n, Vector3 c, Vector3 size)
            {
                var go = new GameObject(n); go.transform.SetParent(g); go.transform.position = c;
                var p = go.AddComponent<ReflectionProbe>(); p.size = size; p.boxProjection = true; p.blendDistance = 1f;
                p.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked; p.importance = 1;
            }
            P("Probe_Hall", new Vector3(84f, 12.6f, 11f), new Vector3(12f, 5f, 8f));
            P("Probe_Kitchen", new Vector3(71.5f, 12.6f, 22f), new Vector3(8f, 5f, 8f));
            P("Probe_Study", new Vector3(100f, 12.6f, 11.5f), new Vector3(8f, 5f, 8f));
            P("Probe_Library", new Vector3(107.5f, 12.6f, 15f), new Vector3(7f, 5f, 9f));
            P("Probe_F2_Hall", new Vector3(88f, 19.6f, 16f), new Vector3(14f, 5f, 10f));
            P("Probe_F2_Master", new Vector3(105f, 19.6f, 11.5f), new Vector3(8f, 5f, 8f));
            P("Probe_F2_Guest", new Vector3(106f, 19.6f, 21.5f), new Vector3(8f, 5f, 8f));
            P("Probe_F2_Servant", new Vector3(71.5f, 19.6f, 11f), new Vector3(8f, 5f, 8f));
            P("Probe_F2_Child", new Vector3(70f, 19.6f, 22.5f), new Vector3(8f, 5f, 8f));
            P("Probe_Cellar", CellarOrigin + new Vector3(-6f, -9f, -1f), new Vector3(10f, 4f, 14f));
            P("Probe_RitualHall", new Vector3(58.7f, 2.4f, 8.5f), new Vector3(10f, 5f, 12f));
            P("Probe_Yard",new Vector3(83f, 12.5f, -8f), new Vector3(40f, 8f, 20f));
        }

        static void BakeReflectionProbes()
        {
            AddHouseProbes();
            const string dir = "Assets/BlackwoodManor/Textures/Probes";
            BlackwoodDataBuilder.EnsureFolder(dir);
            var probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID);
            int ok = 0;
            for (int i = 0; i < probes.Length; i++)
            {
                var p = probes[i];
                p.resolution = 128;
                p.hdr = true;
                p.boxProjection = true;
                p.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
                string path = $"{dir}/BW_Probe_{i:00}.exr";
                // File đang bị Windows khóa/ánh xạ thì Unity bật hộp thoại "Opening file failed" và treo cả converter:
                // chờ một lúc, vẫn khóa thì giữ ảnh probe cũ (ánh sáng đổi ít, lần dựng sau sẽ bake lại)
                if (File.Exists(path) && !WaitWritable(path))
                {
                    var old = AssetDatabase.LoadAssetAtPath<Texture>(path);
                    if (old != null) { p.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom; p.customBakedTexture = old; ok++; }
                    log.Add("Probe " + i + ": file đang bị khóa, giữ bản cũ");
                    continue;
                }
                if (Lightmapping.BakeReflectionProbe(p, path))
                {
                    AssetDatabase.ImportAsset(path);
                    var cube = AssetDatabase.LoadAssetAtPath<Texture>(path);
                    p.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
                    p.customBakedTexture = cube;
                    ok++;
                }
            }
            log.Add($"Reflection probes baked: {ok}/{probes.Length}");
        }

        /// <summary>
        /// Dấu vết chỉ thấy qua kính nhìn đêm (Alex): dấu chân huỳnh quang từ sảnh tới nắp hầm, chữ máu "1921" cạnh ảnh gia tộc,
        /// lời cảnh báo của Julian ở cầu thang tầng 2 và cầu thang hầm.
        /// </summary>
        static void BuildHiddenInk(Transform c)
        {
            var root = new GameObject("BW_HiddenInk").transform;
            root.SetParent(c);
            string mp = "Assets/BlackwoodManor/Materials/M_HiddenInk.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, mp); }
            m.SetColor("_BaseColor", new Color(0.75f, 1f, 0.8f, 1f));
            EditorUtility.SetDirty(m);

            // Dấu chân: quad nhỏ so le dọc đường Sảnh → Nhà Bếp → nắp hầm
            var path = new[] { new Vector3(86f, GF, 14f), new Vector3(82f, GF, 17.5f), new Vector3(78.5f, GF, 21.5f), new Vector3(75.5f, GF, 24.2f), new Vector3(73.8f, GF, 25.3f) };
            int k = 0;
            for (int s = 0; s < path.Length - 1; s++)
            {
                var a = path[s]; var b = path[s + 1];
                int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.45f);
                var dir = (b - a).normalized; var side = Vector3.Cross(Vector3.up, dir);
                for (int i = 0; i < steps; i++, k++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)steps) + side * ((k % 2 == 0) ? 0.11f : -0.11f) + Vector3.up * 0.012f;
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.name = "Footprint_" + k; q.transform.SetParent(root);
                    q.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.down, dir));
                    q.transform.localScale = new Vector3(0.1f, 0.24f, 1f);
                    var mr = q.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            InkText(root, "1921", new Vector3(67.05f, GF + 1.9f, 12.6f), Quaternion.Euler(0, -90, 0), 0.8f);
            InkText(root, "1921 =/= 1924", new Vector3(110.6f, GF + 1.6f, 15.2f), Quaternion.Euler(0, 90, 0), 0.35f);
            InkText(root, "SHE CANNOT COME DOWN", new Vector3(103.4f, GF + 2.0f, 27.3f), Quaternion.Euler(0, 0, 0), 0.28f);
            InkText(root, "DO NOT LISTEN TO HIM", CellarOrigin + new Vector3(-6.5f, -8.2f, 2.2f), Quaternion.Euler(0, 90, 0), 0.3f);
            root.gameObject.AddComponent<Blackwood.Characters.HiddenInk>();
        }

        static void InkText(Transform parent, string text, Vector3 pos, Quaternion rot, float size)
        {
            var go = new GameObject("Ink_" + text);
            go.transform.SetParent(parent); go.transform.SetPositionAndRotation(pos, rot);
            var t = go.AddComponent<TMPro.TextMeshPro>();
            t.font = data.style.serifBoldFont ?? data.style.serifFont;
            t.text = text; t.fontSize = size * 10f; t.alignment = TMPro.TextAlignmentOptions.Center;
            t.color = new Color(0.7f, 1f, 0.75f, 0.9f);
            t.rectTransform.sizeDelta = new Vector2(6f, 1.5f);
            t.fontStyle = TMPro.FontStyles.Italic;
        }


        // =====================================================================
        // Cutscene: vòng lặp cổng, Sảnh Tế, thi thể Julian, phòng 13, 3 kết
        static void BuildSequences(GameObject systems)
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            // Cánh cổng sắt trước dinh thự (bỏ static để xoay được lúc chạy)
            var doors = all.Where(t => t.name == "Struct_Fence1_Gate_A_Door_DM" && Mathf.Abs(t.position.z + 9.4f) < 0.8f && t.position.x > 70f && t.position.x < 95f).ToArray();
            foreach (var d in doors) foreach (var c in d.GetComponentsInChildren<Transform>()) c.gameObject.isStatic = false;
            systems.AddComponent<Blackwood.Sequences.GateLoopSequence>().Configure(Model("BW_Sedan"), Model("BW_Signpost"), doors,
                Sfx("sfx_engine_loop"), Sfx("sfx_brake_skid"), Sfx("sfx_engine_die"), Sfx("sfx_radio_cry_loop"), Sfx("sfx_scare_creak"), Sfx("sfx_stinger_detect"));

            // Sảnh Tế
            var relic = all.FirstOrDefault(t => t.name == "AnDong_Placeholder");
            var chair = all.FirstOrDefault(t => t.name == "GheGoMun");
            GameObject lord = null;
            if (chair != null && relic != null)
            {
                var face = relic.position - chair.position; face.y = 0f;
                float yaw = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward).eulerAngles.y;
                lord = Place(Model("BW_LordGhost"), chair.parent, chair.position + face.normalized * 0.55f, yaw, 1f, "LordBlackwood_Ghost");
                if (lord != null)
                {
                    // Vật liệu bóng ma bán trong suốt, phát sáng lạnh
                    string gp = "Assets/BlackwoodManor/Materials/M_LordGhost.mat";
                    var gm = AssetDatabase.LoadAssetAtPath<Material>(gp);
                    if (gm == null) { gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(gm, gp); }
                    // Additive (_Blend = 2): URP tự đặt SrcAlpha/One — sáng mờ như hơi lạnh, không che tối cảnh phía sau
                    gm.SetFloat("_Surface", 1f); gm.SetFloat("_Blend", 2f); gm.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    gm.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); gm.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    gm.SetFloat("_ZWrite", 0f); gm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); gm.renderQueue = 3000;
                    gm.SetColor("_BaseColor", new Color(0.55f, 0.65f, 0.85f, 0.15f)); // additive: cận cảnh không cháy trắng
                    BlackwoodMaterialUtil.Emissive(gm, new Color(0.07f, 0.11f, 0.19f));
                    gm.SetFloat("_Smoothness", 0.2f);
                    BlackwoodMaterialUtil.Validate(gm);
                    foreach (var r in lord.GetComponentsInChildren<Renderer>())
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        var mats = new Material[r.sharedMaterials.Length]; for (int m = 0; m < mats.Length; m++) mats[m] = gm; r.sharedMaterials = mats;
                    }
                    var aura = new GameObject("LordAura").AddComponent<Light>();
                    aura.transform.SetParent(lord.transform, false); aura.transform.localPosition = new Vector3(0f, 1.6f, 0.6f);
                    aura.type = LightType.Point; aura.range = 4f; aura.intensity = 1.2f; aura.color = new Color(0.55f, 0.65f, 0.9f);
                    lord.isStatic = false;
                    foreach (var c in lord.GetComponentsInChildren<Transform>()) c.gameObject.isStatic = false;
                    lord.AddComponent<Blackwood.Horror.GhostFloat>().Configure(aura); // lơ lửng nhấp nhô, hào quang phập phồng
                }
            }
            Blackwood.Sequences.RitualSequence ritual = null;
            if (relic != null)
            {
                relic.gameObject.isStatic = false;
                var glow = new GameObject("RelicGlow").AddComponent<Light>();
                glow.transform.SetParent(relic, false); glow.type = LightType.Point; glow.range = 3.5f; glow.intensity = 1.2f; glow.color = new Color(1f, 0.12f, 0.05f);
                var trig = new GameObject("RitualTrigger");
                trig.transform.SetParent(root);
                trig.transform.position = CellarOrigin + new Vector3(-6.5f, -8.8f, -7.2f);
                var bc = trig.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(5f, 3f, 1.6f);
                ritual = trig.AddComponent<Blackwood.Sequences.RitualSequence>();
                ritual.Configure(lord != null ? lord.transform : null, relic, Sfx("sfx_scare_whispers"), null);
                // Giọng Lord Blackwood (ElevenLabs): lord_1..4 + lord_2a..4a (bản Alex), theo ngôn ngữ
                // Câu 4 bản Alex tiếng Anh trùng chữ với bản Evelyn → dùng chung clip
                AudioClip[] V(string lang) => new[] { "1", "2", "3", "4", "2a", "3a", "4a" }
                    .Select(k => BlackwoodAudioSynth.Load("lord_" + k + "_" + lang) ?? (lang == "en" && k == "4a" ? BlackwoodAudioSynth.Load("lord_4_en") : null)).ToArray();
                ritual.ConfigureVoice(V("vi"), V("en"));
            }
            else log.Add("WARN no relic in ritual hall");

            // Thi thể Julian trong xà lim
            var body = all.FirstOrDefault(t => t.name == "XacQuan");
            if (body != null)
            {
                if (body.GetComponent<Collider>() == null)
                {
                    var bb = Bounds(body.gameObject); var col = body.gameObject.AddComponent<BoxCollider>();
                    col.center = body.InverseTransformPoint(bb.center); col.size = Vector3.Max(body.InverseTransformVector(bb.size), Vector3.one * 0.2f);
                }
                body.gameObject.AddComponent<Blackwood.Sequences.JulianBody>().Configure(Sfx("sfx_stinger_detect"));
            }
            else log.Add("WARN no Julian body");

            // Phòng 13 bệnh viện tâm thần (chỉ dùng trong cutscene Kết ẩn) — dựng xa khỏi bản đồ
            var cell = new GameObject("BW_AsylumCell").transform;
            cell.SetParent(root); cell.position = new Vector3(40f, 40f, -160f);
            var pad = data.mats[0];
            GB.Box(cell, "Floor", cell.position + new Vector3(0, -0.1f, 0), new Vector3(4.2f, 0.2f, 5.2f), pad);
            GB.Box(cell, "Ceil", cell.position + new Vector3(0, 3.1f, 0), new Vector3(4.2f, 0.2f, 5.2f), pad);
            GB.Box(cell, "WallN", cell.position + new Vector3(0, 1.5f, 2.6f), new Vector3(4.2f, 3.2f, 0.2f), pad);
            GB.Box(cell, "WallS", cell.position + new Vector3(0, 1.5f, -2.6f), new Vector3(4.2f, 3.2f, 0.2f), pad);
            GB.Box(cell, "WallE", cell.position + new Vector3(2.1f, 1.5f, 0), new Vector3(0.2f, 3.2f, 5.2f), pad);
            GB.Box(cell, "WallW", cell.position + new Vector3(-2.1f, 1.5f, 0), new Vector3(0.2f, 3.2f, 5.2f), pad);
            Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/Bed.prefab"), cell, cell.position + new Vector3(-1.3f, 0f, -0.6f), 0f, 1f, "AsylumBed");
            var ink = data.mats[6];
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.7f, 1.6f + Mathf.Sin(a0) * 0.9f, 2.48f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.7f, 1.6f + Mathf.Sin(a1) * 0.9f, 2.48f);
                var mid = cell.position + (p0 + p1) * 0.5f;
                var stroke = GB.Box(cell, "Scratch_" + k, mid, new Vector3(Vector3.Distance(p0, p1), 0.03f, 0.01f), ink, false);
                stroke.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg);
            }
            var bulb = new GameObject("CellLight").AddComponent<Light>();
            bulb.transform.SetParent(cell); bulb.transform.position = cell.position + new Vector3(0, 2.8f, 0);
            bulb.type = LightType.Point; bulb.range = 6f; bulb.intensity = 1.1f; bulb.color = new Color(0.75f, 0.9f, 0.8f); bulb.shadows = LightShadows.Soft;
            bulb.gameObject.AddComponent<Blackwood.Lighting.PeriodicFlickerLight>();
            var dark = data.mats[6];
            var patient = GB.Box(cell, "Patient_Body", cell.position + new Vector3(0.2f, 0.75f, 2.0f), new Vector3(0.45f, 1.5f, 0.3f), dark, false);
            GB.Box(cell, "Patient_Head", cell.position + new Vector3(0.2f, 1.65f, 2.0f), new Vector3(0.24f, 0.28f, 0.24f), dark, false);

            var tal = data.sources.TryGetValue("TAL_Hoa", out var th) ? th as Blackwood.Notebook.TalismanData : null;
            systems.AddComponent<Blackwood.Sequences.EndingCutscenes>().Configure(ritual, Model("BW_Sedan"), cell, tal,
                Sfx("sfx_shatter"), Sfx("sfx_rumble"), Sfx("sfx_scare_whispers"), Sfx("sfx_engine_loop"), Sfx("sfx_jumpscare"), Sfx("sfx_scratch_loop"), Sfx("sfx_chains_break"));
            log.Add($"Sequences: gateDoors={doors.Length} relic={relic != null} lord={lord != null} julian={body != null}");
        }

        static AudioClip Sfx(string n)
        {
            var clip = BlackwoodAudioSynth.Load(n);
            if (clip == null) log.Add("WARN missing audio " + n);
            return clip;
        }

        static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/" + name + ".fbx");

        static GameObject Place(GameObject prefabOrModel, Transform parent, Vector3 pos, float yaw, float scale = 1f, string rename = null)
        {
            if (prefabOrModel == null) { log.Add("WARN missing prefab for " + rename); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabOrModel, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale *= scale;
            if (rename != null) go.name = rename;
            return go;
        }

        static GameObject P(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        static Material FindMaterial(string name)
        {
            var g = AssetDatabase.FindAssets(name + " t:Material").FirstOrDefault();
            return g != null ? AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)) : null;
        }

        // =====================================================================
        // =====================================================================
        // Thu gọn map: chỉ giữ vùng quanh dinh thự (người chơi vốn bị chặn trong sân bởi Bound_*), ngoài vùng này là sương mù.
        // Xóa vật thể của map gốc nằm hẳn ngoài vùng (đỡ lag) + tầng hầm cũ của MapKinhDi không còn dùng.
        public static readonly Rect VisibleArea = Rect.MinMaxRect(-45f, -130f, 225f, 100f);
        const float VisibleMargin = 30f;

        static bool WorldBounds(Transform t, out Bounds b)
        {
            b = default; bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) return true;
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
            {
                if (!any) { b = new Bounds(c.position, Vector3.zero); any = true; } else b.Encapsulate(c.position);
            }
            return any;
        }

        static long Tris(GameObject g)
        {
            long n = 0;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) n += mf.sharedMesh.triangles.Length / 3;
            return n;
        }

        static void TrimPlayArea()
        {
            int removed = 0, lights = 0; long tris = 0;
            void Kill(GameObject g) { tris += Tris(g); lights += g.GetComponentsInChildren<Light>(true).Length; removed++; Object.DestroyImmediate(g); }
            // Tầng hầm map cũ (Map/MapDuoiLongDat, ngay dưới Nhà Hale = Villa2) được GIỮ (ghi chú sửa map 19/11/2026):
            // theo kịch bản v10 đây là hầm Nhà Hale + Đường Hầm Thợ Xây. Xem RestoreUnderground.
            var keep = Rect.MinMaxRect(VisibleArea.xMin - VisibleMargin, VisibleArea.yMin - VisibleMargin, VisibleArea.xMax + VisibleMargin, VisibleArea.yMax + VisibleMargin);
            void Visit(Transform t)
            {
                foreach (var c in t.Cast<Transform>().ToArray())
                {
                    if (c == null || !WorldBounds(c, out var b)) continue;
                    var r = Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
                    bool inner = PrefabUtility.IsPartOfPrefabInstance(c) && !PrefabUtility.IsOutermostPrefabInstanceRoot(c.gameObject);
                    if (!r.Overlaps(keep)) { if (!inner) Kill(c.gameObject); continue; }
                    bool contained = keep.Contains(r.min) && keep.Contains(r.max);
                    if (!contained && c.childCount > 0 && c.GetComponent<LODGroup>() == null && c.GetComponent<Renderer>() == null) Visit(c);
                }
            }
            var map = GameObject.Find("Map");
            if (map != null) Visit(map.transform);
            RestoreUnderground();
            ReplaceHedgeLumps();
            RemoveGroundLamps();
            log.Add($"Play area trimmed: removed {removed} objects ({tris / 1000}k tris, {lights} lights) outside x[{VisibleArea.xMin},{VisibleArea.xMax}] z[{VisibleArea.yMin},{VisibleArea.yMax}]");
        }

        /// <summary>
        /// Khu ngầm hai tầng dưới Nhà Hale (tầng hầm map cũ): giữ hình, chỉ còn tối đa 12 đèn và 4 probe (kịch bản v10 §21),
        /// gom đèn chập chờn FlickerLight_* vào cùng gốc, rồi gắn UndergroundCulling để chỉ vẽ khi người chơi ở trong/dưới Nhà Hale.
        /// Lối xuống có sẵn: cầu thang Villa2_IntStairs_B_1/_B_2 qua khe mặt đất x[71,83] z[-88,-75].
        /// </summary>
        static void RestoreUnderground()
        {
            var ug = GameObject.Find("Map/MapDuoiLongDat");
            if (ug == null) { log.Add("WARN Underground (MapDuoiLongDat) not found"); return; }
            foreach (var n in new[] { "FlickerLight_Hall1F", "FlickerLight_DayRoom", "FlickerLight_Hall2F", "FlickerLight_Basement" })
            {
                var g = GameObject.Find(n);
                if (g != null && g.transform.parent == null) g.transform.SetParent(ug.transform, true);
            }
            // Chọn 12 đèn trải đều (lấy mẫu xa nhất, bắt đầu từ chân cầu thang Nhà Hale)
            var all = ug.GetComponentsInChildren<Light>(true).ToList();
            int before = all.Count;
            var keep = new List<Light>();
            var seed = new Vector3(76f, 3f, -78f);
            while (keep.Count < 12 && all.Count > 0)
            {
                Light best = null; float bestD = float.NegativeInfinity;
                foreach (var l in all)
                {
                    float d = keep.Count == 0 ? -Vector3.Distance(l.transform.position, seed) : keep.Min(k => Vector3.Distance(k.transform.position, l.transform.position));
                    if (d > bestD) { bestD = d; best = l; }
                }
                keep.Add(best); all.Remove(best);
            }
            foreach (var l in all)
            {
                if (l == null) continue;
                // đèn chập chờn đi kèm script riêng: gỡ cả script (không để script chạy với đèn đã mất)
                foreach (var f in l.GetComponents<Blackwood.Lighting.PeriodicFlickerLight>()) Object.DestroyImmediate(f);
                foreach (var f in l.GetComponents<Blackwood.Lighting.CandleFlicker>()) Object.DestroyImmediate(f);
                Object.DestroyImmediate(l);
            }
            foreach (var l in keep)
            {
                l.enabled = true;
                l.shadows = LightShadows.None; // ngân sách bóng (ShadowBudget) dành cho dinh thự và đèn người chơi
                l.range = Mathf.Max(l.range, 9f);
            }
            var probes = ug.GetComponentsInChildren<ReflectionProbe>(true).OrderBy(p => p.transform.position.x + p.transform.position.z * 3f).ToList();
            int step = Mathf.Max(1, probes.Count / 4);
            var keepP = probes.Where((p, i) => i % step == 0).Take(4).ToList();
            foreach (var p in probes) if (!keepP.Contains(p)) Object.DestroyImmediate(p.gameObject);
            if (ug.GetComponent<Blackwood.Rendering.UndergroundCulling>() == null) ug.AddComponent<Blackwood.Rendering.UndergroundCulling>();
            OpenHaleStairwell();
            ConvertUndergroundDoors(ug.transform);
            // Đồ trang trí của trại tâm thần (gói asset gốc) lạc chủ đề hầm nhà thợ cả 1924: tượng khỏa thân + biển tên ở sảnh
            var statue = ug.transform.Find("1stFloor/HallDownstair/Statue");
            if (statue != null) { var pr = PrefabUtility.GetOutermostPrefabInstanceRoot(statue.gameObject); if (pr != null) PrefabUtility.UnpackPrefabInstance(pr, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); Object.DestroyImmediate(statue.gameObject); log.Add("Underground statue removed"); }
            log.Add($"Underground kept: {ug.GetComponentsInChildren<Renderer>(true).Length} renderers, lights {before} -> {keep.Count}, probes {probes.Count} -> {keepP.Count}");
        }

        /// <summary>
        /// Cửa trong khu ngầm là lưới tĩnh đóng cứng (không có script) → chuyển thành DoorInteractable mở được, bản lề ở mép cánh.
        /// Cánh đôi (DoorD_V2_Left/Right) mỗi cánh bản lề ở mép ngoài; cửa vòm chính MainDoor coi là một cánh.
        /// </summary>
        static void ConvertUndergroundDoors(Transform ug)
        {
            var clipOpen = GB.FindClip("wood_creak_01"); var clipClose = GB.FindClip("wood_creak_02"); var clipLocked = GB.FindClip("wood_creak_03");
            var leaves = ug.GetComponentsInChildren<Transform>(true)
                .Where(t => (t.name == "Door" && t.parent != null && t.parent.name.StartsWith("Door_V1")) || t.name == "DoorD_V2_Left" || t.name == "DoorD_V2_Right" || t.name == "MainDoor")
                .Where(t => t.GetComponent<Renderer>() != null)
                .ToList();
            var group = new GameObject("BW_UndergroundDoors").transform;
            group.SetParent(root);
            int n = 0;
            foreach (var leaf in leaves)
            {
                // cánh cửa nằm trong prefab instance thì không đổi cha được → gỡ prefab (chỉ trong scene) trước
                var pr = PrefabUtility.GetOutermostPrefabInstanceRoot(leaf.gameObject);
                if (pr != null) PrefabUtility.UnpackPrefabInstance(pr, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var b = leaf.GetComponent<Renderer>().bounds;
                bool alongZ = b.size.z > b.size.x; // cánh nằm dọc trục Z (tường hướng X) hay ngược lại
                Vector3 hingeMin = alongZ ? new Vector3(b.center.x, b.min.y, b.min.z) : new Vector3(b.min.x, b.min.y, b.center.z);
                Vector3 hingeMax = alongZ ? new Vector3(b.center.x, b.min.y, b.max.z) : new Vector3(b.max.x, b.min.y, b.center.z);
                Vector3 hinge = hingeMin;
                if (leaf.name == "DoorD_V2_Right" || leaf.name == "DoorD_V2_Left")
                {
                    var other = leaf.parent.Find(leaf.name == "DoorD_V2_Left" ? "DoorD_V2_Right" : "DoorD_V2_Left");
                    if (other != null && other.GetComponent<Renderer>() != null)
                    {
                        var oc = other.GetComponent<Renderer>().bounds.center;
                        hinge = Vector3.Distance(hingeMin, oc) > Vector3.Distance(hingeMax, oc) ? hingeMin : hingeMax; // mép xa cánh kia
                    }
                }
                var pivot = new GameObject("UDoor_" + n++).transform;
                pivot.SetParent(group);
                pivot.SetPositionAndRotation(hinge, Quaternion.Euler(0f, alongZ ? 90f : 0f, 0f));
                leaf.SetParent(pivot, true);
                if (leaf.parent != pivot) { log.Add("WARN underground door not reparented: " + leaf.name); Object.DestroyImmediate(pivot.gameObject); n--; continue; }
                foreach (var mc in leaf.GetComponentsInChildren<MeshCollider>(true)) mc.convex = false;
                foreach (var t in leaf.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                var door = pivot.gameObject.AddComponent<DoorInteractable>();
                door.SetClips(clipOpen, clipClose, clipLocked);
                string id = $"UDoor_{Mathf.RoundToInt(b.center.x)}_{Mathf.RoundToInt(b.center.y)}_{Mathf.RoundToInt(b.center.z)}";
                pivot.name = id;
                door.Configure(id, false, "", "prompt.locked", "");
                pivot.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
            log.Add($"Underground doors made openable: {n}");
        }

        /// <summary>
        /// Tấm sàn 4×4 của Nhà Hale đè lên ô cầu thang xuống hầm (Villa2_IntStairs_B_1, đỉnh ở z≈-87, đi xuống về phía bắc):
        /// khoảng trống trên đầu chỉ ~1,2 m nên không đi xuống được. Thay tấm sàn bằng hai mảnh chừa lỗ cầu thang.
        /// </summary>
        static void OpenHaleStairwell()
        {
            var hole = Rect.MinMaxRect(70.35f, -83.6f, 74.05f, -78.5f);
            var tile = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.name.StartsWith("Villa2_Floor") && r.bounds.max.y > 10.3f && r.bounds.max.y < 10.7f)
                .FirstOrDefault(r => r.bounds.Contains(new Vector3(72.2f, r.bounds.center.y, -81f)));
            if (tile == null) { log.Add("WARN Hale stairwell floor tile not found"); return; }
            var b = tile.bounds; var mat = tile.sharedMaterial;
            var top = PrefabUtility.GetOutermostPrefabInstanceRoot(tile.gameObject);
            var go = top != null && top.name.StartsWith("Villa2_Floor") ? top : tile.gameObject;
            var parent = new GameObject("BW_HaleStairwellFloor").transform;
            parent.SetParent(root);
            float y = b.center.y, h = b.size.y;
            // mảnh đông: phần tấm sàn phía đông lỗ; mảnh bắc: phía bắc lỗ (trên đầu cầu thang đã đủ cao từ z > -78.5)
            if (b.max.x > hole.xMax) GB.Box(parent, "Floor_E", new Vector3((hole.xMax + b.max.x) / 2f, y, b.center.z), new Vector3(b.max.x - hole.xMax, h, b.size.z), mat);
            if (b.max.z > hole.yMax) GB.Box(parent, "Floor_N", new Vector3((b.min.x + hole.xMax) / 2f, y, (hole.yMax + b.max.z) / 2f), new Vector3(hole.xMax - b.min.x, h, b.max.z - hole.yMax), mat);
            if (hole.xMin > b.min.x) GB.Box(parent, "Floor_W", new Vector3((b.min.x + hole.xMin) / 2f, y, (b.min.z + hole.yMax) / 2f), new Vector3(hole.xMin - b.min.x, h, hole.yMax - b.min.z), mat);
            Object.DestroyImmediate(go);

            // Đoạn tường trong nhà chắn ngang ô cầu thang (chân tường y≈10,5, mặt bậc chỉ ≈9,1): thay bằng xà ngang từ y 12,
            // thành một ô cửa rộng nhìn xuống cầu thang (trên đầu còn ~2,9 m)
            Physics.SyncTransforms(); // collider vừa nạp chưa có bounds nếu chưa đồng bộ
            var wall = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .FirstOrDefault(c => c.name.StartsWith("Villa2_Wall") && c.bounds.Contains(new Vector3(72.2f, 11.5f, c.bounds.center.z)) && c.bounds.min.z < -83f && c.bounds.max.z > -84.2f && c.bounds.size.x < 6f);
            bool wallFound = wall != null;
            if (wallFound)
            {
                var wb = wall.bounds; var wr = wall.GetComponentInChildren<Renderer>();
                var wmat = wr != null ? wr.sharedMaterial : mat;
                var wtop = PrefabUtility.GetOutermostPrefabInstanceRoot(wall.gameObject);
                Object.DestroyImmediate(wtop != null && wtop.name.StartsWith("Villa2_Wall") ? wtop : wall.gameObject);
                const float headerY = 12f;
                GB.Box(parent, "StairHeader", new Vector3(wb.center.x, (headerY + wb.max.y) / 2f, wb.center.z), new Vector3(wb.size.x, wb.max.y - headerY, wb.size.z), wmat);
            }
            // Lan can gỗ quanh miệng cầu thang phía bắc + đông (bên dưới là khoảng rơi 4 m); va chạm bằng tấm vô hình cao 1,1 m
            float fy = b.max.y;
            void Rail(string n, Vector3 a0, Vector3 a1)
            {
                var c = (a0 + a1) / 2f; var d = a1 - a0; bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z); float len = d.magnitude;
                Vector3 S(float w, float h) => alongX ? new Vector3(len, h, w) : new Vector3(w, h, len);
                GB.Box(parent, n + "_Top", new Vector3(c.x, fy + 0.95f, c.z), S(0.09f, 0.08f), mat, false);
                GB.Box(parent, n + "_Mid", new Vector3(c.x, fy + 0.5f, c.z), S(0.05f, 0.05f), mat, false);
                for (int i = 0; i <= Mathf.CeilToInt(len / 1.2f); i++)
                {
                    var pp = Vector3.Lerp(a0, a1, i / (float)Mathf.CeilToInt(len / 1.2f));
                    GB.Box(parent, n + "_Post" + i, new Vector3(pp.x, fy + 0.5f, pp.z), new Vector3(0.09f, 1.0f, 0.09f), mat, false);
                }
                var blk = new GameObject(n + "_Block"); blk.transform.SetParent(parent); blk.transform.position = new Vector3(c.x, fy + 0.55f, c.z);
                blk.AddComponent<BoxCollider>().size = S(0.12f, 1.1f); blk.isStatic = true;
            }
            Rail("RailN", new Vector3(hole.xMin, 0f, hole.yMax), new Vector3(hole.xMax, 0f, hole.yMax));
            Rail("RailE", new Vector3(hole.xMax, 0f, -83.0f), new Vector3(hole.xMax, 0f, hole.yMax));
            // Cầu thang thứ hai (Villa2_IntStairs_B_2, x 73,7→82,7, y 5,9→0,9) kết thúc ngay ô cửa vòm của khu ngầm có lanh tô
            // ở y 3,1: bậc cuối còn cao ~1,25 nên trên đầu chỉ ~1,85 m < người chơi 2 m. Thay va chạm bậc thang bằng hai dốc:
            // theo đúng độ dốc tới x 79,5 rồi dốc hơn (≈35°) chạm sàn ở x 81,95 trước lanh tô.
            var st2 = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).FirstOrDefault(c => c.name.StartsWith("Villa2_IntStairs_B_2"));
            if (st2 != null)
            {
                var sb2 = st2.bounds; st2.enabled = false;
                // hạ lưới bậc 0,3 m: bậc dưới chìm vào sàn, đầu trên thành bậc bước xuống ~0,1 m → dốc va chạm lệch bậc nhìn thấy ít hơn
                const float drop = 0.3f;
                var stairRoot = st2.transform; while (stairRoot.parent != null && stairRoot.parent.name.StartsWith("Villa2_IntStairs_B_2")) stairRoot = stairRoot.parent;
                stairRoot.position += Vector3.down * drop;
                float zc = sb2.center.z, width = sb2.size.z - 0.1f;
                void Ramp(string n, Vector2 a0, Vector2 a1)
                {
                    var d = a1 - a0; float len = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    var go = new GameObject(n); go.transform.SetParent(parent);
                    var rot = Quaternion.Euler(0f, 0f, ang);
                    go.transform.SetPositionAndRotation(new Vector3((a0.x + a1.x) / 2f, (a0.y + a1.y) / 2f, zc) + rot * new Vector3(0f, -0.1f, 0f), rot);
                    go.AddComponent<BoxCollider>().size = new Vector3(len + 0.05f, 0.2f, width); go.isStatic = true;
                }
                // mặt bậc sau khi hạ: 5,4 ở đầu trên (x 73,7) → 0,6 ở chân (x 82,7); chiếu nghỉ B_1 ở 5,7
                float floorY = sb2.min.y + 0.03f;        // sàn hành lang khu ngầm ≈ 0,93
                Ramp("StairRamp_Upper", new Vector2(sb2.min.x - 0.3f, 5.62f), new Vector2(79.0f, 2.55f));
                Ramp("StairRamp_Lower", new Vector2(79.0f, 2.55f), new Vector2(81.3f, floorY));
                var flat = new GameObject("StairRamp_Foot"); flat.transform.SetParent(parent);
                flat.transform.position = new Vector3((81.3f + sb2.max.x) / 2f, floorY - 0.1f, zc);
                flat.AddComponent<BoxCollider>().size = new Vector3(sb2.max.x - 81.3f + 0.4f, 0.2f, width); flat.isStatic = true;
            }
            log.Add($"Hale stairwell opened: stair2 ramp {(st2 != null ? "ok" : "MISSING")}; wall {(wallFound ? "replaced by header" : "NOT FOUND")}; floor tile {b.min:F1}-{b.max:F1} split around x[{hole.xMin},{hole.xMax}] z[{hole.yMin},{hole.yMax}]");
        }

        /// <summary>
        /// Map gốc có vài cây đèn bàn chao vải (Prop_Lamp_*) đặt thẳng trên mặt đất ngoài trời — nhìn như rơi vãi. Gỡ những cây có đáy
        /// sát mặt đất (sàn biệt thự cao hơn ~0,9 m nên đèn trên bàn/sàn trong nhà không bị đụng tới).
        /// </summary>
        static void RemoveGroundLamps()
        {
            const float GroundY = 10f; // mặt đất ngoài trời của map (BW_GroundCollider)
            var map = GameObject.Find("Map");
            if (map == null) return;
            int n = 0;
            foreach (var t in map.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name.StartsWith("Prop_Lamp_")).ToArray())
            {
                if (t == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) && PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) continue;
                if (!WorldBounds(t, out var b) || b.min.y > GroundY + 0.35f) continue;
                Object.DestroyImmediate(t.gameObject); n++;
            }
            log.Add($"Ground table lamps removed: {n}");
        }

        /// <summary>
        /// Bụi DecoBush_* của Flooded Grounds là khối hàng rào đặc (texture không có alpha) nên nhìn như cục rêu (ghi chú sửa map):
        /// thay mỗi khối bằng cụm bụi cây thật (TreeCreator_Bush_A) + đá cuội, hoặc cụm đá — xác định theo vị trí (dựng lại vẫn y hệt).
        /// </summary>
        static void ReplaceHedgeLumps()
        {
            const string nat = "Assets/ThirdParty/Flooded_Grounds/Prefabs/Nature/";
            var bush = AssetDatabase.LoadAssetAtPath<GameObject>(nat + "Trees/TreeCreator_Bush_A.prefab");
            var rocks = new[] { "CobbleRock_A", "CobbleRock_C", "CobbleRock_D" }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(nat + "Rocks/" + n + ".prefab")).Where(g => g != null).ToArray();
            var boulder = AssetDatabase.LoadAssetAtPath<GameObject>(nat + "Rocks/Rock_A.prefab");
            if (bush == null || rocks.Length == 0) { log.Add("WARN hedge replacement prefabs missing"); return; }
            var group = new GameObject("BW_HedgeReplacements").transform;
            group.SetParent(root);
            var lumps = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
                .Where(t => { var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject); return src != null && src.name.StartsWith("DecoBush"); })
                .ToList();
            int nb = 0, nr = 0;
            GameObject Put(GameObject pf, Vector3 pos, float scale, float yaw)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, group);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                go.transform.localScale = Vector3.one * scale;
                return go;
            }
            foreach (var t in lumps)
            {
                if (!WorldBounds(t, out var b)) { Object.DestroyImmediate(t.gameObject); continue; }
                var rnd = new System.Random(Mathf.RoundToInt(b.center.x * 73f + b.center.z * 131f));
                float R(float lo, float hi) => lo + (float)rnd.NextDouble() * (hi - lo);
                float ground = b.min.y;
                float half = Mathf.Min(b.extents.x, b.extents.z);
                bool rocky = rnd.NextDouble() < 0.33;
                int count = Mathf.Clamp(Mathf.RoundToInt(half / 2.5f), 2, 4);
                for (int i = 0; i < count; i++)
                {
                    float ang = (i + R(0f, 0.6f)) / count * Mathf.PI * 2f;
                    var off = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * R(0.2f, 0.55f) * half;
                    var pos = new Vector3(b.center.x + off.x, ground, b.center.z + off.z);
                    if (rocky && boulder != null && i == 0) { Put(boulder, pos + Vector3.down * 0.5f, R(0.26f, 0.36f), R(0f, 360f)); nr++; }
                    else if (rocky) { Put(rocks[rnd.Next(rocks.Length)], pos + Vector3.down * 0.2f, R(1.1f, 1.8f), R(0f, 360f)); nr++; }
                    else { Put(bush, pos, R(1.0f, 1.6f), R(0f, 360f)); nb++; }
                }
                if (!rocky)
                {
                    var pos = new Vector3(b.center.x + R(-0.5f, 0.5f) * half, ground - 0.25f, b.center.z + R(-0.5f, 0.5f) * half);
                    Put(rocks[rnd.Next(rocks.Length)], pos, R(0.9f, 1.4f), R(0f, 360f)); nr++;
                }
                Object.DestroyImmediate(t.gameObject);
            }
            log.Add($"Hedge lumps replaced: {lumps.Count} DecoBush -> {nb} bushes + {nr} rocks");
        }

        static void RemoveDemo()
        {
            foreach (var n in new[] { "Ghost" })
            {
                var g = GameObject.Find(n);
                if (g != null) { Object.DestroyImmediate(g); log.Add("Removed demo " + n); }
            }
            var nm = GameObject.Find("NavMesh_Manager");
            if (nm != null) Object.DestroyImmediate(nm);
            // Collider mặt đất phẳng (y=10) được thay bằng khối hộp để khoét lỗ cầu thang hầm
            var ground = GameObject.Find("Ground_North_Full");
            if (ground != null)
            {
                var mc = ground.GetComponent<MeshCollider>();
                var b = ground.GetComponent<Renderer>().bounds;
                if (mc != null) mc.enabled = false;
                var gc = new GameObject("BW_GroundCollider").transform;
                gc.SetParent(root);
                var hole = new Rect(69.0f, 24.6f, 5.9f, 1.8f);
                void G(string n, float x0, float x1, float z0, float z1)
                {
                    var go = new GameObject(n); go.transform.SetParent(gc);
                    // Mỏng 0.1 m: khối dày sẽ thành "trần" thấp trong đường hầm cầu thang hầm
                    go.transform.position = new Vector3((x0 + x1) / 2f, 9.95f, (z0 + z1) / 2f);
                    var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(x1 - x0, 0.1f, z1 - z0);
                    go.isStatic = true;
                }
                G("W", b.min.x, hole.xMin, b.min.z, b.max.z);
                G("E", hole.xMax, b.max.x, b.min.z, b.max.z);
                G("S", hole.xMin, hole.xMax, b.min.z, hole.yMin);
                G("N", hole.xMin, hole.xMax, hole.yMax, b.max.z);
                log.Add("Ground collider replaced (hole for cellar)");
            }
        }

        // =====================================================================
        // Cửa: chuyển cánh Villa1_Door_* có sẵn thành DoorInteractable
        class DoorSet
        {
            public DoorInteractable frontA, frontB, stair;
            public List<DoorInteractable> all = new List<DoorInteractable>();
        }

        static readonly float[] xLines = { 66.7f, 78.7f, 82.7f, 94.7f, 102.7f, 106.7f, 110.7f };

        static DoorSet ConvertDoors()
        {
            var set = new DoorSet();
            var group = new GameObject("BW_Doors").transform;
            group.SetParent(root);
            var leaves = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Villa1_Door") && t.position.x > 60 && t.position.x < 116 && t.position.z > 4 && t.position.z < 31
                         || t.name.StartsWith("Villa1_Door") && InHale(t.position)) // cửa Nhà Hale (Villa2), kể cả cửa đầu cầu thang xuống hầm
                .ToList();
            var kept = new List<Transform>();
            foreach (var l in leaves)
            {
                if (kept.Any(k => Vector3.Distance(k.position, l.position) < 0.2f)) { Object.DestroyImmediate(l.gameObject); continue; }
                kept.Add(l);
            }
            var clipOpen = GB.FindClip("wood_creak_01"); var clipClose = GB.FindClip("wood_creak_02"); var clipLocked = GB.FindClip("wood_creak_03");
            foreach (var l in kept)
            {
                bool onXLine = xLines.Any(x => Mathf.Abs(l.position.x - x) < 0.4f);
                float yaw = l.eulerAngles.y;
                float closed = InHale(l.position) ? Mathf.Round(yaw / 90f) * 90f : onXLine ? Nearest(yaw, 90f, 270f) : Nearest(yaw, 0f, 180f);
                var pivot = new GameObject("Door_" + kept.IndexOf(l)).transform;
                pivot.SetParent(group);
                pivot.SetPositionAndRotation(l.position, Quaternion.Euler(0, closed, 0));
                l.SetParent(pivot, true);
                l.localRotation = Quaternion.identity;
                l.localPosition = Vector3.zero;
                if (l.GetComponent<Collider>() is MeshCollider mc) mc.convex = false;
                var door = pivot.gameObject.AddComponent<DoorInteractable>();
                door.SetClips(clipOpen, clipClose, clipLocked);
                pivot.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                var c = l.GetComponentInChildren<Renderer>().bounds.center;
                string id = $"Door_{Mathf.RoundToInt(c.x)}_{Mathf.RoundToInt(c.y)}_{Mathf.RoundToInt(c.z)}";
                pivot.name = id;
                // Vai trò theo vị trí ô cửa
                bool gf = c.y < 16f;
                if (gf && Mathf.Abs(c.z - 7.5f) < 0.6f) // cửa chính đôi
                {
                    door.Configure(id, false, "", "prompt.main_door_locked", "");
                    if (set.frontA == null) set.frontA = door; else set.frontB = door;
                }
                else if (gf && Mathf.Abs(c.x - 94.7f) < 0.6f && c.z > 18f)
                {
                    door.Configure(id, true, "key_upstairs", "prompt.stair_door_locked", "key.upstairs");
                    set.stair = door;
                }
                else if (gf && Mathf.Abs(c.z - 15.5f) < 0.6f && c.x > 94f)
                    door.Configure(id, true, "", "prompt.door_stuck", "");
                else if (Mathf.Abs(c.z - 27.5f) < 0.7f) // cửa sau / ban công
                    door.Configure(id, true, "", "prompt.locked_outside", "");
                else
                    door.Configure(id, false, "", "prompt.locked", "");
                set.all.Add(door);
            }
            if (set.frontA != null && set.frontB != null) { set.frontA.SetLinked(set.frontB); set.frontB.SetLinked(set.frontA); }
            log.Add($"Doors converted: {set.all.Count} (front={(set.frontA != null)}/{(set.frontB != null)} stair={(set.stair != null)})");
            return set;
        }

        /// <summary>Khu Nhà Hale (Villa2) trên mặt phẳng XZ.</summary>
        static bool InHale(Vector3 p) => p.x > 58f && p.x < 118f && p.z > -105f && p.z < -40f && p.y > 8f;

        static float Nearest(float yaw, float a, float b)
        {
            float da = Mathf.Abs(Mathf.DeltaAngle(yaw, a)), db = Mathf.Abs(Mathf.DeltaAngle(yaw, b));
            return da <= db ? a : b;
        }

        // =====================================================================
        // Tầng 2: chia phòng bằng mảnh tường gốc Wall_Int_A (đặc) / Wall_Int_B (có ô cửa), lưới 4 m
        // Quy tắc pivot: rotY 0 → đoạn đi +x; 90 → -z; 180 → -x; 270 → +z (pivot ở đầu đoạn)
        static void BuildFloor2Partitions()
        {
            var g = new GameObject("BW_Floor2_Partitions").transform;
            g.SetParent(root);
            // Gỡ vách cũ cắt hành lang vòng phía đông nam + lan can phía đông lỗ cầu thang (thay bằng tường)
            int removed = 0;
            foreach (Transform t in GameObject.Find("Map").transform.Cast<Transform>().ToArray())
            {
                var s = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                string n = s != null ? s.name : t.name;
                var p = t.position;
                bool wallZ115 = n.StartsWith("Villa1_Wall_Int") && Mathf.Abs(p.y - F2) < 0.5f && Mathf.Abs(p.z - 11.5f) < 0.3f && (Mathf.Abs(p.x - 98.7f) < 0.3f || Mathf.Abs(p.x - 102.7f) < 0.3f);
                bool railE = n.StartsWith("Villa1_Deco_Handrail1_Mid") && Mathf.Abs(p.y - F2) < 0.5f && Mathf.Abs(p.x - 106.7f) < 0.3f && p.z > 12f && p.z < 23f;
                if (wallZ115 || railE) { Object.DestroyImmediate(t.gameObject); removed++; }
            }
            var A = P(V1 + "Villa1_Wall_Int_A.prefab");
            var B = P(V1 + "Villa1_Wall_Int_B.prefab");
            void W(GameObject pf, float x, float z, float rot) => Place(pf, g, new Vector3(x, F2, z), rot);
            // Cánh tây: Trẻ Em z[19.5,27.5] | Phòng Thờ z[15.5,19.5] | Gia Nhân z[7.5,15.5]
            foreach (var x in new[] { 66.7f, 70.7f, 74.7f }) { W(A, x, 19.5f, 0); W(A, x, 15.5f, 0); }
            // Ngủ Chủ Nhân x[102.7,110.7] z[7.5,11.5]: cửa ra hành lang vòng (x=102.7, z 9.5)
            W(B, 102.7f, 7.5f, 270);
            // Ngủ ↔ Thư Viện (z=11.5, x 108.7)
            W(B, 106.7f, 11.5f, 0);
            // Thư Viện x[106.7,110.7] z[11.5,23.5]: tường ngăn với lỗ cầu thang
            foreach (var z in new[] { 11.5f, 15.5f, 19.5f }) W(A, 106.7f, z, 270);
            // Thư Viện ↔ Khách Trọ (z=23.5, x 108.7)
            W(B, 106.7f, 23.5f, 0);
            // Khách Trọ x[106.7,110.7] z[23.5,27.5]: cửa ra chiếu nghỉ đầu cầu thang (x=106.7, z 25.5)
            W(B, 106.7f, 23.5f, 270);

            // Cánh cửa mới cho các ô cửa Wall_Int_B vừa thêm (Villa1_Door_A, cánh trải về -x cục bộ)
            var leaf = P(V1 + "Villa1_Door_A.prefab");
            var dg = GameObject.Find("BW_Doors").transform;
            void D(string id, Vector3 center, float rot)
            {
                var right = Quaternion.Euler(0, rot, 0) * Vector3.right;
                var pivot = new GameObject(id).transform;
                pivot.SetParent(dg);
                pivot.SetPositionAndRotation(center + right * 0.78f, Quaternion.Euler(0, rot, 0));
                var l = (GameObject)PrefabUtility.InstantiatePrefab(leaf, pivot);
                l.transform.localPosition = Vector3.zero; l.transform.localRotation = Quaternion.identity;
                var door = pivot.gameObject.AddComponent<DoorInteractable>();
                door.Configure(id, false, "", "prompt.locked", "");
                door.SetClips(GB.FindClip("wood_creak_01"), GB.FindClip("wood_creak_02"), GB.FindClip("wood_creak_03"));
                pivot.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
            D("Door_NguChuNhan", new Vector3(102.7f, F2, 9.5f), 270);
            D("Door_Ngu_ThuVien", new Vector3(108.7f, F2, 11.5f), 0);
            D("Door_ThuVien_KhachTro", new Vector3(108.7f, F2, 23.5f), 0);
            D("Door_KhachTro", new Vector3(106.7f, F2, 25.5f), 270);
            log.Add($"Floor2 partitions built (removed {removed} old pieces)");
        }

        // =====================================================================
        static void BuildExteriorBlockers()
        {
            var g = new GameObject("BW_ExteriorBlockers").transform;
            g.SetParent(root);
            // Khe hở tường đông phòng cầu thang + giới hạn sân (Luật Giữ Mồi; Phase 3 thay bằng sương mù)
            void B(string n, Vector3 c, Vector3 s)
            {
                var go = new GameObject(n); go.transform.SetParent(g); go.transform.position = c;
                go.AddComponent<BoxCollider>().size = s; go.isStatic = true;
            }
            B("Block_EastGap", new Vector3(110.9f, 13.5f, 21.5f), new Vector3(0.6f, 5f, 4.2f));
            // Ranh giới (ghi chú sửa map): vòng đỏ = vùng chơi, ra ngoài sương dày dần, tới vòng xanh thì bị bắt (FogBoundary).
            // Tường chỉ là lưới an toàn đặt ngoài vòng xanh 4 m (bình thường người chơi đã bị bắt trước khi chạm tới).
            var cfg = FogConfig();
            var a = cfg.playArea; float o = cfg.caughtAt + 4f;
            float cx = a.center.x, cz = a.center.y, w = a.width + 2f * o, d = a.height + 2f * o;
            B("Bound_W", new Vector3(a.xMin - o, 14f, cz), new Vector3(1f, 12f, d));
            B("Bound_E", new Vector3(a.xMax + o, 14f, cz), new Vector3(1f, 12f, d));
            B("Bound_N", new Vector3(cx, 14f, a.yMax + o), new Vector3(w, 12f, 1f));
            B("Bound_S", new Vector3(cx, 14f, a.yMin - o), new Vector3(w, 12f, 1f));
            var fb = new GameObject("BW_FogBoundary").AddComponent<Blackwood.Horror.FogBoundary>();
            fb.transform.SetParent(g);
            fb.Configure(cfg, BlackwoodAudioSynth.Load("amb_wind_howl_loop"), BlackwoodAudioSynth.Load("sfx_heartbeat_fast"));
            log.Add($"Fog boundary: play area x[{a.xMin},{a.xMax}] z[{a.yMin},{a.yMax}], caught at +{cfg.caughtAt} m, safety walls at +{o} m");
        }

        const string FogConfigPath = "Assets/BlackwoodManor/Data/Configs/FogBoundaryConfig.asset";

        /// <summary>Cấu hình dải sương (tạo mặc định nếu chưa có; người trong nhóm chỉnh trực tiếp trong asset).</summary>
        static Blackwood.Horror.FogBoundaryConfig FogConfig()
        {
            var c = AssetDatabase.LoadAssetAtPath<Blackwood.Horror.FogBoundaryConfig>(FogConfigPath);
            if (c == null)
            {
                BlackwoodDataBuilder.EnsureFolder("Assets/BlackwoodManor/Data/Configs");
                c = ScriptableObject.CreateInstance<Blackwood.Horror.FogBoundaryConfig>();
                AssetDatabase.CreateAsset(c, FogConfigPath);
                AssetDatabase.SaveAssets();
            }
            return c;
        }

        // =====================================================================
        // Nắp hầm trong Nhà Bếp (ô sàn x[70.7,74.7] z[23.5,27.5]) + hầm dời từ greybox
        static readonly Vector3 CellarOrigin = new Vector3(65.2f, GF, 20.3f);

        static void BuildKitchenHatchAndCellar()
        {
            var k = new GameObject("BW_Kitchen_Hatch").transform;
            k.SetParent(root);
            // Gỡ ô sàn 4×4 dưới nắp hầm
            foreach (Transform t in GameObject.Find("Map").transform.Cast<Transform>().ToArray())
            {
                var s = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                string n = s != null ? s.name : t.name;
                if (!n.StartsWith("Villa1_Floor")) continue;
                var r = t.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                var b = r.bounds;
                if (Mathf.Abs(b.max.y - GF) < 0.3f && (b.Contains(new Vector3(72.7f, b.center.y, 25.5f)) || b.Contains(new Vector3(68.7f, b.center.y, 25.5f))))
                { Object.DestroyImmediate(t.gameObject); log.Add("Removed floor tile under hatch " + b.center.ToString("F1")); }
            }
            // Lấp lại phần ô sàn quanh lỗ x[70.7,74.7] z[24.7,26.3]
            var floorMat = wallMat;
            // Lỗ cầu thang kéo dài x[68.7,74.7] (đủ khoảng trống đầu khi xuống dốc); 2 m phía tây che bằng tấm sàn thuộc nắp hầm
            GB.Box(k, "Floor_S", new Vector3(70.7f, GF - 0.1f, 24.1f), new Vector3(8f, 0.2f, 1.2f), floorMat);
            GB.Box(k, "Floor_N", new Vector3(70.7f, GF - 0.1f, 26.9f), new Vector3(8f, 0.2f, 1.2f), floorMat);
            GB.Box(k, "Floor_W", new Vector3(67.7f, GF - 0.1f, 25.5f), new Vector3(2f, 0.2f, 1.6f), floorMat);
            GB.Box(k, "Floor_E", new Vector3(74.6f, GF - 0.1f, 25.5f), new Vector3(0.2f, 0.2f, 1.6f), floorMat);
            // Nắp hầm (model Blender) + 5 xích
            var closed = new GameObject("CellarHatch_Closed").transform;
            closed.SetParent(k);
            var lid = Place(Model("BW_NapHam"), closed, new Vector3(72.6f, GF - 0.02f, 25.5f), 0, 1f, "NapHam");
            if (lid != null) lid.transform.localScale = new Vector3(4.0f / 4.4f, 1f, 1f);
            var lidCol = closed.gameObject.AddComponent<BoxCollider>();
            lidCol.center = closed.InverseTransformPoint(new Vector3(72.7f, GF - 0.05f, 25.5f));
            lidCol.size = new Vector3(4.0f, 0.12f, 1.7f);
            closed.gameObject.AddComponent<InfoInteractable>().Configure("prompt.chains", "msg.chains");
            GB.Box(closed, "HatchCover_West", new Vector3(69.7f, GF - 0.1f, 25.5f), new Vector3(2f, 0.2f, 1.6f), floorMat);
            for (int i = 0; i < 5; i++)
            {
                var ch = Place(Model("BW_Xich"), closed, new Vector3(71.1f + i * 0.8f, GF + 0.05f, 26.2f), 0, 1f, "Chain_" + (i + 1));
                if (ch != null) ch.transform.rotation = Quaternion.Euler(-58f, 0, 0);
            }
            var open = new GameObject("CellarHatch_Open").transform;
            open.SetParent(k);
            var lidOpen = Place(Model("BW_NapHam"), open, new Vector3(72.6f, GF + 0.85f, 26.35f), 0, 1f, "NapHam_Open");
            if (lidOpen != null) { lidOpen.transform.localScale = new Vector3(4.0f / 4.4f, 1f, 1f); lidOpen.transform.rotation = Quaternion.Euler(-80, 0, 0); }
            var fa = k.gameObject.AddComponent<FlagActivator>();
            fa.Configure(StoryFlag.CellarOpened, new[] { open.gameObject }, new[] { closed.gameObject });

            // Hầm: dựng bằng greybox ở gốc tọa độ rồi dời tới dưới Nhà Bếp
            var cellarParent = new GameObject("BW_CellarRoot").transform;
            cellarParent.SetParent(root);
            GB.BuildCellar(cellarParent);
            var cellar = cellarParent.Find("Cellar");
            // Tường đường hầm chỉ cao tới mặt đất (y=10 thế giới = -1 cục bộ) để không trồi lên sân
            foreach (var n in new[] { "StairTunnel_WallS", "StairTunnel_WallN" })
            {
                var w = cellar.Find(n);
                if (w == null) continue;
                w.localScale = new Vector3(w.localScale.x, 9f, w.localScale.z);
                w.position = new Vector3(w.position.x, -10f + 4.5f, w.position.z);
            }
            // Trần đường hầm (phần ngoài nhà) để không nhìn xuyên mặt đất
            // Trần chỉ phủ đoạn nằm ngoài nhà, đủ thấp hơn mặt đất (y thế giới 9.88–9.98) và bắt đầu từ chỗ đầu người chơi đã dưới 9.0
            GB.Box(cellar, "StairTunnel_Ceiling", new Vector3(-1.0f, -1.07f, 5.2f), new Vector3(8.6f, 0.1f, 2.0f), GB.mStone);
            cellarParent.position = CellarOrigin;
            // Vật liệu đá đẹp hơn cho hầm
            var stone = FindMaterial("BLD_Villa1_Base") ?? FindMaterial("Rock") ?? GB.mStone;
            foreach (var r in cellar.GetComponentsInChildren<MeshRenderer>())
                if (r.sharedMaterial == GB.mStone) r.sharedMaterial = stone;
            // Đồ sảnh tế: thay khối xám bằng model Blender
            ReplaceWithModel(cellar, "VacMauDen", "BW_VacMau", 0f, 0.0f);
            ReplaceWithModel(cellar, "AnDong_Placeholder", "BW_Relic", 0f, 0.25f); // Khối Cổ Vật obsidian lơ lửng trên vạc
            // Khối giữ chỗ màu vàng của greybox trên vách hành lang (xương sọ thật do BlackwoodHorrorBuilder đặt) → ẩn
            var bonesPh = cellar.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Bones_Wall");
            if (bonesPh != null && bonesPh.GetComponent<Renderer>() != null) bonesPh.GetComponent<Renderer>().enabled = false;
            var chair = cellar.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GheGoMun");
            if (chair != null)
            {
                var ch = Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/ChairLeather.prefab"), chair.parent, chair.position - Vector3.up * 0.5f, 0, 1f, "GheGoMun");
                Object.DestroyImmediate(chair.gameObject);
            }
            log.Add("Cellar moved under kitchen, origin " + CellarOrigin);
        }

        static void ReplaceWithModel(Transform parentSearch, string placeholder, string model, float yaw, float yOffset)
        {
            var ph = parentSearch.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == placeholder);
            if (ph == null) return;
            var b = ph.GetComponent<Renderer>() != null ? ph.GetComponent<Renderer>().bounds : new Bounds(ph.position, Vector3.one);
            var go = Place(Model(model), ph.parent, new Vector3(b.center.x, b.min.y + yOffset, b.center.z), yaw, 1f, placeholder);
            if (go != null)
            {
                var col = ph.GetComponent<Collider>();
                if (col != null) { var bc = go.AddComponent<BoxCollider>(); var mb = Bounds(go); bc.center = go.transform.InverseTransformPoint(mb.center); bc.size = mb.size; }
            }
            Object.DestroyImmediate(ph.gameObject);
        }

        static Bounds Bounds(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one * 0.1f);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        // =====================================================================
        // Đồ đạc + vật phẩm theo phòng
        static void PlaceContent(DoorSet doors)
        {
            var c = new GameObject("BW_Content").transform;
            c.SetParent(root);
            var mPaper = AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_PaperOld.mat") ?? data.mats[10];

            // ---------- Phòng (nhãn)
            Room(c, "Room_SanhChinh", "Sảnh Chính", new Vector3(86.7f, GF, 17.5f), new Vector3(16, 7, 20));
            Room(c, "Room_PhongKhach", "Phòng Khách", new Vector3(72.7f, GF, 11.5f), new Vector3(12, 7, 8));
            Room(c, "Room_NhaBep", "Nhà Bếp", new Vector3(72.7f, GF, 21.5f), new Vector3(12, 7, 12));
            Room(c, "Room_PhongLamViec", "Phòng Làm Việc", new Vector3(102.7f, GF, 11.5f), new Vector3(16, 7, 8));
            Room(c, "Room_CauThang", "Phòng cầu thang", new Vector3(102.7f, GF, 21.5f), new Vector3(16, 7, 12));
            Room(c, "Room_HanhLangVong", "Hành lang vòng tầng 2", new Vector3(90.7f, F2, 17.5f), new Vector3(24, 7, 20));
            Room(c, "Room_TreEm", "Phòng Trẻ Em (Mộc)", new Vector3(72.7f, F2, 23.5f), new Vector3(12, 7, 8));
            Room(c, "Room_PhongTho", "Phòng Thờ Gia Tộc", new Vector3(72.7f, F2, 17.5f), new Vector3(12, 7, 4));
            Room(c, "Room_GiaNhan", "Phòng Gia Nhân (Thổ)", new Vector3(72.7f, F2, 11.5f), new Vector3(12, 7, 8));
            Room(c, "Room_NguChuNhan", "Phòng Ngủ Chủ Nhân (Hỏa)", new Vector3(106.7f, F2, 9.5f), new Vector3(8, 7, 4));
            Room(c, "Room_ThuVien", "Thư Viện Cổ (Kim)", new Vector3(108.7f, F2, 17.5f), new Vector3(4, 7, 12));
            Room(c, "Room_KhachTro", "Phòng Khách Trọ (Thủy)", new Vector3(108.7f, F2, 25.5f), new Vector3(4, 7, 4));

            // ---------- Sảnh
            var bp = GB.PickupBox(c, "Pickup_QuanBackpack", new Vector3(93.0f, GF + 0.25f, 23.6f), new Vector3(0.45f, 0.5f, 0.3f), "item.backpack",
                rewards: new[] { StoryFlag.GotQuanBackpack, StoryFlag.HasCrowbar },
                sources: new NotebookSource[] { data.sources["TAPE_1"], data.sources["DOC_Now_TheQuan"] }, hint: "hint.backpack");
            SetMat(bp.gameObject, AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_ClothBeige.mat"));
            // Balo leo núi thật (Blender) thay khối hộp: hộp chỉ còn làm vùng tương tác
            var bpModel = Model("BW_Backpack");
            if (bpModel != null)
            {
                foreach (var r in bp.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
                var bpm = (GameObject)PrefabUtility.InstantiatePrefab(bpModel, bp.transform);
                bpm.transform.position = new Vector3(93.0f, GF, 23.6f);
                bpm.transform.rotation = Quaternion.Euler(-8f, 215f, 4f);
                var ls = bp.transform.lossyScale;
                bpm.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
                bpm.name = "BackpackModel";
            }
            var bb = GB.Readable(c, "Doc_BienBan2009", new Vector3(80.0f, GF + 1.7f, 7.95f), new Vector3(0.32f, 0.42f, 0.01f), "DOC_2009_BienBan");
            SetMat(bb.gameObject, mPaper);
            // Cửa sổ sảnh bị đóng đinh (Kết ẩn: nạy bằng xà beng)
            var win = new GameObject("HallWindow_Pryable").transform;
            win.SetParent(c); win.position = new Vector3(92.7f, GF + 2.4f, 7.72f);
            var wood = AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_WoodDark.mat") ?? GB.mDoor;
            for (int i = 0; i < 4; i++)
            {
                var plank = GB.Box(win, "Plank_" + i, win.position + new Vector3(0, -0.9f + i * 0.6f, 0), new Vector3(1.9f, 0.18f, 0.04f), wood, false);
                plank.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1 : -1) * Random.Range(3f, 9f));
            }
            var wcol = win.gameObject.AddComponent<BoxCollider>(); wcol.size = new Vector3(1.8f, 2.4f, 0.2f);
            win.gameObject.AddComponent<Blackwood.Puzzles.PryableWindow>().Configure(Sfx("sfx_window_pry"));

            GB.PickupBox(c, "Pickup_Battery_Hall", new Vector3(84.2f, GF + 0.05f, 9.0f), new Vector3(0.05f, 0.1f, 0.05f), "item.battery_d")
                .SetCell(Blackwood.Items.CellType.D, 1);

            // ---------- Phòng Khách: ảnh gia tộc + bảng đồng
            var portrait = Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Painting_A.prefab"), c, new Vector3(66.95f, GF + 2.6f, 11.5f), 90f, 1.6f, "AnhGiaToc_Trinh");
            var plaque = GB.Readable(c, "Doc_BangDong1921", new Vector3(67.0f, GF + 1.35f, 11.5f), new Vector3(0.03f, 0.22f, 0.5f), "DOC_1921_BangDong");
            SetMat(plaque.gameObject, AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_Bronze.mat"));

            // ---------- Nhà Bếp: bàn tiệc 1978
            var table = Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_LargeTable_A.prefab"), c, new Vector3(71.2f, GF, 19.8f), 0f, 1f, "BanTiec1978");
            float tableTop = table != null ? Bounds(table).max.y : GF + 0.8f;
            var tb = table != null ? Bounds(table) : new Bounds(new Vector3(71.2f, GF + 0.4f, 19.8f), new Vector3(2.4f, 0.8f, 1.2f));
            bool alongX = tb.size.x >= tb.size.z;
            for (int i = 0; i < 6; i++)
            {
                float t = (i % 3 - 1) * 0.8f; int side = i < 3 ? -1 : 1;
                var pos = alongX ? new Vector3(tb.center.x + t, GF, tb.center.z + side * (tb.extents.z + 0.45f)) : new Vector3(tb.center.x + side * (tb.extents.x + 0.45f), GF, tb.center.z + t);
                float yaw = alongX ? (side < 0 ? 0f : 180f) : (side < 0 ? 90f : 270f);
                var chair = Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Chair_A.prefab"), c, pos, yaw + Random.Range(-14f, 14f), 1f, "Ghe_" + i);
                if (i == 4 && chair != null) chair.transform.rotation = Quaternion.Euler(0, yaw + 35f, 82f); // ghế đổ
            }
            string[] dishes = { "Plate", "Plate_Broken", "Plate", "Mug", "Plate", "Kettle", "Plate_Broken", "Mug" };
            for (int i = 0; i < dishes.Length; i++)
            {
                float t = -0.9f + i * 0.26f;
                var pos = alongX ? new Vector3(tb.center.x + t, tableTop, tb.center.z + ((i % 2) * 2 - 1) * 0.25f) : new Vector3(tb.center.x + ((i % 2) * 2 - 1) * 0.25f, tableTop, tb.center.z + t);
                Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/" + dishes[i] + ".prefab"), c, pos, Random.Range(0, 360f), 1f, "Dish_" + i);
            }
            var thiep = GB.Readable(c, "Doc_ThiepTanGia1978", new Vector3(tb.center.x - 0.5f, tableTop + 0.01f, tb.center.z), new Vector3(0.2f, 0.01f, 0.14f), "DOC_1978_ThiepTanGia");
            SetMat(thiep.gameObject, mPaper);
            var dithu = GB.Readable(c, "Doc_DiThuLam1996", new Vector3(tb.center.x + 0.7f, tableTop + 0.01f, tb.center.z + 0.15f), new Vector3(0.22f, 0.01f, 0.3f), "DOC_1996_DiThuLam");
            SetMat(dithu.gameObject, mPaper);
            BuildHiddenInk(c);

            // ---------- Phòng Làm Việc: két sắt + bàn
            var safe = Place(Model("BW_KetSat"), c, new Vector3(109.9f, GF, 13.9f), 270f, 1f, "KetSat");
            if (safe != null) { var bc = safe.AddComponent<BoxCollider>(); var sb = Bounds(safe); bc.center = safe.transform.InverseTransformPoint(sb.center); bc.size = new Vector3(0.75f, 0.92f, 0.7f); }
            if (safe != null)
            {
                // Đồ trong két: Pickup không hình, két gọi Interact() khi người chơi lấy (SafeKeypad)
                var inside = new GameObject("SafeContents");
                inside.transform.SetParent(safe.transform, false);
                var pk = inside.AddComponent<Pickup>();
                pk.Configure("Pickup_SafeContents", "item.safe_placeholder");
                pk.SetRewards("key_upstairs", 0f, 0, new[] { StoryFlag.HasUpstairsKey },
                    new NotebookSource[] { data.sources["DOC_1924_SoBlackwood"], data.sources["DOC_1924_BanThietKeHam"] }, true, "");
                var kp = safe.AddComponent<Blackwood.Puzzles.SafeKeypad>();
                kp.Configure("1921", null, pk, Sfx("sfx_safe_tick"), Sfx("sfx_safe_open"), Sfx("sfx_safe_wrong"));
            }
            var desk = Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/TableKitchen.prefab"), c, new Vector3(101.5f, GF, 9.6f), 0f, 1f, "BanLamViec");
            float deskTop = desk != null ? Bounds(desk).max.y : GF + 0.8f;
            GB.PickupBox(c, "Pickup_MauBao1953", new Vector3(101.2f, deskTop + 0.01f, 9.6f), new Vector3(0.3f, 0.01f, 0.22f), "item.newspaper",
                sources: new NotebookSource[] { data.sources["DOC_1953_MauBao"] }, openDoc: true);
            GB.PickupBox(c, "Pickup_Film_Study", new Vector3(101.9f, deskTop + 0.03f, 9.4f), new Vector3(0.05f, 0.05f, 0.05f), "item.film", film: 6);
            GB.PickupBox(c, "Pickup_Tape2", new Vector3(109.0f, GF + 0.02f, 12.9f), new Vector3(0.1f, 0.02f, 0.065f), "item.tape",
                sources: new NotebookSource[] { data.sources["TAPE_2"] });
            // Đèn bàn = cây nến trên đế đồng (prefab antique_light là đèn chùm treo, gốc ở đỉnh → đặt lên bàn thì tụt xuống gầm)
            Place(Model("BW_Nen"), c, new Vector3(102.2f, deskTop, 9.9f), 0, 1f, "DenBan");

            // ---------- Tầng 2: 5 phòng Mắt Trận + Phòng Thờ
            // Trẻ Em (Mộc): tủ áo + giường + búp bê
            Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Cabinet_A.prefab"), c, new Vector3(67.3f, F2, 26.3f), 90f, 1f, "HidingSpot_Wardrobe_TreEm");
            Anchor(Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Bed_A.prefab"), c, new Vector3(72.5f, F2, 26.0f), 0f, 0.8f, "Giuong_TreEm"), maxZ: 27.2f, minX: 69.3f);
            Relic(c, 0, "BW_BupBe", new Vector3(68.3f, F2 + 0.01f, 25.2f), 110f, "item.relic_moc");
            // Gia Nhân (Thổ): giường sắt + tủ + lược
            Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/Bed.prefab"), c, new Vector3(69.0f, F2, 9.0f), 90f, 1f, "HidingSpot_Bed_GiaNhan");
            Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/Cupboard.prefab"), c, new Vector3(76.8f, F2, 8.1f), 180f, 1f, "HidingSpot_Cupboard_GiaNhan");
            var nightstand = Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_SmallTable_A.prefab"), c, new Vector3(67.6f, F2, 14.4f), 90f, 1f, "BanNho_GiaNhan");
            float nsTop = nightstand != null ? Bounds(nightstand).max.y : F2 + 0.7f;
            Relic(c, 2, "BW_Luoc", new Vector3(67.6f, nsTop + 0.01f, 14.4f), 30f, "item.relic_tho");
            // Phòng Thờ: bàn thờ dọc tường tây, 13 bài vị, 5 đài sen, nến
            BuildShrine(c);
            // Đồ vật dễ đổ ở hành lang tầng 2: xô ngã → tiếng động → Mrs. Peake nghi ngờ
            var noisy = new (string, Vector3)[] { ("Kettle", new Vector3(79.4f, F2 + 0.05f, 16.2f)), ("Mug", new Vector3(97.9f, F2 + 0.05f, 12.4f)),
                ("Plate", new Vector3(86.2f, F2 + 0.05f, 9.1f)), ("Mug", new Vector3(92.3f, F2 + 0.05f, 25.9f)), ("Kettle", new Vector3(97.8f, F2 + 0.05f, 22.6f)) };
            var clatter = new[] { Sfx("sfx_prop_clatter"), Sfx("sfx_prop_thud") };
            for (int i = 0; i < noisy.Length; i++)
            {
                var np = Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/" + noisy[i].Item1 + ".prefab"), c, noisy[i].Item2, Random.Range(0f, 360f), 1f, "Noisy_" + i);
                if (np == null) continue;
                np.isStatic = false;
                foreach (var t in np.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
                foreach (var col in np.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                var nb = Bounds(np); var bcol = np.AddComponent<BoxCollider>();
                bcol.center = np.transform.InverseTransformPoint(nb.center); bcol.size = Vector3.Max(nb.size, Vector3.one * 0.08f);
                var rb = np.AddComponent<Rigidbody>(); rb.mass = 0.6f; rb.interpolation = RigidbodyInterpolation.Interpolate;
                np.AddComponent<Blackwood.Interaction.NoisyProp>().Configure(clatter, 11f);
            }
            // Ngủ Chủ Nhân (Hỏa): giường + gương + tủ + hài thêu
            Anchor(Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Bed_B.prefab"), c, new Vector3(107.6f, F2, 9.4f), 270f, 1f, "HidingSpot_Bed_NguChuNhan"), maxX: 110.45f, minZ: 7.8f);
            Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/MirrorShelf.prefab"), c, new Vector3(103.3f, F2, 8.0f), 0f, 1f, "Guong_NguChuNhan");
            Anchor(Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_Cabinet_B.prefab"), c, new Vector3(104.6f, F2, 8.2f), 0f, 1f, "HidingSpot_Wardrobe_NguChuNhan"), minZ: 7.85f);
            Relic(c, 4, "BW_HaiTheu", new Vector3(105.0f, F2 + 0.01f, 10.6f), 200f, "item.relic_hoa");
            // Thư Viện (Kim): kệ sách + búa
            for (int i = 0; i < 3; i++) Place(P("Assets/ThirdParty/ZNS3D/Prefabs/bookshelf.prefab"), c, new Vector3(110.25f, F2, 13.6f + i * 3.6f), 270f, 1f, "KeSach_" + i);
            Relic(c, 3, "BW_Bua", new Vector3(107.8f, F2 + 0.02f, 17.8f), 75f, "item.relic_kim");
            // Khách Trọ (Thủy): giường + bàn + huyết thư
            Anchor(Place(P("Assets/ThirdParty/Abandoned_Asylum/Prefabs/Bed.prefab"), c, new Vector3(109.3f, F2, 25.8f), 90f, 1f, "HidingSpot_Bed_KhachTro"), maxX: 110.45f, maxZ: 27.25f);
            var gtable = Place(P("Assets/ThirdParty/Flooded_Grounds/Prefabs/Props/Prop_SmallTable_A.prefab"), c, new Vector3(107.6f, F2, 24.3f), 0f, 1f, "Ban_KhachTro");
            float gtTop = gtable != null ? Bounds(gtable).max.y : F2 + 0.7f;
            Relic(c, 1, "BW_BaiVi", new Vector3(107.6f, gtTop + 0.01f, 24.3f), 0f, "item.relic_thuy", paperInstead: mPaper);
            log.Add("Content placed");
        }

        // =====================================================================
        /// <summary>
        /// Rà soát vật lơ lửng sau khi dựng xong: giấy dán cửa/tường áp sát bề mặt + đinh ghim, ván đóng cửa sổ
        /// áp vào mặt tường + đinh, giấy tờ dùng texture chữ viết tay cũ thay vì mặt trơn.
        /// </summary>
        static void FixPlacement()
        {
            Physics.SyncTransforms();
            var c = root.Find("BW_Content");
            if (c == null) return;
            var paper = PaperNoteMat();
            foreach (var rd in c.GetComponentsInChildren<ReadableDocument>(true))
            {
                var mr = rd.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.name.Contains("Paper")) mr.sharedMaterial = paper;
            }
            var doc = c.Find("Doc_BienBan2009");
            if (doc != null && SnapToSurface(doc, Vector3.back, 0.005f, out var docHit))
            {
                doc.rotation = Quaternion.Euler(0f, 0f, -3.5f);
                Nail(doc, doc.position + Vector3.up * 0.18f + Vector3.forward * 0.006f, Vector3.back);
                // Dán lên mặt trong cánh cửa chính → phải là con của bản lề, nếu không cửa mở thì tờ giấy đứng giữa khung cửa
                var leaf = docHit != null ? docHit.GetComponentInParent<DoorInteractable>() : null;
                if (leaf != null) doc.SetParent(leaf.transform, true);
                // Bỏ cờ Static (do GB.Readable đặt): vật Static bị gộp lưới (static batching) lúc chạy game nên vẫn vẽ ở chỗ cũ
                // dù cánh cửa đã xoay — tờ giấy + đinh "lơ lửng" giữa khung cửa
                foreach (var t in doc.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                log.Add("Doc_BienBan2009 -> " + doc.position.ToString("F3") + (leaf != null ? " (gắn vào " + leaf.name + ")" : " (KHÔNG thấy cánh cửa)"));
            }
            // Model Blender có tâm ở giữa vật: đặt theo tâm tại mặt sàn/bàn là lún nửa dưới (búp bê chỉ ló đầu, két chìm nửa).
            // Hạ/nâng từng món cho đáy chạm đúng mặt đỡ. Búa của Thomas nằm nghiêng trên sàn thay vì cắm đứng.
            var hammer = FindDeep(root, "Relic_Kim");
            if (hammer != null) hammer.rotation = Quaternion.Euler(0f, 75f, 90f);
            // Đồ nhặt nhỏ: thay hộp giữ chỗ bằng model Blender (hộp chỉ còn làm vùng tương tác, như ba lô)
            void SwapModel(string pickup, string model, float yaw)
            {
                var pk = FindDeep(root, pickup); var mdl = Model(model);
                if (pk == null || mdl == null) { log.Add("WARN: thiếu " + pickup + " / " + model); return; }
                var box = pk.GetComponent<Renderer>();
                var bottom = box != null ? new Vector3(box.bounds.center.x, box.bounds.min.y, box.bounds.center.z) : pk.position;
                foreach (var r in pk.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(mdl, pk);
                g.transform.SetPositionAndRotation(bottom, Quaternion.Euler(0f, yaw, 0f));
                var ls = pk.lossyScale;
                g.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
                g.name = model + "_Model";
                foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            SwapModel("Pickup_Battery_Hall", "BW_Battery", 25f);
            SwapModel("Pickup_Film_Study", "BW_FilmRoll", 35f);
            SwapModel("Pickup_Tape2", "BW_Cassette", 20f);
            SwapModel("Pickup_Tape3", "BW_Cassette", -35f);
            SwapModel("Pickup_MauBao1953", "BW_Newspaper", 8f);
            // Pin dự phòng rải khắp nhà (mỗi dụng cụ một loại; pin của dụng cụ nhân vật không mang sẽ tự ẩn khi chơi)
            var cellsPlaced = new List<string>();
            void Cell(string id, Vector3 near, Blackwood.Items.CellType type, string nameKey, string model)
            {
                if (!NavMesh.SamplePosition(near, out var hit, 2f, NavMesh.AllAreas)) { log.Add("WARN: không có sàn cho " + id); return; }
                var pos = hit.position;
                // Đặt sát mép tường/đồ đạc gần nhất cho tự nhiên (không nằm giữa phòng)
                if (NavMesh.FindClosestEdge(pos, out var edge, NavMesh.AllAreas) && edge.distance < 2.5f) pos = edge.position + edge.normal * 0.28f;
                var pk = GB.PickupBox(c, id, pos + Vector3.up * 0.05f, new Vector3(0.08f, 0.06f, 0.08f), nameKey);
                pk.SetCell(type, 1);
                SwapModel(id, model, Random.Range(0f, 360f));
                cellsPlaced.Add(id);
            }
            Cell("Pickup_CellD_Servant", new Vector3(71.8f, F2, 11.6f), Blackwood.Items.CellType.D, "item.battery_d", "BW_Battery");
            Cell("Pickup_CellD_Cellar", new Vector3(58.7f, 1.0f, 20.5f), Blackwood.Items.CellType.D, "item.battery_d", "BW_Battery");
            Cell("Pickup_CellAA_Study", new Vector3(100.5f, GF, 11.6f), Blackwood.Items.CellType.AA, "item.battery_aa", "BW_BatteryAA");
            Cell("Pickup_CellAA_Master", new Vector3(105.2f, F2, 11.8f), Blackwood.Items.CellType.AA, "item.battery_aa", "BW_BatteryAA");
            Cell("Pickup_CellAA_Cellar", new Vector3(58.0f, 1.0f, 17.5f), Blackwood.Items.CellType.AA, "item.battery_aa", "BW_BatteryAA");
            Cell("Pickup_PowerBank_Kitchen", new Vector3(71.5f, GF, 22.5f), Blackwood.Items.CellType.PhonePack, "item.powerbank", "BW_PowerBank");
            Cell("Pickup_PowerBank_Guest", new Vector3(106.5f, F2, 21.5f), Blackwood.Items.CellType.PhonePack, "item.powerbank", "BW_PowerBank");
            Cell("Pickup_CamPack_Library", new Vector3(108.0f, GF, 14.5f), Blackwood.Items.CellType.CamPack, "item.cam_pack", "BW_CamPack");
            Cell("Pickup_CamPack_Child", new Vector3(69.6f, F2, 22.8f), Blackwood.Items.CellType.CamPack, "item.cam_pack", "BW_CamPack");
            Cell("Pickup_CamPack_Cellar", new Vector3(59.4f, 1.0f, 19.0f), Blackwood.Items.CellType.CamPack, "item.cam_pack", "BW_CamPack");
            int settled = 0;
            foreach (var n in cellsPlaced) if (Settle(FindDeep(root, n))) settled++;
            foreach (var n in new[] { "KetSat", "Relic_Moc", "Relic_Tho", "Relic_Kim", "Relic_Hoa", "Relic_Thuy", "Pickup_Tape3", "Pickup_Tape2", "DenBan", "Pickup_QuanBackpack",
                                      "Pickup_Battery_Hall", "Pickup_Film_Study", "Pickup_MauBao1953" })
                if (Settle(FindDeep(root, n))) settled++;
            log.Add("Settled on surface: " + settled);
            var win = c.Find("HallWindow_Pryable");
            if (win != null)
            {
                // Mặt tường hiển thị hai bên khung cửa sổ (collider tường mỏng hơn mesh nên raycast vào mesh thật)
                var temp = new List<MeshCollider>();
                foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                    if (mf.sharedMesh != null && mf.name.Contains("Wall") && Vector3.Distance(mf.GetComponent<Renderer>().bounds.ClosestPoint(win.position), win.position) < 2f)
                    { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc); }
                Physics.SyncTransforms();
                float wallZ = float.MinValue;
                foreach (float dx in new[] { -1.25f, 1.25f })
                    foreach (var hit in Physics.RaycastAll(new Vector3(win.position.x + dx, win.position.y, win.position.z + 1.5f), Vector3.back, 3f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.collider is MeshCollider hm && temp.Contains(hm)) wallZ = Mathf.Max(wallZ, hit.point.z);
                foreach (var mc in temp) Object.DestroyImmediate(mc);
                Physics.SyncTransforms();
                if (wallZ > float.MinValue)
                {
                    var p = win.position; p.z = wallZ + 0.024f; win.position = p;
                    var plankMat = PlankMat();
                    foreach (Transform plank in win)
                    {
                        if (!plank.name.StartsWith("Plank_")) continue;
                        var mr = plank.GetComponent<MeshRenderer>(); if (mr != null) mr.sharedMaterial = plankMat;
                        foreach (float lx in new[] { -0.43f, 0.43f })
                            Nail(win, plank.TransformPoint(new Vector3(lx, 0f, -0.5f)) + Vector3.forward * 0.004f, Vector3.back);
                    }
                    log.Add("HallWindow planks -> wall z " + wallZ.ToString("F3"));
                }
            }
        }

        static Transform FindDeep(Transform parent, string name) =>
            parent == null ? null : parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        /// <summary>Dời vật theo trục Y để đáy (bounds các renderer đang bật) chạm mặt đỡ gần nhất bên dưới (bỏ qua chính nó và trigger).</summary>
        static bool Settle(Transform t)
        {
            if (t == null) return false;
            var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return false;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Physics.SyncTransforms();
            float best = float.MinValue;
            foreach (var off in new[] { Vector3.zero, new Vector3(b.extents.x * 0.5f, 0, 0), new Vector3(-b.extents.x * 0.5f, 0, 0), new Vector3(0, 0, b.extents.z * 0.5f), new Vector3(0, 0, -b.extents.z * 0.5f) })
                foreach (var h in Physics.RaycastAll(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z) + off, Vector3.down, b.size.y + 2f, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(t) && h.point.y <= b.max.y && h.point.y > best) best = h.point.y;
            if (best == float.MinValue) return false;
            t.position += Vector3.up * (best - b.min.y + 0.003f);
            return true;
        }

        static bool SnapToSurface(Transform t, Vector3 dir, float halfThick) => SnapToSurface(t, dir, halfThick, out _);

        static bool SnapToSurface(Transform t, Vector3 dir, float halfThick, out Collider surface)
        {
            surface = null;
            var hits = Physics.RaycastAll(t.position - dir * 0.6f, dir, 2f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !h.collider.transform.IsChildOf(t)).OrderBy(h => h.distance).ToArray();
            if (hits.Length == 0) return false;
            t.position = hits[0].point - dir * (halfThick + 0.002f);
            surface = hits[0].collider;
            return true;
        }

        static void Nail(Transform parent, Vector3 pos, Vector3 intoSurface)
        {
            var n = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(n.GetComponent<Collider>());
            n.name = "Nail";
            n.transform.SetParent(parent, true);
            n.transform.position = pos;
            n.transform.rotation = Quaternion.FromToRotation(Vector3.up, -intoSurface);
            n.transform.localScale = Vector3.one;
            var ls = n.transform.lossyScale;
            n.transform.localScale = new Vector3(0.012f / ls.x, 0.003f / ls.y, 0.012f / ls.z);
            var mr = n.GetComponent<MeshRenderer>();
            mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_Rust.mat") ?? GB.mDoor;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material PlankMat()
        {
            string p = "Assets/BlackwoodManor/Materials/M_BW_PlankOld.mat";
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/Abandoned_Asylum/Materials/Board.mat");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            else if (src != null) { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
            m.SetColor("_BaseColor", new Color(0.7f, 0.64f, 0.56f));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Giấy cũ ố vàng có chữ viết tay mực xanh đen, nếp gấp, vết ố nước (texture sinh thủ tục).</summary>
        static Material PaperNoteMat()
        {
            string tp = "Assets/BlackwoodManor/Textures/T_PaperNote.png", mp = "Assets/BlackwoodManor/Materials/M_BW_PaperNote.mat";
            const int W = 512, H = 672;
            var rnd = new System.Random(19);
            var px = new Color32[W * H];
            // Dòng chữ: mỗi dòng là chuỗi "từ" (đoạn nét lượn sóng), xuống dòng đều
            var words = new List<Vector4>(); // x0, x1, yLine, phase
            for (int line = 0; line < 17; line++)
            {
                float y = 0.86f - line * 0.046f; if (line == 0) y = 0.9f;
                float x = 0.1f + (line == 0 ? 0.18f : 0f);
                float end = line == 16 ? 0.5f : 0.9f;
                while (x < end) { float w = 0.04f + (float)rnd.NextDouble() * 0.12f; words.Add(new Vector4(x, Mathf.Min(end, x + w), y, (float)rnd.NextDouble() * 10f)); x += w + 0.02f; }
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    float n = Mathf.PerlinNoise(u * 6f + 3f, v * 6f) * 0.6f + Mathf.PerlinNoise(u * 40f, v * 40f + 9f) * 0.4f;
                    var col = Color.Lerp(new Color(0.80f, 0.74f, 0.6f), new Color(0.66f, 0.58f, 0.42f), n * 0.7f);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    col = Color.Lerp(new Color(0.45f, 0.36f, 0.24f), col, Mathf.Clamp01(edge / 0.06f));
                    float stain = Mathf.PerlinNoise(u * 3f + 17f, v * 3f + 4f);
                    if (stain > 0.62f) col = Color.Lerp(col, new Color(0.55f, 0.45f, 0.3f), Mathf.Clamp01((stain - 0.62f) / 0.05f) * 0.5f);
                    if (Mathf.Abs(v - 0.5f) < 0.004f) col *= 0.82f; // nếp gấp
                    float ink = 0f;
                    foreach (var w in words)
                    {
                        if (u < w.x || u > w.y || Mathf.Abs(v - w.z) > 0.02f) continue;
                        float wave = w.z + 0.007f * Mathf.Sin(u * 260f + w.w) * Mathf.Sin(u * 47f + w.w * 2f);
                        float d = Mathf.Abs(v - wave);
                        ink = Mathf.Max(ink, Mathf.Clamp01((0.0028f - d) / 0.0015f) * (0.6f + 0.4f * Mathf.PerlinNoise(u * 90f, w.w)));
                    }
                    col = Color.Lerp(col, new Color(0.08f, 0.08f, 0.14f), ink * 0.9f);
                    col.a = 1f;
                    px[y * W + x] = col;
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px); tex.Apply();
            BlackwoodDataBuilder.WriteBytesIfChanged(tp, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate);
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.12f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildShrine(Transform c)
        {
            var g = new GameObject("PhongTho_BanTho").transform;
            g.SetParent(c);
            // Bàn thờ gia tộc kiểu phương Tây: tủ gỗ sồi tối, khăn trải bàn đỏ thẫm
            var altar = GB.Box(g, "BanTho", new Vector3(67.35f, F2 + 0.45f, 17.5f), new Vector3(0.9f, 0.9f, 3.4f),
                AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_BW_Oak.mat") ?? GB.mDoor);
            GB.Box(g, "BanTho_Runner", new Vector3(67.4f, F2 + 0.905f, 17.5f), new Vector3(0.6f, 0.01f, 3.5f),
                AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_ClothRed.mat") ?? GB.mDoor, false);
            var step = GB.Box(g, "BanTho_Tang2", new Vector3(67.15f, F2 + 1.05f, 17.5f), new Vector3(0.5f, 0.3f, 3.2f),
                AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_WoodDark.mat") ?? GB.mDoor);
            altar.gameObject.AddComponent<InfoInteractable>().Configure("prompt.altar", "msg.altar");
            // Bảng gỗ tưởng niệm dựng trên bàn thờ, tựa tường: 13 bia gắn lên bảng (không lơ lửng trước cửa sổ)
            GB.Box(g, "BangTuongNiem", new Vector3(66.82f, F2 + 1.55f, 17.5f), new Vector3(0.035f, 1.25f, 3.75f),
                AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_BW_Oak.mat") ?? GB.mDoor);
            GB.Box(g, "BangTuongNiem_Dinh", new Vector3(66.84f, F2 + 2.2f, 17.5f), new Vector3(0.06f, 0.08f, 3.85f),
                AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_WoodDark.mat") ?? GB.mDoor, false);
            // 13 bài vị: 5 Mắt Trận (mạ vàng) xen giữa 8 phu hồ
            int[] marked = { 1, 4, 6, 8, 11 };
            for (int i = 0; i < 13; i++)
            {
                bool m = marked.Contains(i);
                // 13 bia tưởng niệm treo tường (5 Mắt Trận mạ đồng sáng)
                Place(Model(m ? "BW_Plaque_Eye" : "BW_Plaque"), g, new Vector3(66.84f, F2 + 1.3f + (i % 2) * 0.42f, 15.95f + i * 0.26f), 90f, 0.9f, (m ? "BaiVi_MatTran_" : "BaiVi_") + i);
            }
            string[] hanh = { "Moc", "Thuy", "Tho", "Kim", "Hoa" };
            var stands = new Blackwood.Puzzles.CandleStand[5];
            for (int i = 0; i < 5; i++)
            {
                var ds = Place(Model("BW_CandleStand"), g, new Vector3(67.62f, F2 + 0.91f, 15.95f + marked[i] * 0.26f), 0f, 1f, "DaiSen_" + hanh[i]);
                if (ds == null) continue;
                var bc = ds.AddComponent<BoxCollider>(); var bb = Bounds(ds);
                bc.center = ds.transform.InverseTransformPoint(bb.center); bc.size = new Vector3(Mathf.Max(0.22f, bb.size.x), Mathf.Max(0.25f, bb.size.y), Mathf.Max(0.22f, bb.size.z));
                // Ngọn lửa: nến + đèn, tắt tới khi đặt đúng trang
                var flame = new GameObject("Flame");
                flame.transform.SetParent(ds.transform, false);
                flame.transform.position = new Vector3(bb.center.x, bb.max.y, bb.center.z);
                var candle = Place(Model("BW_Nen"), flame.transform, flame.transform.position, 0f, 0.8f, "Candle");
                var fl = new GameObject("FlameLight").AddComponent<Light>();
                fl.transform.SetParent(flame.transform, false); fl.transform.localPosition = new Vector3(0, 0.22f, 0);
                fl.type = LightType.Point; fl.range = 2.6f; fl.intensity = 0.55f; fl.color = new Color(1f, 0.58f, 0.25f); fl.shadows = LightShadows.None;
                fl.gameObject.AddComponent<Blackwood.Lighting.CandleFlicker>();
                flame.SetActive(false);
                var st = ds.AddComponent<Blackwood.Puzzles.CandleStand>();
                st.Configure((Hanh)i, "plaque." + hanh[i].ToLowerInvariant(), flame);
                stands[i] = st;
            }
            var altarCtl = g.gameObject.AddComponent<Blackwood.Puzzles.CandleAltar>();
            var chainObjs = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Chain_") && t.parent != null && t.parent.name == "CellarHatch_Closed").ToArray();
            altarCtl.Configure(stands, chainObjs, Sfx("sfx_candle_ignite"), Sfx("sfx_candle_out"), Sfx("sfx_rumble"), Sfx("sfx_chains_break"));
            for (int i = 0; i < 6; i++)
            {
                var nen = Place(Model("BW_Nen"), g, new Vector3(67.7f, F2 + 0.9f, 16.0f + i * 0.6f), 0f, 1f, "Nen_" + i);
                if (i % 2 == 0)
                {
                    var l = new GameObject("CandleLight_" + i).AddComponent<Light>();
                    l.transform.SetParent(g); l.transform.position = new Vector3(67.75f, F2 + 1.15f, 16.0f + i * 0.6f);
                    l.type = LightType.Point; l.range = 4.5f; l.intensity = 0.9f; l.color = new Color(1f, 0.62f, 0.3f); l.shadows = LightShadows.None;
                    l.gameObject.AddComponent<Blackwood.Lighting.CandleFlicker>();
                }
            }
        }

        static void Relic(Transform parent, int hanh, string model, Vector3 pos, float yaw, string nameKey, Material paperInstead = null)
        {
            var relic = data.relics[hanh];
            GameObject go;
            if (paperInstead != null)
            {
                go = GB.Box(parent, "Relic_" + relic.hanh, pos + Vector3.up * 0.005f, new Vector3(0.22f, 0.01f, 0.3f), paperInstead).gameObject;
            }
            else
            {
                go = Place(Model(model), parent, pos, yaw, 1f, "Relic_" + relic.hanh);
                if (go == null) return;
            }
            var b = Bounds(go);
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = go.transform.InverseTransformPoint(b.center);
            var ls = go.transform.lossyScale;
            col.size = new Vector3(Mathf.Max(0.3f, b.size.x) / ls.x, Mathf.Max(0.3f, b.size.y) / ls.y, Mathf.Max(0.3f, b.size.z) / ls.z);
            var p = go.AddComponent<Pickup>();
            p.Configure("Relic_" + relic.hanh, nameKey);
            p.SetRewards("", 0, 0, null, new NotebookSource[] { relic }, false, "");
        }

        /// <summary>Dời đồ đạc theo bounds thật để mép chạm các giới hạn cho trước (đẩy sát tường, chừa lối cửa).</summary>
        static void Anchor(GameObject go, float? maxX = null, float? minX = null, float? maxZ = null, float? minZ = null)
        {
            if (go == null) return;
            var b = Bounds(go);
            var d = Vector3.zero;
            if (maxX.HasValue) d.x = maxX.Value - b.max.x; else if (minX.HasValue) d.x = minX.Value - b.min.x;
            if (maxZ.HasValue) d.z = maxZ.Value - b.max.z; else if (minZ.HasValue) d.z = minZ.Value - b.min.z;
            go.transform.position += d;
        }

        static void SetMat(GameObject g, Material m)
        {
            if (m == null) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
        }

        static void Room(Transform parent, string id, string label, Vector3 center, Vector3 size)
        {
            var g = new GameObject(id).transform;
            g.SetParent(parent); g.position = center;
            var rm = g.gameObject.AddComponent<RoomMarker>(); rm.displayName = label; rm.size = size;
        }

        // =====================================================================
        static void BuildCheckpoints(DoorSet doors)
        {
            var cps = new GameObject("BW_Checkpoints").transform;
            cps.SetParent(root);
            GB.Cp(cps, "CP_Gate", new Vector3(80.7f, 10f, -6f), 0, false, GameStage.Stage0_Gate);
            GB.Cp(cps, "CP_Hall", new Vector3(80.7f, GF, 11.5f), 0, true, GameStage.Stage1_GroundFloor);
            GB.Cp(cps, "CP_Floor2Landing", new Vector3(103.5f, F2, 25.6f), 270, true, GameStage.Stage2_Floor2);
            var shrine = GB.Cp(cps, "CP_Shrine", new Vector3(80.7f, F2, 17.5f), 270, false, GameStage.Stage2_Floor2);
            shrine.GetComponent<BoxCollider>().enabled = false;
            GB.Cp(cps, "CP_CellarStairs", CellarOrigin + new Vector3(-6.5f, -10f, 4.0f), 180, true, GameStage.Stage3_Cellar);
            GB.Cp(cps, "CP_RitualHall", CellarOrigin + new Vector3(-6.5f, -10f, -7.2f), 180, true, GameStage.Stage4_Ritual);

            var t = new GameObject("Trigger_FrontDoorSlam");
            t.transform.SetParent(cps); t.transform.position = new Vector3(80.7f, GF, 10.2f);
            var bc = t.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(3.6f, 2.5f, 1.2f); bc.center = new Vector3(0, 1.25f, 0);
            t.AddComponent<StoryTrigger>().Configure(new[] { StoryFlag.EnteredHouse }, StoryFlag.EnteredHouse, true, GameStage.Stage1_GroundFloor, doors.frontA, "sub.front_door_slam");

            var t2 = new GameObject("Trigger_Floor2Entered");
            t2.transform.SetParent(cps); t2.transform.position = new Vector3(103.5f, F2, 25.6f);
            var bc2 = t2.AddComponent<BoxCollider>(); bc2.isTrigger = true; bc2.size = new Vector3(2.5f, 2.5f, 2.5f); bc2.center = new Vector3(0, 1.25f, 0);
            t2.AddComponent<StoryTrigger>().Configure(new[] { StoryFlag.Floor2Entered }, StoryFlag.Floor2Entered, true, GameStage.Stage2_Floor2, null, "");
            log.Add("Checkpoints ok");
        }

        // =====================================================================
        /// <summary>
        /// Sàn hư Villa1_Floor_Mid_C có lỗ thủng thật (rơi 7 m xuống sảnh, cắt đứt hành lang vòng).
        /// Dò lỗ trên từng mảnh và bắc ván gỗ ngang qua (giữ vẻ đổ nát, đi được, NavMesh liền).
        /// </summary>
        static void PatchFloorHoles()
        {
            var g = new GameObject("BW_FloorPatches").transform;
            g.SetParent(root);
            var wood = AssetDatabase.LoadAssetAtPath<Material>(ModelsDir + "/Materials/M_WoodDark.mat") ?? GB.mDoor;
            int patched = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Villa1_Floor_Mid_C")).ToArray())
            {
                var b = r.bounds;
                if (b.center.x < 60 || b.center.x > 116 || b.center.z < 4 || b.center.z > 31) continue;
                float top = b.max.y;
                float minx = 1e9f, maxx = -1e9f, minz = 1e9f, maxz = -1e9f; int holes = 0;
                for (float x = b.min.x + 0.15f; x < b.max.x; x += 0.25f)
                    for (float z = b.min.z + 0.15f; z < b.max.z; z += 0.25f)
                        if (!Physics.Raycast(new Vector3(x, top + 0.6f, z), Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                        { holes++; minx = Mathf.Min(minx, x); maxx = Mathf.Max(maxx, x); minz = Mathf.Min(minz, z); maxz = Mathf.Max(maxz, z); }
                if (holes < 4) continue;
                minx -= 0.35f; maxx += 0.35f; minz -= 0.35f; maxz += 0.35f;
                // Collider liền phía dưới ván (đi êm, không vấp)
                var col = new GameObject("Patch_Collider"); col.transform.SetParent(g);
                col.transform.position = new Vector3((minx + maxx) / 2f, top - 0.05f, (minz + maxz) / 2f);
                col.AddComponent<BoxCollider>().size = new Vector3(maxx - minx, 0.1f, maxz - minz);
                col.isStatic = true;
                // Ván gỗ: chạy dọc trục dài của lỗ, xếp sát nhau có khe nhỏ, hơi lệch cho tự nhiên
                bool alongX = (maxx - minx) >= (maxz - minz);
                float across = alongX ? maxz - minz : maxx - minx, len = (alongX ? maxx - minx : maxz - minz) + 0.4f;
                int n = Mathf.Max(3, Mathf.CeilToInt(across / 0.3f));
                var rnd = new System.Random((int)(b.center.x * 10));
                for (int i = 0; i < n; i++)
                {
                    float o = -across / 2f + (i + 0.5f) * (across / n);
                    var c = new Vector3((minx + maxx) / 2f, top + 0.02f, (minz + maxz) / 2f) + (alongX ? new Vector3(0, 0, o) : new Vector3(o, 0, 0));
                    var size = alongX ? new Vector3(len * (0.9f + (float)rnd.NextDouble() * 0.15f), 0.04f, across / n - 0.03f) : new Vector3(across / n - 0.03f, 0.04f, len * (0.9f + (float)rnd.NextDouble() * 0.15f));
                    var plank = GB.Box(g, "Van_" + i, c, size, wood, false);
                    plank.rotation = Quaternion.Euler(0, ((float)rnd.NextDouble() - 0.5f) * 5f, ((float)rnd.NextDouble() - 0.5f) * 2f);
                }
                patched++;
                log.Add($"Floor hole patched at {b.center:F1} hole x[{minx:F1},{maxx:F1}] z[{minz:F1},{maxz:F1}]");
            }
            if (patched == 0) log.Add("No floor holes found");
        }

        // =====================================================================
        /// <summary>Bản demo cũ chặn cầu thang bằng _BLOCKERCUBE + ghế/tủ trên chiếu nghỉ → gỡ (cửa phòng cầu thang đã khóa bằng chìa).</summary>
        static void ClearStairBarricade()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToArray())
            {
                if (t == null) continue;
                var p = t.position;
                bool inStair = p.x > 101.5f && p.x < 108f && p.z > 14f && p.z < 24.5f && p.y > 11.5f && p.y < 17.5f;
                bool blocker = t.name.StartsWith("_BLOCKERCUBE") && p.x > 60 && p.x < 116 && p.z > 4 && p.z < 31;
                bool barricade = inStair && t.parent != null && t.parent.name == "Map" && (t.name.StartsWith("Prop_ChurchBench") || t.name.StartsWith("Prop_Chair") || t.name.StartsWith("Prop_Cabinet"));
                if (blocker || barricade) { log.Add("Removed barricade " + t.name + " " + p.ToString("F1")); Object.DestroyImmediate(t.gameObject); n++; }
            }
        }

        /// <summary>
        /// Cầu thang chữ U gốc có gờ ~0.4 m (cao hơn stepOffset 0.3) → phủ 2 dốc + chiếu nghỉ vô hình để đi mượt và nối NavMesh.
        /// Đợt 1 (x≈103.6) lên phía nam tới chiếu nghỉ y≈14.7; đợt 2 (x≈105.75) lên phía bắc tới sàn tầng 2.
        /// </summary>
        static void BuildStairRamps()
        {
            var g = new GameObject("BW_StairRamps").transform;
            g.SetParent(root);
            void Ramp(string n, Vector3 a, Vector3 b, float w)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = n; go.transform.SetParent(g);
                Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
                var flat = new Vector3(b.x - a.x, 0, b.z - a.z); float run = flat.magnitude, rise = b.y - a.y;
                go.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up) * Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0);
                go.transform.localScale = new Vector3(w, 0.1f, Mathf.Sqrt(run * run + rise * rise) + 0.2f);
                go.transform.position = (a + b) / 2f - go.transform.up * 0.05f;
                go.isStatic = true;
            }
            Ramp("Ramp_Flight1", new Vector3(103.6f, GF, 23.6f), new Vector3(103.6f, 14.7f, 18.3f), 1.9f);
            Ramp("Ramp_Flight2", new Vector3(105.75f, 14.7f, 18.3f), new Vector3(105.75f, F2, 23.6f), 1.9f);
            var land = GameObject.CreatePrimitive(PrimitiveType.Cube); land.name = "Landing"; land.transform.SetParent(g);
            Object.DestroyImmediate(land.GetComponent<MeshRenderer>());
            land.transform.position = new Vector3(104.7f, 14.65f, 17.8f); land.transform.localScale = new Vector3(4.2f, 0.1f, 1.6f);
            land.isStatic = true;
            // Vách giữa hai vế thang: đoạn sát chiếu nghỉ chỉ cao hơn vế 1 ~0,57 m nên NavMesh (leo 0,75 m) cho Mrs. Peake
            // đi tắt trèo qua. Chặn bằng tấm vô hình cao tới trần dọc đúng vách (x 104,56–104,79), không lấn vào hai vế thang.
            var div = GameObject.CreatePrimitive(PrimitiveType.Cube); div.name = "Divider_Block"; div.transform.SetParent(g);
            Object.DestroyImmediate(div.GetComponent<MeshRenderer>());
            div.transform.position = new Vector3(104.675f, 15.2f, 21.11f); div.transform.localScale = new Vector3(0.22f, 8.4f, 5.0f);
            div.isStatic = true;
        }

        // =====================================================================
        static void BakeNavMesh(Scene scene, int floor2Area)
        {
            var go = new GameObject("BW_NavMesh");
            go.transform.SetParent(root);
            // Toàn khu chơi (vòng đỏ + dải sương): dinh thự, sân, đường, Nhà Hale, kho, bãi tro, khu ngầm dưới Nhà Hale (sàn y −4,2)
            go.transform.position = new Vector3(75f, 9f, -27f);
            var surf = go.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Volume;
            surf.center = Vector3.zero;
            surf.size = new Vector3(170f, 44f, 180f);
            surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = ~(1 << 5);
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.GetComponent<NavMeshModifier>() == null) p.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isTrigger && c.GetComponent<NavMeshModifier>() == null) c.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var pl = GameObject.Find("Player");
            if (pl != null && pl.GetComponent<NavMeshModifier>() == null) pl.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            foreach (var n in new[] { "BW_ExteriorBlockers" })
            {
                var b = GameObject.Find(n);
                if (b != null) foreach (Transform t in b.transform) if (t.name.StartsWith("Bound_")) t.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
            // Area Floor2: tầng 2 + nửa trên cầu thang (từ chiếu nghỉ y≈14.5 trở lên)
            var vol = new GameObject("NavArea_Floor2").AddComponent<NavMeshModifierVolume>();
            vol.transform.SetParent(go.transform);
            vol.transform.position = new Vector3(88.7f, 20.5f, 17.5f);
            vol.size = new Vector3(48.5f, 11f, 20.5f);
            vol.area = floor2Area;

            // Collider vừa tạo trong lần chạy này phải được đồng bộ vào physics trước khi thu nguồn bake
            Physics.SyncTransforms();
            surf.BuildNavMesh();
            string path = "Assets/BlackwoodManor/Scenes/BW_Main_NavMesh.asset";
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surf.navMeshData, path);
            surf.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            var tri = NavMesh.CalculateTriangulation();
            log.Add($"NavMesh baked: tris={tri.areas.Length} floor2Tris={tri.areas.Count(a => a == floor2Area)}");
        }

        static void FixBuildSettings()
        {
            // BW_Main phải đứng đầu (scene khởi động của bản build); các scene cũ (SampleScene demo) giữ trong danh sách nhưng tắt
            var list = EditorBuildSettings.scenes.Where(s => File.Exists(s.path)).ToList();
            list.RemoveAll(s => s.path == GB.ScenePath || s.path == GreyboxPath);
            foreach (var s in list) s.enabled = false;
            list.Insert(0, new EditorBuildSettingsScene(GB.ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            log.Add("Build settings: " + string.Join(", ", list.Select(s => s.path)));
        }
    }
}
