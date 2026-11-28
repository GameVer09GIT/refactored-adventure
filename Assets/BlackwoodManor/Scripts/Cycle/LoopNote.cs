using System.Linq;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Notebook;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Ghi chú của chính người chơi từ ván trước (vòng khép kín, chế độ Thường): nằm ở trại Nhà Hale, chỉ hiện khi đã từng
    /// tua lại. Liệt kê tên thật các em đã biết và khu đã thấy kỷ vật; đọc lần đầu: "Đây là… chữ của mình?".
    /// Đọc xong, mỗi em đã biết tên được tính thêm 1 manh mối ★.
    /// </summary>
    public class LoopNote : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private GameObject tallyMarks;
        public void Configure(GameObject vis, GameObject tally) { visual = vis; tallyMarks = tally; }

        LoopMemory mem; bool ready, shown;

        void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null) return;
            if (!ready && Time.timeSinceLevelLoad > 0.5f)
            {
                ready = true;
                mem = d.Active && !d.Nightmare ? d.Loop : null;
                bool on = mem != null && mem.HasNote;
                if (visual != null) visual.SetActive(on);
                if (tallyMarks != null)
                {
                    tallyMarks.SetActive(on);
                    // mỗi lần tua lại = năm vạch (năm ngày đã sống), tối đa số vạch có sẵn
                    if (on) for (int i = 0; i < tallyMarks.transform.childCount; i++) tallyMarks.transform.GetChild(i).gameObject.SetActive(i < mem.Loops * 5);
                }
                foreach (var c in GetComponents<Collider>()) c.enabled = on;
            }
        }

        public string Prompt => string.Format(T.Get("prompt.read"), T.Get("v11.loopnote.title"));
        public bool CanInteract() => GameFlow.IsPlaying && mem != null && mem.HasNote;

        public void Interact()
        {
            var d = FiveDaysDirector.Instance; if (d == null || mem == null) return;
            var names = mem.Names.Select(k => d.Story.Child(k)).Where(c => c != null).Select(c => c.shortName).ToList();
            var relics = mem.Relics.Select(k => d.Story.Child(k)).Where(c => c != null).Select(c => d.Story.ZoneName(c.relic.zone)).Distinct().ToList();
            string body = string.Format(T.Get("v11.loopnote.body"), mem.Loops,
                names.Count > 0 ? string.Join(", ", names) : T.Get("v11.loopnote.none"),
                relics.Count > 0 ? string.Join("; ", relics) : T.Get("v11.loopnote.none"));
            var doc = ScriptableObject.CreateInstance<DocumentData>();
            doc.SetBasic("v11_loopnote", T.Get("v11.loopnote.title"), ChronoYear.Present, body);
            if (DocumentReaderUI.Instance != null) DocumentReaderUI.Instance.Open(doc, false); else BlackwoodHUD.Subtitle(body, 6f);
            if (!shown)
            {
                shown = true;
                d.Say(T.Get("v11.loopnote.first"), 3.5f);
                AchievementService.Unlock("v11_own_note");
                d.ApplyLoopNote();
            }
        }
    }
}
