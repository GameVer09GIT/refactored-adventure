using System;
using System.Collections.Generic;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Notebook;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Điểm tương tác của chế độ Năm Ngày, đọc dữ liệu từ StoryData. Một điểm có thể có nhiều hành động (vd. hốc cây sồi: lấy
    /// búp bê ban ngày, đặt búp bê để hóa giải Annie, nhận bức vẽ của Ollie); hành động đầu tiên làm được sẽ được chọn.
    /// </summary>
    public class StoryClueSpot : MonoBehaviour, IInteractable
    {
        public enum Kind
        {
            Clue, Relic, Counter, WishItem, WishDeliver, ResolveAt,
            /// <summary>Đồ trong túi (xà beng, đèn bão, can dầu, chai rỗng) — khóa ở <see cref="Action.item"/>.</summary>
            Item,
            /// <summary>Giếng: múc nước vào chai rỗng (món khắc chế của Rosie).</summary>
            Well,
            /// <summary>Ván chắn đầu đường hầm: cần xà beng.</summary>
            Barrier,
            /// <summary>Tờ ghi chú / bức vẽ: chữ ở TextTable (<see cref="Action.item"/> + ".title" / ".body").</summary>
            Note,
            /// <summary>Trang nhật ký bà Peake số <see cref="Action.index"/>.</summary>
            DiaryPage,
            /// <summary>v11: cuộn băng của Julian số <see cref="Action.index"/> (0..6) — nghe đủ 7 cuộn thì Julian cũng được về.</summary>
            Tape,
        }

        [Serializable]
        public class Action
        {
            public string childKey = "ollie";
            public Kind kind = Kind.Clue;
            [Tooltip("Số thứ tự manh mối (0..3) / trang nhật ký")] public int index;
            [Tooltip("Khóa đồ trong túi (Item) hoặc khóa chữ (Note)")] public string item = "";
            [Tooltip("Hình hiện của vật (ẩn khi đã nhặt / chưa tới lúc; với WishDeliver: hiện khi đã giao)")] public GameObject visual;
        }

        [SerializeField] private List<Action> actions = new List<Action>();

        public void Configure(string key, Kind k, int index, GameObject vis) => Add(key, k, index, vis);
        public StoryClueSpot Add(string key, Kind k, int index, GameObject vis, string item = "")
        {
            actions.Add(new Action { childKey = key, kind = k, index = index, visual = vis, item = item });
            return this;
        }

        static FiveDaysDirector D => FiveDaysDirector.Instance;
        bool off;

        private void Update()
        {
            // Chiến dịch cũ: tắt hẳn (kiểm tra ở Update vì FiveDaysDirector có thể Start sau script này)
            if (D == null || !D.Active)
            {
                if (!off && D != null && Time.timeSinceLevelLoad > 0.5f)
                {
                    off = true;
                    foreach (var c in GetComponents<Collider>()) c.enabled = false;
                    foreach (var a in actions) if (a.visual != null) a.visual.SetActive(false);
                }
                return;
            }
            foreach (var a in actions)
            {
                if (a.visual == null) continue;
                bool show = Visible(a);
                if (a.visual.activeSelf != show) a.visual.SetActive(show);
            }
        }

        static bool Visible(Action a)
        {
            var d = D; var p = d.Child(a.childKey);
            switch (a.kind)
            {
                case Kind.Relic: return p != null && !p.HasRelic && p.Stage < ChildStage.Helping;
                case Kind.ResolveAt: return p != null && p.Stage >= ChildStage.Helping; // kỷ vật đã đặt lại chỗ cũ
                case Kind.Counter: return p != null && !p.HasCounterItem;
                case Kind.WishItem: return p != null && p.Stage == ChildStage.Helping && !p.HasWishItem;
                case Kind.WishDeliver: return p != null && p.Stage >= ChildStage.Ready;
                case Kind.Item: return d.Items.Count(a.item) < CycleInventory.Max(a.item);
                case Kind.Barrier: return !d.Items.Has(CycleInventory.BoardsOpen);
                default: return true;
            }
        }

        // ---------------------------------------------------------------- chọn hành động
        Action Current
        {
            get
            {
                if (D == null || !D.Active) return null;
                foreach (var a in actions) if (Can(a)) return a;
                return null;
            }
        }

        public string Prompt
        {
            get
            {
                var a = Current;
                if (a != null) return PromptOf(a);
                // Không làm được gì: chỉ báo lý do có ích (kỷ vật ban đêm, giao quá sớm, thiếu xà beng / chai)
                foreach (var b in actions)
                {
                    string why = WhyNot(b);
                    if (!string.IsNullOrEmpty(why)) return why;
                }
                return "";
            }
        }

        public bool CanInteract() => GameFlow.IsPlaying && Current != null;

        static string PromptOf(Action a)
        {
            var d = D; var sd = d.Story.Child(a.childKey);
            switch (a.kind)
            {
                case Kind.Clue: return string.Format(T.Get("prompt.read"), StoryText.ClueWhere(sd, Idx(sd, a)).Split('—')[0].Trim());
                case Kind.Relic: return string.Format(T.Get("cycle.take"), StoryText.Relic(sd));
                case Kind.Counter: return string.Format(T.Get("cycle.take"), StoryText.Counter(sd));
                case Kind.WishItem: return string.Format(T.Get("cycle.take"), StoryText.WishItem(sd));
                case Kind.WishDeliver: return string.Format(T.Get("cycle.deliver"), StoryText.WishItem(sd));
                case Kind.ResolveAt: return string.Format(T.Get("cycle.resolve_at"), StoryText.Relic(sd), sd.shortName);
                case Kind.Item: return string.Format(T.Get("cycle.take"), T.Get("cycle.item." + a.item));
                case Kind.Well: return T.Get("cycle.well_fill");
                case Kind.Barrier: return T.Get("cycle.boards_pry");
                case Kind.Note: return string.Format(T.Get("prompt.read"), T.Get(a.item + ".title"));
                case Kind.DiaryPage: return string.Format(T.Get("prompt.read"), StoryText.DiaryTitle(d.Story, a.index));
                case Kind.Tape: return string.Format(T.Get("v11.tape.prompt"), StoryText.TapeTitle(d.Story, a.index));
            }
            return "";
        }

        static string WhyNot(Action a)
        {
            var d = D; var p = d.Child(a.childKey); var sd = d.Story.Child(a.childKey);
            switch (a.kind)
            {
                case Kind.Relic:
                    return p != null && !p.HasRelic && p.Stage < ChildStage.Helping && sd.relic.when == "day" && d.Clock.IsNight ? RelicNightText(sd) : "";
                case Kind.WishDeliver:
                    if (p != null && p.HasWishItem)
                    {
                        var rec = d.Story.NextChild(sd);
                        return string.Format(T.Get("cycle.wish_not_ready"), rec.shortName);
                    }
                    return "";
                case Kind.ResolveAt:
                    if (p == null || p.Stage != ChildStage.Calmed || !p.HasRelic) return "";
                    if (!d.Clock.IsNight) return T.Get("cycle.resolve_night");
                    if (!p.CounterUsedTonight) return string.Format(T.Get("cycle.resolve_counter_first"), StoryText.Counter(sd));
                    return NeedsRain(a.childKey) && !d.IsRaining ? T.Get("cycle.resolve_rain") : "";
                case Kind.Well: return d.Items.Has(CycleInventory.BottleEmpty) ? "" : T.Get("cycle.well_need_bottle");
                case Kind.Barrier: return d.Items.Has(CycleInventory.BoardsOpen) ? "" : T.Get("cycle.boards_need_crowbar");
                case Kind.Item: return d.Items.Count(a.item) >= CycleInventory.Max(a.item) ? T.Get("cycle.item_full") : "";
            }
            return "";
        }

        static string RelicNightText(Story.StoryChild sd)
        {
            string note = StoryText.RelicNote(sd);
            return string.IsNullOrEmpty(note) ? T.Get("cycle.relic_night") : char.ToUpper(note[0]) + note.Substring(1) + ".";
        }

        static bool NeedsRain(string key)
        {
            var g = FindGhost(key);
            return g != null && g.Config != null ? g.Config.resolveNeedsRain : key == "rosie";
        }

        static int Idx(Story.StoryChild sd, Action a) => Mathf.Clamp(a.index, 0, sd.clues.Count - 1);

        static bool Can(Action a)
        {
            var d = D; var p = d.Child(a.childKey); var sd = d.Story.Child(a.childKey);
            bool kidKind = a.kind <= Kind.ResolveAt; // đồ trong túi, giếng, ván chắn, ghi chú không gắn với em nào
            if (kidKind && sd == null) return false;
            switch (a.kind)
            {
                case Kind.Clue: { var cl = sd.clues[Idx(sd, a)]; return !cl.nightOnly || d.Clock.IsNight; }
                case Kind.Relic: return p != null && !p.HasRelic && p.Stage < ChildStage.Helping && (sd.relic.when != "day" || !d.Clock.IsNight);
                case Kind.Counter: return p != null && !p.HasCounterItem;
                case Kind.WishItem: return p != null && p.Stage == ChildStage.Helping && !p.HasWishItem;
                case Kind.WishDeliver:
                {
                    if (p == null || !p.HasWishItem || p.Stage != ChildStage.Helping) return false;
                    var rp = d.Child(d.Story.NextChild(sd).key);
                    return rp != null && rp.Stage >= ChildStage.Helping;
                }
                case Kind.ResolveAt:
                    return p != null && p.Stage == ChildStage.Calmed && p.HasRelic && p.CounterUsedTonight && d.Clock.IsNight && (!NeedsRain(a.childKey) || d.IsRaining);
                case Kind.Item: return d.Items.Count(a.item) < CycleInventory.Max(a.item);
                case Kind.Well: return d.Items.Has(CycleInventory.BottleEmpty) && d.Items.Count(CycleInventory.BottleFull) < CycleInventory.Max(CycleInventory.BottleFull);
                case Kind.Barrier: return d.Items.Has(CycleInventory.Crowbar) && !d.Items.Has(CycleInventory.BoardsOpen);
                case Kind.Note: case Kind.DiaryPage: case Kind.Tape: return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- làm
        public void Interact()
        {
            var a = Current;
            if (a == null) return;
            var d = D; var p = d.Child(a.childKey); var sd = d.Story.Child(a.childKey);
            bool nightInZone = d.Clock.IsNight && d.Rage.ContainsKey(a.childKey);
            switch (a.kind)
            {
                case Kind.Clue:
                {
                    int i = Idx(sd, a);
                    var cl = sd.clues[i];
                    string title = StoryText.ClueWhere(sd, i).Split('—')[0].Trim();
                    string body = StoryText.ClueReveals(sd, i);
                    bool diary = cl.where.StartsWith("Nhật ký");
                    // trang nhật ký bà Peake: hiện nguyên văn trang ứng với ngày chết của em
                    if (diary)
                    {
                        int pg = d.Story.peakeDiary.FindIndex(x => x.title.StartsWith(sd.deathDate.Split(' ')[0]));
                        if (pg >= 0) { title = StoryText.DiaryTitle(d.Story, pg); body = StoryText.DiaryText(d.Story, pg); }
                    }
                    Open(title, body, diary ? ChronoYear.Y1924 : ChronoYear.Present);
                    if (nightInZone) d.Rage[a.childKey].Add(ZoneRage.ReadClue);
                    if (p.ReadClue(i, cl.star)) d.NotifyStage(p);
                    if (diary) d.CheckDiary();
                    break;
                }
                case Kind.Relic:
                    p.TakeRelic();
                    if (nightInZone) d.Rage[a.childKey].Add(ZoneRage.OwnRelic);
                    Say(sd.relic.name, StoryText.Relic(sd));
                    break;
                case Kind.Counter:
                    p.TakeCounterItem();
                    if (nightInZone) d.Rage[a.childKey].Add(ZoneRage.PickupItem);
                    Say(sd.counter.name, StoryText.Counter(sd));
                    break;
                case Kind.WishItem:
                    p.TakeWishItem();
                    BlackwoodHUD.Toast(string.Format(T.Get("cycle.received"), StoryText.WishItem(sd)));
                    break;
                case Kind.WishDeliver:
                {
                    var rp = d.Child(d.Story.NextChild(sd).key);
                    if (p.DeliverWish(rp)) { d.NotifyStage(p); BlackwoodHUD.Subtitle(StoryText.WishDeliver(sd), 4f); }
                    break;
                }
                case Kind.ResolveAt:
                    if (p.TryResolve(d.Clock.IsNight))
                    {
                        var g = FindGhost(a.childKey);
                        if (g != null) g.Resolved(d, p);
                        else { var an = FindFirstObjectByType<AnnieFogGame>(); if (an != null && an.Key == a.childKey) an.Resolved(d, p); else d.NotifyStage(p); }
                    }
                    break;
                case Kind.Item:
                    if (d.Items.Add(a.item)) BlackwoodHUD.Toast(string.Format(T.Get("cycle.received"), T.Get("cycle.item." + a.item)));
                    break;
                case Kind.Well:
                    if (d.Items.FillBottle())
                    {
                        var rosie = d.Child("rosie"); if (rosie != null && !rosie.HasCounterItem) rosie.TakeCounterItem();
                        Say(d.Story.Child("rosie")?.counter.name ?? "", T.Get("cycle.well_filled"));
                    }
                    break;
                case Kind.Barrier:
                    d.Items.Add(CycleInventory.BoardsOpen);
                    BlackwoodHUD.Toast(T.Get("cycle.boards_open"));
                    break;
                case Kind.Note:
                    Open(T.Get(a.item + ".title"), T.Get(a.item + ".body"), ChronoYear.Present);
                    break;
                case Kind.Tape:
                {
                    bool first = d.Items.Add(CycleInventory.Tape(a.index));
                    Open(StoryText.TapeTitle(d.Story, a.index), StoryText.TapeBody(d.Story, a.index), ChronoYear.Present);
                    ChildVoice.PlayTape(a.index);
                    if (first) BlackwoodHUD.Toast(string.Format(T.Get("v11.tape.count"), d.TapesHeard, CycleInventory.TapeCount));
                    if (first && d.TapesHeard >= CycleInventory.TapeCount) AchievementService.Unlock("v11_all_tapes");
                    break;
                }
                case Kind.DiaryPage:
                    Open(StoryText.DiaryTitle(d.Story, a.index), StoryText.DiaryText(d.Story, a.index), ChronoYear.Y1924);
                    d.Items.Add(a.index == 0 ? CycleInventory.DiaryFirst : CycleInventory.DiaryLast);
                    d.CheckDiary();
                    break;
            }
        }

        static ChildGhostAI FindGhost(string key)
        {
            foreach (var g in FindObjectsByType<ChildGhostAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.Key == key) return g;
            return null;
        }

        static void Say(string itemVi, string fallback)
        {
            var d = D;
            int i = d.Story.pickupLines.FindIndex(x => x.item == itemVi);
            bool alex = GameManager.Instance != null && GameManager.Instance.Character == PlayerCharacter.Alex;
            BlackwoodHUD.Subtitle(i >= 0 ? StoryText.Pickup(d.Story, i, alex) : fallback, 3.5f);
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
