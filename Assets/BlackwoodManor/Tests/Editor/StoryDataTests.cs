using System;
using System.IO;
using System.Linq;
using Blackwood.EditorTools;
using Blackwood.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Blackwood.Tests
{
    /// <summary>
    /// Mốc M0b của kịch bản v10: dữ liệu kịch bản đọc đúng từ story_data JSON, mọi kiểm tra logic đạt,
    /// bộ kiểm tra bắt được dữ liệu sai (kiểm thử ngược), và asset trong game khớp file JSON.
    /// </summary>
    public class StoryDataTests
    {
        static StoryData Load()
        {
            var d = ScriptableObject.CreateInstance<StoryData>();
            StoryDataLoader.Populate(d, File.ReadAllText(BlackwoodStoryImporter.JsonFullPath));
            return d;
        }

        static void AssertFails(StoryData d, string checkStart)
        {
            var hit = StoryChecks.Run(d).Where(r => r.Name.StartsWith(checkStart)).ToList();
            Assert.IsNotEmpty(hit, "không có kiểm tra bắt đầu bằng: " + checkStart);
            Assert.IsTrue(hit.Any(r => !r.Ok), "kiểm tra không bắt được lỗi cài vào: " + checkStart);
        }

        // ------------------------------------------------------------------ đọc dữ liệu
        [Test]
        public void JsonLoadsWithExpectedShape()
        {
            var d = Load();
            Assert.AreEqual(StoryDataLoader.Schema, d.schema);
            Assert.AreEqual(5, d.children.Count);
            Assert.AreEqual(20, d.children.Sum(c => c.clues.Count));
            Assert.AreEqual(new[] { "ollie", "annie", "rosie", "toby", "henry" }, d.children.Select(c => c.key).ToArray());
            Assert.AreEqual(5, d.days);
            Assert.AreEqual(7, d.zones.Count);
            Assert.AreEqual(7, d.peakeDiary.Count);
            Assert.AreEqual(7, d.julianTapes.Count);
            Assert.AreEqual(8, d.demonLines.Count);
            Assert.AreEqual(2, d.monsters.Count);
            Assert.AreEqual(8, d.peakeLines.Count);
            var ollie = d.Child("ollie");
            Assert.AreEqual("Con thuyền gỗ nhỏ", ollie.relic.name);
            Assert.AreEqual("Thổ", ollie.counter.element);
            Assert.AreEqual(5, ollie.lines.Count);
            Assert.AreEqual("annie", d.NextChild(ollie).key);
            Assert.AreEqual("ollie", d.NextChild(d.Child("henry")).key);
        }

        // ------------------------------------------------------------------ mọi kiểm tra logic đạt
        [Test]
        public void AllStoryChecksPass()
        {
            var res = StoryChecks.Run(Load());
            var fails = res.Where(r => !r.Ok).Select(r => r.ToString()).ToList();
            Assert.GreaterOrEqual(res.Count, 100, "số kiểm tra port từ Tools/Story");
            Assert.IsEmpty(fails, string.Join("\n", fails));
        }

        // ------------------------------------------------------------------ kiểm thử ngược (giống kb10_mutation.py)
        [Test] public void Mutation_CounterWrongElement() { var d = Load(); d.Child("ollie").counter.element = "Kim"; AssertFails(d, "Món khắc chế thuộc đúng hành"); }
        [Test] public void Mutation_ClueOutsideZone() { var d = Load(); d.Child("annie").clues[1].zone = "tret"; AssertFails(d, "Annie: mọi manh mối nằm trong khu"); }
        [Test] public void Mutation_ThreeStarClues() { var d = Load(); d.Child("rosie").clues.ForEach(c => c.star = true); AssertFails(d, "Rosie: 4 manh mối"); }
        [Test] public void Mutation_StarClueNightOnly() { var d = Load(); d.Child("toby").clues.First(c => c.star).nightOnly = true; AssertFails(d, "Toby: manh mối ★ đọc được cả ban ngày"); }
        [Test] public void Mutation_RelicInWrongZone() { var d = Load(); d.Child("henry").relic.zone = "tret"; AssertFails(d, "Henry: kỷ vật"); }
        [Test] public void Mutation_DeathOrderSwapped() { var d = Load(); var a = d.children[0]; d.children[0] = d.children[1]; d.children[1] = a; AssertFails(d, "Thứ tự các em"); }
        [Test] public void Mutation_WishToWrongChild() { var d = Load(); d.Child("rosie").wish.deliver = "mang cho Henry"; d.Child("rosie").wish.want = "muốn tặng Henry"; AssertFails(d, "Rosie: nguyện vọng hướng tới em kế tiếp"); }
        [Test] public void Mutation_CounterNotRecharging() { var d = Load(); d.rules.counterRechargesAtDawn = false; AssertFails(d, "Món khắc chế hồi lại lúc bình minh"); }
        [Test] public void Mutation_TobyShortcutIntoRitualHall() { var d = Load(); d.rules.tobyShortcutReachesRitualHall = true; AssertFails(d, "Lối tắt của Toby"); }
        [Test] public void Mutation_TwoChildrenSameZone() { var d = Load(); d.Child("toby").zone = "tret"; AssertFails(d, "Mỗi em một khu săn riêng"); }
        [Test] public void Mutation_GhostsHuntByDay() { var d = Load(); d.rules.ghostsHuntByDay = true; AssertFails(d, "Ban ngày hồn ma không săn"); }
        [Test] public void Mutation_PlanNeedsLastNight() { var d = Load(); d.plan[d.plan.Count - 1].night = d.days; AssertFails(d, "Phá lời nguyền kịp"); }
        [Test] public void Mutation_FakeClues() { var d = Load(); d.rules.fakeClues = true; AssertFails(d, "[Vòng] Lý trí chỉ gây hiệu ứng giác quan"); }
        [Test] public void Mutation_NightmareCarriesNotes() { var d = Load(); d.loopModes.Find(m => m.key == "acmong").carry.Add("ghi chú"); AssertFails(d, "[Vòng] Chế độ Thường mang ghi chú"); }
        [Test] public void Mutation_StarClueLockedToOnePlayer() { var d = Load(); d.Child("ollie").clues.First(c => c.star).coopReader = "Alex"; AssertFails(d, "[Co-op] Không manh mối ★"); }
        [Test] public void Mutation_ThreePreparedZonesInOneDay() { var d = Load(); d.planDayZones[0].zones.Add("lau2"); AssertFails(d, "[Ngày] Lộ trình gợi ý chuẩn bị tối đa"); }
        [Test] public void Mutation_DayLongerThanNight() { var d = Load(); d.difficulty[0].dayMinutes = 99; AssertFails(d, "[Thời gian] Đêm dài hơn ngày"); }
        [Test] public void Mutation_TobyMissingLine() { var d = Load(); d.Child("toby").lines.RemoveAt(0); AssertFails(d, "[Chữ] Mỗi em có đủ 5 câu"); }
        [Test] public void Mutation_MissingRosieDiaryPage() { var d = Load(); d.peakeDiary.RemoveAll(p => p.title.StartsWith("20/12")); AssertFails(d, "[Chữ] Nhật ký bà Peake có trang đúng ngày chết"); }
        [Test] public void Mutation_StaleSeventhDay() { var d = Load(); d.julianTapes[0].text += " (ngày thứ bảy)"; AssertFails(d, "[Thời gian] Không còn chữ nào nhắc ngày thứ 6/7"); }

        // ------------------------------------------------------------------ asset trong game khớp file JSON
        [Test]
        public void ImportedAssetMatchesJson()
        {
            var asset = AssetDatabase.LoadAssetAtPath<StoryData>(BlackwoodStoryImporter.AssetPath);
            Assert.IsNotNull(asset, "chưa nhập: chạy menu Blackwood/Build/Story Data (kịch bản v10)");
            var hash = BlackwoodStoryImporter.Hash(File.ReadAllBytes(BlackwoodStoryImporter.JsonFullPath));
            Assert.AreEqual(hash, asset.jsonHash, "story_data_v11.json đã đổi nhưng asset chưa nhập lại");
            Assert.AreEqual(5, asset.children.Count);
        }

        [Test]
        public void ParserHandlesEscapesAndNesting()
        {
            var o = StoryJson.Parse("{\"a\": [1, -2.5e1, true, null, \"x\\\"y\\u00e2\"], \"b\": {}}") as System.Collections.Generic.Dictionary<string, object>;
            var a = (System.Collections.Generic.List<object>)o["a"];
            Assert.AreEqual(1.0, a[0]); Assert.AreEqual(-25.0, a[1]); Assert.AreEqual(true, a[2]); Assert.IsNull(a[3]);
            Assert.AreEqual("x\"yâ", a[4]);
            Assert.Throws<FormatException>(() => StoryJson.Parse("{\"a\": 1,}"));
        }
    }
}
