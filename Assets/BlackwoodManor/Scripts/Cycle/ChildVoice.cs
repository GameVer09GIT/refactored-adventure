using Blackwood.Core;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Giọng các em và con quỷ (lồng tiếng VI/EN, ElevenLabs): builder gắn clip theo tên "kid_&lt;em&gt;_&lt;i&gt;_&lt;vi|en&gt;" và
    /// "demon_&lt;i&gt;_&lt;vi|en&gt;". Thiếu clip thì chỉ hiện phụ đề.
    /// </summary>
    public class ChildVoice : MonoBehaviour
    {
        [System.Serializable]
        public class Entry { public string name; public AudioClip vi, en; }

        [SerializeField] private Entry[] entries = new Entry[0];
        static ChildVoice inst;
        AudioSource src;

        public void Configure(Entry[] e) => entries = e;

        private void Awake()
        {
            inst = this;
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0f;
        }

        private void OnDestroy() { if (inst == this) inst = null; }

        public static AudioClip Clip(string name)
        {
            if (inst == null) return null;
            foreach (var e in inst.entries) if (e.name == name) return Loc.IsEnglish ? e.en : e.vi;
            return null;
        }

        /// <summary>Phát câu thứ <paramref name="line"/> của em <paramref name="key"/>; trả về độ dài clip (0 nếu không có).</summary>
        public static float Play(string key, int line) => PlayNamed($"kid_{key}_{line}");

        public static float PlayDemon(int line) => PlayNamed($"demon_{line}");

        /// <summary>v11: cuộn băng thứ <paramref name="i"/> của Julian ("julian_tape_&lt;i&gt;_&lt;vi|en&gt;").</summary>
        public static float PlayTape(int i) => PlayNamed($"julian_tape_{i}");

        static float PlayNamed(string name)
        {
            var c = Clip(name);
            if (c == null || inst == null) return 0f;
            inst.src.Stop();
            inst.src.clip = c; inst.src.volume = AudioMix.Voice; inst.src.Play();
            return c.length;
        }
    }
}
