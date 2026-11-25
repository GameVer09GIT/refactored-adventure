using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Blackwood.Story
{
    /// <summary>
    /// Đổ dữ liệu từ story_data JSON (schema blackwood-story/11, sinh bởi Tools/Story/kb11_export.py) vào <see cref="StoryData"/>.
    /// Thuần C#, không phụ thuộc Editor — dùng cho công cụ nhập và cho test.
    /// </summary>
    public static class StoryDataLoader
    {
        public const string Schema = "blackwood-story/11";

        public static void Populate(StoryData d, string json)
        {
            var root = StoryJson.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("Gốc JSON phải là object");
            d.schema = S(root, "schema");
            if (d.schema != Schema) throw new FormatException($"Schema '{d.schema}' khác '{Schema}' — cập nhật StoryDataLoader trước khi nhập");
            d.source = S(root, "source");

            d.sinh = Strs(root["SINH"]);
            d.khac = Dict(root["KHAC"]).Select(kv => new StoryKhac { from = kv.Key, to = (string)kv.Value }).ToList();
            d.zones = Dict(root["ZONES"]).Select(kv => new StoryZone { key = kv.Key, name = (string)kv.Value }).ToList();
            d.safeZones = Strs(root["SAFE_ZONES"]);
            d.dayReachable = Strs(root["DAY_REACHABLE"]);

            var kidLines = Dict(root["KID_LINES"]);
            d.children = List(root["CHILDREN"]).Select(o =>
            {
                var c = Dict(o);
                var relic = List(c["relic"]); var counter = List(c["counter"]); var wish = List(c["wish"]);
                return new StoryChild
                {
                    key = S(c, "key"), name = S(c, "name"), shortName = S(c, "short"), element = S(c, "el"), zone = S(c, "zone"),
                    age = I(c["age"]), trait = S(c, "trait"), deathDate = S(c, "death_date"), death = S(c, "death"),
                    savedFor = S(c, "saved_for"), look = S(c, "look"), hunt = S(c, "hunt"), appear = S(c, "appear"), wispColor = S(c, "wisp_color"), dream = S(c, "dream"),
                    clues = List(c["clues"]).Select(x =>
                    {
                        var k = Dict(x);
                        return new StoryClue
                        {
                            where = S(k, "where"), zone = S(k, "zone"), star = (bool)k["star"], nightOnly = (bool)k["night_only"],
                            reveals = S(k, "reveals"), coopReader = k.TryGetValue("coop_reader", out var r) ? r as string : null,
                        };
                    }).ToList(),
                    relic = new StoryRelic { name = (string)relic[0], where = (string)relic[1], zone = (string)relic[2], when = (string)relic[3], note = (string)relic[4] },
                    counter = new StoryCounter { name = (string)counter[0], element = (string)counter[1], where = (string)counter[2], zone = (string)counter[3], effect = (string)counter[4] },
                    action = S(c, "action"), help = S(c, "help"),
                    wish = new StoryWish { want = (string)wish[0], item = (string)wish[1], where = (string)wish[2], zone = (string)wish[3], deliver = (string)wish[4] },
                    finalRole = S(c, "final"),
                    lines = kidLines.TryGetValue(S(c, "key"), out var ls) ? Strs(ls) : new List<string>(),
                };
            }).ToList();

            d.items = List(root["ITEMS"]).Select(o =>
            {
                var a = List(o);
                return new StoryItem { name = (string)a[0], category = (string)a[1], who = (string)a[2], effect = (string)a[3], max = (string)a[4], where = (string)a[5], zone = (string)a[6] };
            }).ToList();

            d.plan = List(root["PLAN"]).Select(o =>
            {
                var a = List(o);
                return new StoryPlanStep
                {
                    night = I(a[0]), text = (string)a[1],
                    gains = Dict(a[2]).Select(kv => new StoryStageGain { child = kv.Key, stage = I(kv.Value) }).ToList(),
                };
            }).ToList();
            d.planDayZones = Dict(root["PLAN_DAY_ZONES"])
                .Select(kv => new StoryPlanDay { day = int.Parse(kv.Key, CultureInfo.InvariantCulture), zones = Strs(kv.Value) })
                .OrderBy(p => p.day).ToList();
            d.days = I(root["DAYS"]);
            d.spareNight = I(root["SPARE_NIGHT"]);

            var r0 = Dict(root["RULES"]);
            d.rules = new StoryRules
            {
                counterUsesPerNight = I(r0["counter_uses_per_night"]), counterRechargesAtDawn = (bool)r0["counter_recharges_at_dawn"],
                sealsOnRitualDoor = I(r0["seals_on_ritual_door"]),
                tobyShortcutReachesRitualHall = (bool)r0["toby_shortcut_reaches_ritual_hall"], tobyShortcutReachesCell = (bool)r0["toby_shortcut_reaches_cell"],
                calendarAppears = S(r0, "calendar_appears"), ghostsHuntByDay = (bool)r0["ghosts_hunt_by_day"], deathSkipsRestOfNight = (bool)r0["death_skips_rest_of_night"],
                loseAt = S(r0, "lose_at"), sanityEffects = S(r0, "sanity_effects"), fakeClues = (bool)r0["fake_clues"], fakeGhosts = (bool)r0["fake_ghosts"],
                dreamStarts = S(r0, "dream_starts"), dayZoneLimit = I(r0["day_zone_limit"]), deathCostsGameHours = I(r0["death_costs_game_hours"]),
                nightmareDeathSkipsNight = (bool)r0["nightmare_death_skips_night"], day1CountsAsPrep = (bool)r0["day1_counts_as_prep"],
            };

            d.dayTimeline = List(root["DAY_TIMELINE"]).Select(o => { var a = List(o); return new StoryPhase { name = (string)a[0], hours = (string)a[1], realMinutes = I(a[2]), mood = (string)a[3] }; }).ToList();
            d.difficulty = List(root["DIFFICULTY"]).Select(o => { var a = List(o); return new StoryDifficulty { name = (string)a[0], dayMinutes = I(a[1]), nightMinutes = I(a[2]), speed = (string)a[3], onDeath = (string)a[4], loopNotes = (string)a[5] }; }).ToList();
            d.loopModes = Dict(root["META"]).Select(kv =>
            {
                var m = Dict(kv.Value);
                return new StoryLoopMode
                {
                    key = kv.Key, name = S(m, "name"), unlock = S(m, "unlock"), lose = S(m, "lose"),
                    carry = Strs(m["carry"]), carryKinds = Strs(m["carry_kinds"]), noteCountsAsStar = I(m["note_counts_as_star"]),
                };
            }).ToList();
            d.neverCarried = Strs(root["NEVER_CARRIED"]);
            var co = Dict(root["COOP"]);
            d.coop = new StoryCoop
            {
                sharedCalendar = (bool)co["shared_calendar"], deadPlayerWakesInBedSameNight = (bool)co["dead_player_wakes_in_bed_same_night"],
                counterUsesShared = (bool)co["counter_uses_shared"], twoPersonTasksRequired = (bool)co["two_person_tasks_required"],
                kidSpeedBonus = (float)Convert.ToDouble(co["kid_speed_bonus"], CultureInfo.InvariantCulture),
            };
            var et = Dict(root["ENDING_TOKEN"]);
            d.endingToken = new StoryEndingToken { item = S(et, "item"), origin = S(et, "origin"), how = S(et, "how") };

            d.intro = Dict(root["INTRO"]).Select(kv => new StoryIntro { who = kv.Key, lines = Strs(kv.Value) }).ToList();
            d.peakeDiary = Pages(root["PEAKE_DIARY"]);
            d.kidStageNames = Strs(root["KID_STAGE_NAMES"]);
            d.demonLines = Lines(root["DEMON_LINES"]);
            var cal = Dict(root["CALENDAR"]);
            d.calendar = new StoryCalendar { boxes = I(cal["boxes"]), drawnBy = Strs(cal["drawn_by"]), text = S(cal, "text"), lastBox = S(cal, "last_box") };
            d.systemTexts = Lines(root["SYSTEM_TEXTS"]);
            d.julianTapes = Pages(root["JULIAN_TAPES"]);
            d.julianFreedWhen = (string)root["JULIAN_FREED_WHEN"];
            d.pickupLines = List(root["PICKUP_LINES"]).Select(o => { var a = List(o); return new StoryPickupLine { item = (string)a[0], evelyn = (string)a[1], alex = (string)a[2] }; }).ToList();
            d.achievements = List(root["ACHIEVEMENTS"]).Select(o => { var a = List(o); return new StoryAchievement { name = (string)a[0], condition = (string)a[1] }; }).ToList();
            d.motif = Lines(root["MOTIF"]);
            d.peakeLines = Lines(root["PEAKE_LINES"]);
            d.peakeFreedWhen = (string)root["PEAKE_FREED_WHEN"];
            d.monsters = List(root["MONSTERS"]).Select(o =>
            {
                var m = Dict(o);
                return new StoryMonster
                {
                    key = S(m, "key"), name = S(m, "name"), zones = Strs(m["zones"]), senses = S(m, "senses"), cannot = S(m, "cannot"),
                    escape = S(m, "escape"), counters = Strs(m["counters"]), habit = S(m, "habit"), look = S(m, "look"), fate = S(m, "fate"),
                };
            }).ToList();
        }

        // ----------------------------------------------------------------- tiện ích
        static string S(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var v) ? v as string : null;
        static int I(object o) => Convert.ToInt32(o, CultureInfo.InvariantCulture);
        static List<object> List(object o) => o as List<object> ?? throw new FormatException("Cần mảng JSON");
        static Dictionary<string, object> Dict(object o) => o as Dictionary<string, object> ?? throw new FormatException("Cần object JSON");
        static List<string> Strs(object o) => List(o).Select(x => (string)x).ToList();
        static List<StoryPage> Pages(object o) => List(o).Select(x => { var a = List(x); return new StoryPage { title = (string)a[0], zone = (string)a[1], text = (string)a[2] }; }).ToList();
        static List<StoryLine> Lines(object o) => List(o).Select(x => { var a = List(x); return new StoryLine { when = (string)a[0], text = (string)a[1] }; }).ToList();
    }
}
