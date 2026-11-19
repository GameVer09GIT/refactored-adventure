using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Blackwood.Story
{
    /// <summary>Một kết quả kiểm tra logic kịch bản.</summary>
    public readonly struct StoryCheck
    {
        public readonly string Name, Detail;
        public readonly bool Ok;
        public StoryCheck(string name, bool ok, string detail) { Name = name; Ok = ok; Detail = detail; }
        public override string ToString() => (Ok ? "ĐẠT  " : "LỖI  ") + Name + (!Ok && !string.IsNullOrEmpty(Detail) ? "  [" + Detail + "]" : "");
    }

    /// <summary>
    /// Bộ kiểm tra logic kịch bản v10 chạy trên <see cref="StoryData"/> — bản C# của Tools/Story/kb7_checks.py (toàn bộ)
    /// cùng các kiểm tra có dữ liệu trong game của kb8/kb9/kb10 (co-op, vòng khép kín, Julian, ban ngày, chủ đề, thời gian, chữ).
    /// Kiểm tra thuần tài liệu (nền tảng, AI, đóng gói, asset, mốc sản xuất) vẫn chạy bằng Python ở Tools/Story.
    /// </summary>
    public static class StoryChecks
    {
        public static List<StoryCheck> Run(StoryData d)
        {
            var R = new List<StoryCheck>();
            void Check(string name, bool ok, string detail = "") => R.Add(new StoryCheck(name, ok, detail));
            var CH = d.children;
            var keys = CH.Select(c => c.key).ToList();
            var els = CH.Select(c => c.element).ToList();
            var zones = CH.Select(c => c.zone).ToList();
            var RU = d.rules;

            // ================================================================ lớp 7: cốt truyện 5 em
            Check("Năm em mang đủ 5 hành, không trùng", els.OrderBy(x => x).SequenceEqual(d.sinh.OrderBy(x => x)), string.Join(", ", els));
            Check("Thứ tự các em (thứ tự chết) đúng vòng tương sinh", els.SequenceEqual(d.sinh), string.Join(" → ", els));
            Check("Mỗi em một khu săn riêng", zones.Distinct().Count() == 5, string.Join(", ", zones));
            Check("Không em nào săn trong khu an toàn", !zones.Intersect(d.safeZones).Any());
            var days = CH.Select(c => int.Parse(c.deathDate.Split('/')[0])).ToList();
            Check("Ngày chết là 5 đêm liền theo thứ tự", days.Count == 5 && days.Select((v, i) => v == days[0] + i).All(x => x), string.Join(", ", days));
            Check("Mỗi em chết vì cố cứu người khác", CH.All(c => (keys.Contains(c.savedFor) || c.savedFor == "all") && c.savedFor != c.key));
            var badK = CH.Where(c => d.KhacOf(c.counter.element) != c.element).Select(c => c.shortName).ToList();
            Check("Món khắc chế thuộc đúng hành khắc em đó", badK.Count == 0, "sai: " + string.Join(", ", badK));

            foreach (var c in CH)
            {
                Check($"{c.shortName}: 4 manh mối, đúng 2 manh mối ★", c.clues.Count == 4 && c.clues.Count(x => x.star) == 2);
                var outZ = c.clues.Where(x => x.zone != c.zone).Select(x => x.where).ToList();
                Check($"{c.shortName}: mọi manh mối nằm trong khu của em", outZ.Count == 0, string.Join("; ", outZ));
                var nightStar = c.clues.Where(x => x.star && x.nightOnly).Select(x => x.where).ToList();
                Check($"{c.shortName}: manh mối ★ đọc được cả ban ngày", nightStar.Count == 0, string.Join("; ", nightStar));
            }
            foreach (var c in CH)
            {
                Check($"{c.shortName}: kỷ vật ({c.relic.name}) nằm trong khu của em", c.relic.zone == c.zone);
                if (c.relic.when == "day")
                    Check($"{c.shortName}: kỷ vật chỉ lấy ban ngày và khu đó tới được ban ngày", d.dayReachable.Contains(c.relic.zone));
            }
            foreach (var c in CH)
                Check($"{c.shortName}: món khắc chế lấy được ban ngày, trước đêm cuối", d.dayReachable.Contains(c.counter.zone) && c.counter.zone != "hamte", d.ZoneName(c.counter.zone));

            Check("Món khắc chế hồi lại lúc bình minh (không thể dùng hết vĩnh viễn)", RU.counterRechargesAtDawn && RU.counterUsesPerNight >= 1);
            Check("Lối tắt của Toby không vào thẳng Sảnh Tế", !RU.tobyShortcutReachesRitualHall);
            Check("Số dấu ấn trên cửa Sảnh Tế bằng số em", RU.sealsOnRitualDoor == CH.Count);
            Check("Ban ngày hồn ma không săn (lấy đồ ban ngày là an toàn)", !RU.ghostsHuntByDay);
            foreach (var c in CH.Where(c => c.zone == "suong"))
                Check($"{c.shortName}: hành động hóa giải diễn ra ở nấc 2 (nơi em đếm)", c.action.Contains("nấc 2"), c.action);
            if (RU.tobyShortcutReachesCell)
            {
                var hamte = d.ZoneName("hamte");
                Check("Mô tả hầm tế khớp với lối tắt của Toby (xà lim mở sớm, Sảnh Tế mở đêm cuối)",
                    hamte.Contains("xà lim") && hamte.Contains("lối tắt") && hamte.Contains("Sảnh Tế"), hamte);
            }
            var needed = new HashSet<string> { "Đèn bão", "Can dầu", "Xà beng" };
            var extra = d.items.Where(it => it.category == "A" && !needed.Contains(it.name)).Select(it => it.name).ToList();
            Check("Mọi đồ \"mở đường\" đều cần cho mạch chính", extra.Count == 0, string.Join(", ", extra));

            var targets = new List<string>();
            foreach (var c in CH)
            {
                var nxt = d.NextChild(c);
                targets.Add(nxt.key);
                Check($"{c.shortName}: vật nguyện vọng nằm trong khu của em", c.wish.zone == c.zone);
                Check($"{c.shortName}: nguyện vọng hướng tới em kế tiếp ({nxt.shortName})", c.wish.deliver.Contains(nxt.shortName) || c.wish.want.Contains(nxt.shortName), c.wish.deliver);
            }
            Check("Vòng nguyện vọng khép kín (5 em, mỗi em nhận đúng một lần)", targets.OrderBy(x => x).SequenceEqual(keys.OrderBy(x => x)));
            foreach (var c in CH)
                Check($"{c.shortName}: có giấc mơ ký ức, cách giúp đỡ và vai trò ở trận cuối", !string.IsNullOrEmpty(c.dream) && !string.IsNullOrEmpty(c.help) && !string.IsNullOrEmpty(c.finalRole));
            foreach (var it in d.items.Where(it => it.category == "A"))
                Check($"Đồ mở đường \"{it.name}\" nằm ở nơi tới được ban ngày", d.dayReachable.Contains(it.zone));
            Check("Đèn bão + can dầu có trước khi cần xuống đường hầm", needed.IsSubsetOf(d.items.Select(i => i.name)));

            // Lộ trình gợi ý (mô phỏng giai đoạn)
            var stage = keys.ToDictionary(k => k, k => 1);
            bool stageOk = true; var det = new List<string>();
            foreach (var step in d.plan)
            {
                var g = step.gains.ToDictionary(x => x.child, x => x.stage);
                foreach (var kv in g.OrderBy(kv => kv.Value))
                {
                    if (kv.Value == 4)
                    {
                        var target = d.NextChild(d.Child(kv.Key)).key;
                        bool needTarget = stage[target] >= 3 || (g.TryGetValue(target, out var gt) && gt >= 3);
                        if (!needTarget) { stageOk = false; det.Add($"đêm {step.night}: {kv.Key} cần {target} ở giai đoạn 3"); }
                    }
                    stage[kv.Key] = System.Math.Max(stage[kv.Key], kv.Value);
                }
            }
            Check("Lộ trình gợi ý hợp lệ (mỗi nguyện vọng có em nhận đã ở giai đoạn 3)", stageOk, string.Join("; ", det));
            Check("Lộ trình gợi ý đưa cả 5 em tới giai đoạn 4", stage.Values.All(v => v >= 4), string.Join(", ", stage.Select(kv => kv.Key + "=" + kv.Value)));
            int finalNight = d.plan.Count > 0 ? d.plan[d.plan.Count - 1].night : 99;
            Check($"Phá lời nguyền kịp trong {d.days} đêm, còn dư ít nhất 1 đêm cho cái chết", finalNight <= d.days - 1, "xong ở đêm " + finalNight);

            // ================================================================ lớp 8: co-op (phần có dữ liệu trong game)
            Check("[Chế độ] Co-op dùng chung cuốn lịch", d.coop.sharedCalendar);
            Check("[Chế độ] Co-op: người bị giết tỉnh dậy ngay trong đêm", d.coop.deadPlayerWakesInBedSameNight);
            Check("[Chế độ] Co-op không nhân đôi số lần dùng món khắc chế", d.coop.counterUsesShared);
            Check("[Chế độ] Không có việc bắt buộc hai người (chơi đơn vẫn giải được)", !d.coop.twoPersonTasksRequired);

            // ================================================================ lớp 9: vòng khép kín, Julian, ban ngày, co-op, chủ đề
            Check("[Vòng] Lý trí chỉ gây hiệu ứng giác quan (không ma giả, không manh mối giả)", !RU.fakeClues && !RU.fakeGhosts && RU.sanityEffects.Contains("giác quan"));
            var th = d.loopModes.Find(m => m.key == "thuong"); var am = d.loopModes.Find(m => m.key == "acmong");
            Check("[Vòng] Có chế độ Thường và Ác Mộng", th != null && am != null);
            if (th != null && am != null)
            {
                Check("[Vòng] Chế độ Thường mang ghi chú sang ván sau; Ác Mộng không mang gì", th.carry.Count > 0 && am.carry.Count == 0);
                Check("[Vòng] Mỗi thứ mang sang ván sau đều có loại rõ ràng", th.carryKinds.Count == th.carry.Count && am.carryKinds.Count == am.carry.Count);
                var leak = th.carryKinds.Concat(am.carryKinds).Where(k => d.neverCarried.Contains(k)).ToList();
                Check("[Vòng] Chỉ mang kiến thức và dấu vết, không mang đồ đạc, kỷ vật, giai đoạn hóa giải", leak.Count == 0, string.Join(", ", leak));
                Check("[Vòng] Ghi chú chỉ nói khu, không chỉ chỗ cụ thể (vì bí ẩn đổi mỗi ván)", string.Join(" ", th.carry).ToLowerInvariant().Contains("không chỉ chỗ cụ thể"));
                Check("[Vòng] Ghi chú cũ chỉ thay được tối đa 1 trong 2 manh mối ★", th.noteCountsAsStar >= 0 && th.noteCountsAsStar <= 1 && am.noteCountsAsStar == 0);
                Check("[Vòng] Ác Mộng chỉ mở sau khi đã thắng một lần", am.unlock.Contains("thắng"));
                Check("[Vòng] Ác Mộng giữ đúng ý gốc: thua là thua hoàn toàn", am.lose.Contains("thua hoàn toàn"));
            }
            var origin = d.Child(d.endingToken.origin);
            Check("[Vòng] Vật chứng cuối game là một vật có thật trong cốt truyện", origin != null && d.endingToken.item == origin.wish.item);
            Check("[Vòng] Vật chứng quay lại tay người chơi hợp lý (Ollie đã nhận nó qua nguyện vọng của Henry)",
                origin != null && d.endingToken.how.Contains("Ollie") && origin.wish.deliver.Contains("Ollie") && CH[0].key == "ollie");
            Check("[Vòng] Giấc mơ bắt đầu ở lần ngủ đầu tiên (khớp màn hướng dẫn ngủ để lưu)", RU.dreamStarts.Contains("lần ngủ đầu tiên"));

            var tapeZones = new HashSet<string>(d.julianTapes.Select(t => t.zone));
            var childZones = new HashSet<string>(zones);
            Check("[Julian] Mỗi khu của các em có một cuộn băng của Julian", childZones.IsSubsetOf(tapeZones), string.Join(", ", childZones.Except(tapeZones)));
            Check("[Julian] Có băng cuối ở hầm tế và băng đầu ở Nhà Hale", tapeZones.Contains("hamte") && tapeZones.Contains("hale"));
            Check("[Julian] Điều kiện giải thoát Julian gồm cả 5 em và đủ băng", d.julianFreedWhen.Contains("5 em") && d.julianFreedWhen.Contains(d.julianTapes.Count.ToString()));

            var over = d.planDayZones.Where(p => p.zones.Count > RU.dayZoneLimit).Select(p => "ngày " + p.day).ToList();
            Check($"[Ngày] Lộ trình gợi ý chuẩn bị tối đa {RU.dayZoneLimit} khu mỗi ban ngày", over.Count == 0, string.Join(", ", over));
            Check("[Ngày] Mọi khu được chuẩn bị trong lộ trình là khu đi được ban ngày", d.planDayZones.All(p => p.zones.All(z => d.dayReachable.Contains(z))));
            var prepared = new HashSet<string>(d.planDayZones.SelectMany(p => p.zones));
            Check("[Ngày] Lộ trình có chuẩn bị đủ 5 khu của các em", childZones.IsSubsetOf(prepared), string.Join(", ", childZones.Except(prepared)));

            var readers = CH.SelectMany(c => c.clues).Where(x => !string.IsNullOrEmpty(x.coopReader)).GroupBy(x => x.coopReader).ToDictionary(g => g.Key, g => g.Count());
            Check("[Co-op] Mỗi người có manh mối ban đêm riêng (phải trao đổi với nhau)", readers.ContainsKey("Evelyn") && readers.ContainsKey("Alex"),
                string.Join(", ", readers.Select(kv => kv.Key + "=" + kv.Value)));
            var starExcl = CH.Where(c => c.clues.Any(x => x.star && !string.IsNullOrEmpty(x.coopReader))).Select(c => c.shortName).ToList();
            Check("[Co-op] Không manh mối ★ nào bị khóa cho một người (không chặn tiến trình)", starExcl.Count == 0, string.Join(", ", starExcl));
            var nightNoReader = CH.Where(c => c.clues.Any(x => x.nightOnly && string.IsNullOrEmpty(x.coopReader))).Select(c => c.shortName).ToList();
            Check("[Co-op] Mọi manh mối ban đêm đều có người đọc trong co-op", nightNoReader.Count == 0, string.Join(", ", nightNoReader));
            var motifKeys = new HashSet<string>(d.motif.Select(m => m.when));
            Check("[Chủ đề] \"Không ai bị bỏ lại\" có mặt ở mở đầu, giữa game, trận cuối, cả hai kết và co-op",
                new[] { "Mở đầu", "Giữa game", "Trận cuối", "Kết Siêu Thoát", "Kết thua", "Co-op" }.All(motifKeys.Contains));

            // ================================================================ lớp 10: 5 ngày, thời gian, chữ
            Check("[Thời gian] Trò chơi kéo dài 5 ngày; cuốn lịch có 5 ô do 5 em vẽ",
                d.days == 5 && d.calendar.boxes == d.days && d.calendar.drawnBy.OrderBy(x => x).SequenceEqual(keys.OrderBy(x => x)));
            Check("[Thời gian] Lộ trình xong trước đêm cuối, còn 1 đêm dự phòng", finalNight <= d.days - 1 && d.spareNight == d.days);
            int Min(string n) => d.dayTimeline.Where(p => p.name == n).Sum(p => p.realMinutes);
            int dayMin = Min("Sáng") + Min("Hoàng hôn"), nightMin = Min("Chập tối") + Min("Nửa đêm") + Min("Gần sáng");
            var normal = d.difficulty.Find(x => x.name == "Thường");
            Check("[Thời gian] Nhịp trong ngày cộng lại đúng thời lượng ngày/đêm của độ khó Thường",
                normal != null && dayMin == normal.dayMinutes && nightMin == normal.nightMinutes, $"ngày {dayMin}, đêm {nightMin}");
            Check("[Thời gian] Đêm dài hơn ngày ở mọi độ khó", d.difficulty.Count > 0 && d.difficulty.All(x => x.nightMinutes > x.dayMinutes));
            Check("[Thời gian] Chế độ Thường: chết không mất cả đêm; Ác Mộng: mất phần còn lại của đêm",
                !RU.deathSkipsRestOfNight && RU.deathCostsGameHours > 0 && RU.nightmareDeathSkipsNight);
            Check("[Thời gian] Đồ nhặt ở ban ngày Ngày 1 vẫn còn trong giấc mơ (lộ trình dựa vào đó)",
                RU.day1CountsAsPrep && d.planDayZones.Any(p => p.day == 1 && p.zones.Count > 0));
            var stale = d.julianTapes.Select(t => t.title + " " + t.text).Concat(d.motif.Select(m => m.when + " " + m.text))
                .Where(t => Regex.IsMatch(t, "thứ (sáu|bảy)|7 ngày")).ToList();
            Check("[Thời gian] Không còn chữ nào nhắc ngày thứ 6/7", stale.Count == 0, string.Join(" | ", stale));

            var introWho = new HashSet<string>(d.intro.Select(i => i.who));
            Check("[Chữ] Lời dẫn mở đầu cho Evelyn, Alex và co-op", introWho.Contains("Evelyn") && introWho.Contains("Alex") && introWho.Contains("coop"));
            Check("[Chữ] Mỗi em có đủ 5 câu theo giai đoạn", d.kidStageNames.Count == 5 && CH.All(c => c.lines.Count == 5));
            var diary = new HashSet<string>(d.peakeDiary.Select(e => e.title.Split(' ')[0] + "|" + e.zone));
            var missD = CH.Where(c => !diary.Contains(c.deathDate.Split(' ')[0] + "|" + c.zone)).Select(c => c.shortName).ToList();
            Check("[Chữ] Nhật ký bà Peake có trang đúng ngày chết, đặt đúng khu của từng em", missD.Count == 0, string.Join(", ", missD));
            Check("[Chữ] Nhật ký có trang đầu ở Nhà Hale và trang cuối ở hầm tế", d.peakeDiary.Count > 0 && d.peakeDiary[0].zone == "hale" && d.peakeDiary[d.peakeDiary.Count - 1].zone == "hamte");
            Check("[Chữ] Lời con quỷ có cám dỗ, nhại giọng và lời ở giấc mơ",
                new[] { "cám dỗ", "Nhại giọng", "Giấc mơ" }.All(k => d.demonLines.Any(x => x.when.Contains(k))));
            var st = string.Join(" ", d.systemTexts.Select(s => s.when));
            Check("[Chữ] Có chữ cho cảnh báo nội dung, đồng ý micro, đồng ý ghi câu nói", new[] { "Cảnh báo", "micro", "ghi câu nói" }.All(st.Contains));
            var ach = string.Join(" ", d.achievements.Select(a => a.name + " " + a.condition));
            Check("[Chữ] Có thành tựu cho từng em và cho các kết", CH.All(c => ach.Contains(c.shortName)) && ach.Contains("Siêu Thoát") && ach.Contains("Tân Chủ Nhân"));
            var said = new HashSet<string>(d.pickupLines.Select(p => p.item));
            var needSay = CH.Select(c => c.relic.name).Concat(CH.Where(c => !c.counter.name.Contains("Nước giếng")).Select(c => c.counter.name)).Where(n => !said.Contains(n)).ToList();
            Check("[Chữ] Mỗi kỷ vật và món khắc chế có câu nói khi nhặt cho cả Evelyn và Alex",
                needSay.Count == 0 && d.pickupLines.All(p => !string.IsNullOrEmpty(p.evelyn) && !string.IsNullOrEmpty(p.alex)), string.Join(", ", needSay));
            return R;
        }
    }
}
