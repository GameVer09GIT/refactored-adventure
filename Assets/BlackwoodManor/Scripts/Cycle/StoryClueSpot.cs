using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Notebook;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Điểm tương tác của chế độ Năm Ngày, đọc dữ liệu từ StoryData theo em + loại:
    /// manh mối (mở trang đọc; ★ đọc được ban ngày), kỷ vật (có thể chỉ lấy ban ngày), món khắc chế, vật nguyện vọng
    /// (chỉ hiện khi em đã ở giai đoạn 3) và nơi giao nguyện vọng.
    /// </summary>
    public class StoryClueSpot : MonoBehaviour, IInteractable
    {
        public enum Kind { Clue, Relic, Counter, WishItem, WishDeliver }

        [SerializeField] private string childKey = "ollie";
        [SerializeField] private Kind kind = Kind.Clue;
        [Tooltip("Số thứ tự manh mối (0..3) khi Kind = Clue")]
        [SerializeField] private int clueIndex;
        [Tooltip("Hình hiện của vật (ẩn khi đã nhặt / chưa tới lúc)")]
        [SerializeField] private GameObject visual;
        [Tooltip("Bản thử M0 chỉ có Ollie: coi em nhận nguyện vọng đã ở giai đoạn 3")]
        [SerializeField] private bool m0AssumeRecipientReady = true;

        public void Configure(string key, Kind k, int index, GameObject vis) { childKey = key; kind = k; clueIndex = index; visual = vis; }

        FiveDaysDirector D => FiveDaysDirector.Instance;
        ChildProgress P => D != null ? D.Child(childKey) : null;

        bool off;

        private void Update()
        {
            // Chiến dịch cũ: tắt hẳn (kiểm tra ở Update vì FiveDaysDirector có thể Start sau script này)
            if (D == null || !D.Active)
            {
                if (!off && D != null && Time.timeSinceLevelLoad > 0.5f) { off = true; foreach (var c in GetComponents<Collider>()) c.enabled = false; if (visual != null) visual.SetActive(false); }
                return;
            }
            if (visual == null || P == null) return;
            bool show = kind switch
            {
                Kind.Relic => !P.HasRelic && P.Stage < ChildStage.Helping,
                Kind.Counter => !P.HasCounterItem,
                Kind.WishItem => P.Stage == ChildStage.Helping && !P.HasWishItem,
                _ => true,
            };
            if (visual.activeSelf != show) visual.SetActive(show);
        }

        public string Prompt
        {
            get
            {
                var sd = D?.Story?.Child(childKey); if (sd == null) return "";
                switch (kind)
                {
                    case Kind.Clue: return string.Format(T.Get("prompt.read"), sd.clues[Mathf.Clamp(clueIndex, 0, sd.clues.Count - 1)].where.Split('—')[0].Trim());
                    case Kind.Relic: return !D.Clock.IsNight || sd.relic.when != "day" ? string.Format(T.Get("cycle.take"), sd.relic.name) : T.Get("cycle.relic_night");
                    case Kind.Counter: return string.Format(T.Get("cycle.take"), sd.counter.name);
                    case Kind.WishItem: return string.Format(T.Get("cycle.take"), sd.wish.item);
                    default: return P != null && P.HasWishItem ? string.Format(T.Get("cycle.deliver"), sd.wish.item) : T.Get("cycle.hollow");
                }
            }
        }

        public bool CanInteract()
        {
            var p = P; var sd = D?.Story?.Child(childKey);
            if (p == null || sd == null || !GameFlow.IsPlaying) return false;
            switch (kind)
            {
                case Kind.Clue:
                    var cl = sd.clues[Mathf.Clamp(clueIndex, 0, sd.clues.Count - 1)];
                    return !cl.nightOnly || D.Clock.IsNight;
                case Kind.Relic: return !p.HasRelic && p.Stage < ChildStage.Helping;
                case Kind.Counter: return !p.HasCounterItem;
                case Kind.WishItem: return p.Stage == ChildStage.Helping && !p.HasWishItem;
                default: return true;
            }
        }

        public void Interact()
        {
            var d = D; var p = P; var sd = d?.Story?.Child(childKey);
            if (p == null || sd == null) return;
            switch (kind)
            {
                case Kind.Clue:
                {
                    var cl = sd.clues[Mathf.Clamp(clueIndex, 0, sd.clues.Count - 1)];
                    string title = cl.where.Split('—')[0].Trim();
                    string body = cl.reveals;
                    // trang nhật ký bà Peake: hiện nguyên văn trang ứng với ngày chết của em
                    if (cl.where.StartsWith("Nhật ký"))
                    {
                        var page = d.Story.peakeDiary.Find(x => x.title.StartsWith(sd.deathDate));
                        if (page != null) body = page.text;
                    }
                    Open(title, body, cl.where.StartsWith("Nhật ký") ? ChronoYear.Y1924 : ChronoYear.Present);
                    if (d.Clock.IsNight && d.Rage.TryGetValue(childKey, out var rg)) rg.Add(ZoneRage.ReadClue);
                    if (p.ReadClue(clueIndex, cl.star)) d.NotifyStage(p);
                    break;
                }
                case Kind.Relic:
                    if (sd.relic.when == "day" && d.Clock.IsNight) { BlackwoodHUD.Toast(T.Get("cycle.relic_night")); return; }
                    p.TakeRelic();
                    if (d.Clock.IsNight && d.Rage.TryGetValue(childKey, out var r1)) r1.Add(ZoneRage.OwnRelic);
                    Say(sd.relic.name);
                    break;
                case Kind.Counter:
                    p.TakeCounterItem();
                    Say(sd.counter.name);
                    break;
                case Kind.WishItem:
                    p.TakeWishItem();
                    BlackwoodHUD.Toast(sd.wish.item);
                    break;
                case Kind.WishDeliver:
                {
                    if (!p.HasWishItem) { BlackwoodHUD.Toast(T.Get("cycle.hollow")); return; }
                    var rec = d.Story.NextChild(sd);
                    var rp = d.Child(rec.key);
                    // Bản thử M0 chỉ có Ollie: em nhận chưa có trong game thì coi như đã ở giai đoạn 3
                    if (m0AssumeRecipientReady && rp.Stage < ChildStage.Helping && !HasGhost(rec.key)) ForceHelping(rp);
                    if (p.DeliverWish(rp)) { d.NotifyStage(p); BlackwoodHUD.Toast(sd.wish.deliver); }
                    else BlackwoodHUD.Toast(string.Format(T.Get("cycle.wish_not_ready"), rec.shortName));
                    break;
                }
            }
        }

        static bool HasGhost(string key)
        {
            foreach (var g in FindObjectsByType<ChildGhostAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.Key == key) return true;
            return false;
        }

        static void ForceHelping(ChildProgress c)
        {
            c.ReadClue(100, true); c.ReadClue(101, true); c.TakeRelic(); c.ApplyCounter(true); c.TryResolve(true);
        }

        void Say(string item)
        {
            var line = D.Story.pickupLines.Find(x => x.item == item);
            bool alex = GameManager.Instance != null && GameManager.Instance.Character == PlayerCharacter.Alex;
            BlackwoodHUD.Subtitle(line != null ? (alex ? line.alex : line.evelyn) : item, 3.5f);
        }

        static void Open(string title, string body, ChronoYear year)
        {
            var doc = ScriptableObject.CreateInstance<DocumentData>();
            doc.SetBasic("v10_" + title.GetHashCode(), title, year, body);
            if (DocumentReaderUI.Instance != null) DocumentReaderUI.Instance.Open(doc, false);
            else BlackwoodHUD.Subtitle(title + "\n" + body, 6f);
        }
    }
}
