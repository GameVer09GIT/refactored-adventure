using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>Lưu <see cref="LoopMemory"/> và cờ đã thắng Năm Ngày (mở chế độ Ác Mộng) trong PlayerPrefs.</summary>
    public static class LoopMemoryStore
    {
        const string Key = "kh_v11_loop", WonKey = "kh_v11_won";

        public static LoopMemory Load() => LoopMemory.Parse(PlayerPrefs.GetString(Key, ""));
        public static void Save(LoopMemory m) { PlayerPrefs.SetString(Key, m.ToString()); PlayerPrefs.Save(); }
        public static void Clear() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }

        /// <summary>Đã thắng Năm Ngày ít nhất một lần → mở chế độ Ác Mộng.</summary>
        public static bool NightmareUnlocked => PlayerPrefs.GetInt(WonKey, 0) == 1;
        public static void MarkWon() { PlayerPrefs.SetInt(WonKey, 1); PlayerPrefs.Save(); }
    }
}
