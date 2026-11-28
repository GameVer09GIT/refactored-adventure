using System.Linq;
using Blackwood.Characters;
using Blackwood.Net;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Co-op 2 người (v11, đợt 1): dựng prefab hình người chơi (bản sao thân civilian_girl của Player + PlayerLook đổi theo nhân vật
    /// của người kia), prefab thế giới chung (đồng hồ/lịch), cấu hình BW_CoopConfig và đặt CoopBootstrap vào scene đang mở.
    /// Converter gọi sau BlackwoodChildGhostBuilder; dùng riêng qua menu (không cần dựng lại BW_Main).
    /// </summary>
    public static class BlackwoodCoopBuilder
    {
        const string PrefabDir = "Assets/BlackwoodManor/Prefabs/Net";
        const string ConfigPath = "Assets/BlackwoodManor/Data/Configs/BW_CoopConfig.asset";

        [MenuItem("Blackwood/Build/Coop (prefabs + bootstrap)")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Đang Play."); return; }
            Debug.Log(Build(null));
            var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
        }

        public static string Build(Transform root)
        {
            BlackwoodDataBuilder.EnsureFolder(PrefabDir);
            var pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc == null) return "Coop: không có Player trong scene";
            var avatar = BuildAvatar(pc);
            var world = BuildWorld();
            var monster = BuildMonster();

            var cfg = AssetDatabase.LoadAssetAtPath<CoopConfig>(ConfigPath);
            if (cfg == null) { cfg = ScriptableObject.CreateInstance<CoopConfig>(); AssetDatabase.CreateAsset(cfg, ConfigPath); }
            cfg.avatarPrefab = avatar; cfg.worldPrefab = world; cfg.monsterPrefab = monster;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();

            var boot = Object.FindFirstObjectByType<CoopBootstrap>(FindObjectsInactive.Include);
            if (boot == null)
            {
                var go = new GameObject("BW_Coop");
                if (root != null) go.transform.SetParent(root, false);
                boot = go.AddComponent<CoopBootstrap>();
            }
            boot.Configure(cfg);
            EditorUtility.SetDirty(boot);
            return $"Coop: avatar {AssetDatabase.GetAssetPath(avatar)}, world {AssetDatabase.GetAssetPath(world)}, bootstrap ok";
        }

        static GameObject BuildAvatar(PlayerController pc)
        {
            var src = pc.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.isHuman);
            var rootGo = new GameObject("BW_NetAvatar");
            var vis = Object.Instantiate(src.gameObject, rootGo.transform);
            vis.name = "Visual";
            vis.transform.localPosition = pc.transform.InverseTransformPoint(src.transform.position);
            vis.transform.localRotation = Quaternion.Inverse(pc.transform.rotation) * src.transform.rotation;
            vis.transform.localScale = src.transform.lossyScale;
            // chỉ giữ hình + Animator + PlayerLook; bỏ IK, âm thanh, va chạm, đèn và đồ cầm tay của người chơi thật
            foreach (var t in vis.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            foreach (var mb in vis.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
                if (!(mb is PlayerLook)) Object.DestroyImmediate(mb);
            foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var a in vis.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            foreach (var l in vis.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is SkinnedMeshRenderer)) { Object.DestroyImmediate(r.gameObject); continue; }
                r.enabled = true; r.gameObject.SetActive(true);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                ((SkinnedMeshRenderer)r).updateWhenOffscreen = true;
            }
            var anim = vis.GetComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            // PlayerLook của Player nằm ở gốc Player: chép sang thân bản sao, ánh xạ renderer theo đường dẫn tương đối
            var srcLook = pc.GetComponentInChildren<PlayerLook>(true);
            var look = vis.GetComponent<PlayerLook>() ?? vis.AddComponent<PlayerLook>();
            if (srcLook != null)
            {
                var from = new SerializedObject(srcLook);
                var so = new SerializedObject(look);
                foreach (var name in new[] { "bodyMaterials", "skinMaterials" }) so.CopyFromSerializedProperty(from.FindProperty(name));
                foreach (var name in new[] { "alexOnly", "evelynOnly" })
                {
                    var sp = from.FindProperty(name); var dst = so.FindProperty(name);
                    dst.arraySize = sp.arraySize;
                    for (int i = 0; i < sp.arraySize; i++)
                    {
                        var r = sp.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                        Renderer mapped = null;
                        if (r != null && r.transform.IsChildOf(src.transform))
                        {
                            var path = AnimationUtility.CalculateTransformPath(r.transform, src.transform);
                            var t = vis.transform.Find(path);
                            if (t != null) mapped = t.GetComponent<Renderer>();
                        }
                        dst.GetArrayElementAtIndex(i).objectReferenceValue = mapped;
                    }
                }
                so.FindProperty("followLocalCharacter").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // quầng đèn pin của người kia (chỉ bật khi đèn pin của họ bật); không đổ bóng để khỏi tốn ngân sách bóng
            var srcLight = pc.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.type == LightType.Spot);
            var beam = new GameObject("FlashBeam").AddComponent<Light>();
            beam.transform.SetParent(rootGo.transform, false);
            beam.transform.localPosition = new Vector3(0.22f, 1.25f, 0.35f);
            beam.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            beam.type = LightType.Spot; beam.shadows = LightShadows.None;
            beam.range = srcLight != null ? srcLight.range : 18f;
            beam.spotAngle = srcLight != null ? srcLight.spotAngle : 50f;
            beam.innerSpotAngle = beam.spotAngle * 0.55f;
            beam.intensity = srcLight != null ? srcLight.intensity : 6f;
            beam.color = srcLight != null ? srcLight.color : new Color(1f, 0.95f, 0.85f);
            beam.enabled = false;

            var no = rootGo.AddComponent<NetworkObject>();
            var nt = rootGo.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.SyncRotAngleX = nt.SyncRotAngleZ = false;
            nt.Interpolate = true;
            rootGo.AddComponent<NetVoice>(); // voice chat theo khoảng cách
            var av = rootGo.AddComponent<NetAvatar>();
            av.Configure(vis, look, anim, beam);

            var prefab = PrefabUtility.SaveAsPrefabAsset(rootGo, PrefabDir + "/BW_NetAvatar.prefab");
            Object.DestroyImmediate(rootGo);
            return prefab;
        }

        static GameObject BuildMonster()
        {
            var go = new GameObject("BW_NetMonster");
            go.AddComponent<NetworkObject>();
            var nt = go.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.SyncRotAngleX = nt.SyncRotAngleZ = false;
            nt.Interpolate = true;
            go.AddComponent<NetMonster>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/BW_NetMonster.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildWorld()
        {
            var go = new GameObject("BW_CoopWorld");
            go.AddComponent<NetworkObject>();
            go.AddComponent<CoopWorldSync>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/BW_CoopWorld.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
