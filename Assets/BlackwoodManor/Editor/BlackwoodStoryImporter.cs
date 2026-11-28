using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Blackwood.Story;
using UnityEditor;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Nhập dữ liệu kịch bản v11 (Docs/Blackwood/story_data_v11.json, sinh từ Tools/Story) thành
    /// Assets/BlackwoodManor/Data/Story/BW_StoryData.asset rồi chạy bộ kiểm tra logic (StoryChecks).
    /// Sửa kịch bản: đổi Tools/Story/kb11_data.py → python kb11_checks.py → python kb11_export.py ../../Docs/Blackwood/story_data_v11.json → menu này.
    /// </summary>
    public static class BlackwoodStoryImporter
    {
        public const string JsonPath = "Docs/Blackwood/story_data_v11.json";   // tính từ thư mục gốc project
        public const string AssetPath = "Assets/BlackwoodManor/Data/Story/BW_StoryData.asset";

        public static string JsonFullPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", JsonPath));

        public static string Hash(byte[] bytes)
        {
            using (var sha = SHA1.Create()) return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
        }

        [MenuItem("Blackwood/Build/Story Data (kịch bản v11)")]
        public static void Menu() => Debug.Log(Import());

        /// <summary>Nhập (tạo hoặc cập nhật asset). Trả về dòng tóm tắt để ghi log.</summary>
        public static string Import()
        {
            if (!File.Exists(JsonFullPath)) return "Story: WARN không thấy " + JsonPath;
            var bytes = File.ReadAllBytes(JsonFullPath);
            var json = System.Text.Encoding.UTF8.GetString(bytes);
            BlackwoodDataBuilder.EnsureFolder("Assets/BlackwoodManor/Data/Story");
            var data = AssetDatabase.LoadAssetAtPath<StoryData>(AssetPath);
            bool created = data == null;
            if (created) data = ScriptableObject.CreateInstance<StoryData>();
            StoryDataLoader.Populate(data, json);
            data.jsonHash = Hash(bytes);
            if (created) AssetDatabase.CreateAsset(data, AssetPath);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            var res = StoryChecks.Run(data);
            var fails = res.Where(r => !r.Ok).ToList();
            foreach (var f in fails) Debug.LogWarning("Story check: " + f);
            return $"Story: {data.children.Count} em, {data.children.Sum(c => c.clues.Count)} manh mối, {data.items.Count} vật phẩm — kiểm tra {res.Count - fails.Count}/{res.Count} đạt";
        }
    }
}
