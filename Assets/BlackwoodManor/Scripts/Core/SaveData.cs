using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackwood.Core
{
    /// <summary>
    /// Dữ liệu lưu game (JSON). Không lưu pixel ảnh, chỉ lưu id manh mối.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>v1: bản Khóa Hồn gốc. v2: thêm nhân vật.</summary>
        public const int CurrentVersion = 2;
        public int version = CurrentVersion;
        /// <summary>Tên enum PlayerCharacter.</summary>
        public string character = PlayerCharacter.Evelyn.ToString();
        /// <summary>Thời điểm lưu (DateTime.Ticks giờ máy) — hiển thị trong danh sách ô lưu.</summary>
        public long savedAtTicks;
        /// <summary>Tổng thời gian chơi (giây).</summary>
        public float playSeconds;
        public string stage = GameStage.Stage0_Gate.ToString();
        public string checkpointId = "";
        public List<string> flags = new List<string>();
        /// <summary>Id các Pickup/ReadableDocument đã nhặt (không xuất hiện lại).</summary>
        public List<string> collected = new List<string>();
        /// <summary>Id các cửa đã mở khóa.</summary>
        public List<string> unlockedDoors = new List<string>();
        /// <summary>Id chìa khóa đang có.</summary>
        public List<string> keys = new List<string>();
        public List<string> notebookEntries = new List<string>();
        public List<string> notebookSeen = new List<string>();
        public List<string> photoClues = new List<string>();
        public float battery = 100f;
        public int film = 8;
        public float sanity = 100f;
        // Pin riêng từng dụng cụ (thêm sau; save cũ không có thì null → dùng "battery" cho đèn pin)
        public float[] cellCharge;
        public int[] cellSpares;
        // Chế độ Năm Ngày (kịch bản v10)
        public string mode = GameMode.Classic.ToString();
        public int cycleDay = 1;
        public bool nightmare;
        public float cycleMinute;
        public bool cycleLost;
        /// <summary>Tiến độ từng em: "key=chuỗi ChildProgress.Serialize".</summary>
        public List<string> childStates = new List<string>();
        public int counterLeft = 3;
        public int cycleDeaths;
        public List<string> dreamsSeen = new List<string>();
        public float[] zoneRage;
        /// <summary>Lượt món khắc chế còn lại trong đêm của từng em (theo thứ tự StoryData.children).</summary>
        public int[] counterLeftPer;
        /// <summary>Túi đồ của chế độ Năm Ngày: "khóa=số lượng" (xà beng, đèn bão, can dầu, chai…).</summary>
        public List<string> cycleItems = new List<string>();
        public GameMode ModeValue => System.Enum.TryParse(mode, out GameMode m) ? m : GameMode.Classic;

        public string ToJson(bool pretty = true) => JsonUtility.ToJson(this, pretty);

        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(json);
                if (d == null) return null;
                d.flags ??= new List<string>();
                d.collected ??= new List<string>();
                d.unlockedDoors ??= new List<string>();
                d.keys ??= new List<string>();
                d.notebookEntries ??= new List<string>();
                d.notebookSeen ??= new List<string>();
                d.photoClues ??= new List<string>();
                d.childStates ??= new List<string>();
                d.dreamsSeen ??= new List<string>();
                d.cycleItems ??= new List<string>();
                if (string.IsNullOrEmpty(d.mode)) d.mode = GameMode.Classic.ToString();
                // v1 → v2: chưa có nhân vật thì mặc định Evelyn
                if (d.version < 2 || string.IsNullOrEmpty(d.character)) d.character = PlayerCharacter.Evelyn.ToString();
                d.version = CurrentVersion;
                return d;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public PlayerCharacter CharacterValue =>
            Enum.TryParse(character, out PlayerCharacter c) ? c : PlayerCharacter.Evelyn;

        public GameStage StageValue =>
            Enum.TryParse(stage, out GameStage s) ? s : GameStage.Stage0_Gate;
    }
}
