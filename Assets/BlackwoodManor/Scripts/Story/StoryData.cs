using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.Story
{
    // Dữ liệu kịch bản v11 ("Năm Ngày ở Blackwood", 2 quái + 5 hồn ma hiền) đọc từ Docs/Blackwood/story_data_v11.json,
    // file này sinh từ Tools/Story (nguồn duy nhất của kịch bản). Không sửa tay asset — sửa Tools/Story rồi nhập lại.

    [Serializable] public class StoryZone { public string key; public string name; }
    [Serializable] public class StoryKhac { public string from; public string to; }

    [Serializable]
    public class StoryClue
    {
        public string where, zone, reveals;
        public bool star, nightOnly;
        [Tooltip("Co-op: người đọc được manh mối ban đêm này (Evelyn/Alex); trống = ai cũng đọc được")]
        public string coopReader;
    }

    [Serializable] public class StoryRelic { public string name, where, zone, when, note; }
    [Serializable] public class StoryCounter { public string name, element, where, zone, effect; }
    [Serializable] public class StoryWish { public string want, item, where, zone, deliver; }

    [Serializable]
    public class StoryChild
    {
        public string key, name, shortName, element, zone;
        public int age;
        public string trait, deathDate, death, savedFor, look, hunt;
        [Tooltip("v11: cách đốm sáng của em xuất hiện")] public string appear;
        [Tooltip("v11: màu đốm sáng theo hành")] public string wispColor;
        public List<StoryClue> clues = new List<StoryClue>();
        public string dream;
        public StoryRelic relic = new StoryRelic();
        public StoryCounter counter = new StoryCounter();
        [Tooltip("Hành động hóa giải (giai đoạn 3)")] public string action;
        [Tooltip("Em giúp gì khi đã chuyển sang giúp đỡ")] public string help;
        public StoryWish wish = new StoryWish();
        [Tooltip("Vai trò ở trận cuối")] public string finalRole;
        [Tooltip("5 câu theo giai đoạn: Truy sát, Dịu lại, Cảm ơn, Xin nguyện vọng, Sẵn sàng siêu thoát")]
        public List<string> lines = new List<string>();
    }

    [Serializable]
    public class StoryItem
    {
        public string name;
        [Tooltip("A = mở đường, B = sống còn, C = tùy chọn")] public string category;
        public string who, effect, max, where, zone;
    }

    [Serializable] public class StoryStageGain { public string child; public int stage; }
    [Serializable] public class StoryPlanStep { public int night; public string text; public List<StoryStageGain> gains = new List<StoryStageGain>(); }
    [Serializable] public class StoryPlanDay { public int day; public List<string> zones = new List<string>(); }

    [Serializable]
    public class StoryRules
    {
        public int counterUsesPerNight;
        public bool counterRechargesAtDawn;
        public int sealsOnRitualDoor;
        public bool tobyShortcutReachesRitualHall, tobyShortcutReachesCell;
        public string calendarAppears;
        public bool ghostsHuntByDay, deathSkipsRestOfNight;
        public string loseAt, sanityEffects;
        public bool fakeClues, fakeGhosts;
        public string dreamStarts;
        public int dayZoneLimit, deathCostsGameHours;
        public bool nightmareDeathSkipsNight, day1CountsAsPrep;
    }

    [Serializable] public class StoryPhase { public string name, hours; public int realMinutes; public string mood; }
    [Serializable] public class StoryDifficulty { public string name; public int dayMinutes, nightMinutes; public string speed, onDeath, loopNotes; }
    [Serializable] public class StoryPage { public string title, zone, text; }
    [Serializable] public class StoryLine { public string when, text; }
    [Serializable] public class StoryIntro { public string who; public List<string> lines = new List<string>(); }
    [Serializable] public class StoryPickupLine { public string item, evelyn, alex; }
    [Serializable] public class StoryAchievement { public string name, condition; }

    [Serializable]
    public class StoryCalendar
    {
        public int boxes;
        public List<string> drawnBy = new List<string>();
        public string text, lastBox;
    }

    [Serializable]
    public class StoryLoopMode
    {
        public string key, name, unlock, lose;
        public List<string> carry = new List<string>();
        public List<string> carryKinds = new List<string>();
        public int noteCountsAsStar;
    }

    [Serializable]
    public class StoryCoop
    {
        public bool sharedCalendar, deadPlayerWakesInBedSameNight, counterUsesShared, twoPersonTasksRequired;
        public float kidSpeedBonus;
    }

    [Serializable]
    public class StoryMonster
    {
        public string key, name;
        public List<string> zones = new List<string>();
        public string senses, cannot, escape;
        public List<string> counters = new List<string>();
        public string habit, look, fate;
    }

    [Serializable] public class StoryEndingToken { public string item, origin, how; }

    /// <summary>Toàn bộ dữ liệu kịch bản cho game (một asset: Data/Story/BW_StoryData.asset).</summary>
    [CreateAssetMenu(menuName = "Blackwood/Story Data", fileName = "BW_StoryData")]
    public class StoryData : ScriptableObject
    {
        [Header("Nguồn")]
        public string schema;
        public string source;
        [Tooltip("Mã băm SHA-1 của file JSON đã nhập (để test biết asset có khớp file không)")]
        public string jsonHash;

        [Header("Ngũ Hành")]
        [Tooltip("Vòng tương sinh, cũng là thứ tự chết của các em")] public List<string> sinh = new List<string>();
        public List<StoryKhac> khac = new List<StoryKhac>();

        [Header("Khu vực")]
        public List<StoryZone> zones = new List<StoryZone>();
        public List<string> safeZones = new List<string>();
        public List<string> dayReachable = new List<string>();

        [Header("Các em, vật phẩm, lộ trình")]
        public List<StoryChild> children = new List<StoryChild>();
        public List<StoryItem> items = new List<StoryItem>();
        public List<StoryPlanStep> plan = new List<StoryPlanStep>();
        public List<StoryPlanDay> planDayZones = new List<StoryPlanDay>();
        public int days;
        public int spareNight;
        public StoryRules rules = new StoryRules();

        [Header("Thời gian, độ khó, vòng khép kín")]
        public List<StoryPhase> dayTimeline = new List<StoryPhase>();
        public List<StoryDifficulty> difficulty = new List<StoryDifficulty>();
        public List<StoryLoopMode> loopModes = new List<StoryLoopMode>();
        public List<string> neverCarried = new List<string>();
        public StoryCoop coop = new StoryCoop();
        public StoryEndingToken endingToken = new StoryEndingToken();

        [Header("Chữ và lời thoại (tiếng Việt gốc)")]
        public List<StoryIntro> intro = new List<StoryIntro>();
        public List<StoryPage> peakeDiary = new List<StoryPage>();
        public List<string> kidStageNames = new List<string>();
        public List<StoryLine> demonLines = new List<StoryLine>();
        public StoryCalendar calendar = new StoryCalendar();
        public List<StoryLine> systemTexts = new List<StoryLine>();
        public List<StoryPage> julianTapes = new List<StoryPage>();
        public string julianFreedWhen;
        public List<StoryPickupLine> pickupLines = new List<StoryPickupLine>();
        public List<StoryAchievement> achievements = new List<StoryAchievement>();
        public List<StoryLine> motif = new List<StoryLine>();
        [Header("v11: hai quái")] public List<StoryMonster> monsters = new List<StoryMonster>();
        public List<StoryLine> peakeLines = new List<StoryLine>();
        public string peakeFreedWhen;
        public StoryMonster Monster(string key) => monsters.Find(m => m.key == key);

        public StoryChild Child(string key) => children.Find(c => c.key == key);
        public string ZoneName(string key) { var z = zones.Find(x => x.key == key); return z != null ? z.name : key; }
        public string KhacOf(string element) { var k = khac.Find(x => x.from == element); return k != null ? k.to : null; }
        /// <summary>Em kế tiếp trong vòng tương sinh (người nhận nguyện vọng của em này).</summary>
        public StoryChild NextChild(StoryChild c) { int i = children.IndexOf(c); return i < 0 ? null : children[(i + 1) % children.Count]; }
    }
}
