using System.Collections.Generic;
using System.Linq;
using Blackwood.Cycle;
using NUnit.Framework;

namespace Blackwood.Tests
{
    public class CycleTests
    {
        static readonly int[] Normal = { 6, 1, 7, 9, 7 }; // phút thật 5 buổi (kịch bản v10, độ khó Thường)

        [Test]
        public void ClockRunsThroughFivePhasesInScriptedRealTime()
        {
            var c = new GameClock(5, Normal);
            var ev = new List<ClockEvent>();
            Assert.AreEqual("07:00", c.ClockText);
            c.Advance(6 * 60f, ev);                    // hết buổi Sáng
            Assert.AreEqual(DayPhase.Dusk, c.Phase);
            Assert.AreEqual("17:00", c.ClockText);
            c.Advance(60f, ev);                         // hết Hoàng hôn
            Assert.AreEqual(DayPhase.Evening, c.Phase);
            Assert.IsTrue(c.IsNight);
            c.Advance((7 + 9 + 7) * 60f, ev);           // hết đêm → bình minh
            Assert.AreEqual(2, c.Day);
            Assert.AreEqual(DayPhase.Morning, c.Phase);
            CollectionAssert.AreEqual(new[] { ClockEventKind.PhaseChanged, ClockEventKind.PhaseChanged, ClockEventKind.PhaseChanged, ClockEventKind.PhaseChanged, ClockEventKind.Dawn },
                ev.Select(e => e.Kind).ToArray());
        }

        [Test]
        public void ClockMidPhaseInterpolatesAndShowsWrappedHour()
        {
            var c = new GameClock(5, Normal);
            c.Advance(6 * 60f + 60f + 7 * 60f + 4.5f * 60f); // nửa buổi Nửa đêm (00:00–03:00) → 01:30
            Assert.AreEqual(DayPhase.Midnight, c.Phase);
            Assert.AreEqual("01:30", c.ClockText);
        }

        [Test]
        public void SleepByDayGoesToNightAndByNightToNextMorning()
        {
            var c = new GameClock(5, Normal);
            c.Sleep();
            Assert.AreEqual("21:00", c.ClockText); Assert.AreEqual(1, c.Day); Assert.IsTrue(c.IsNight);
            c.Sleep();
            Assert.AreEqual("07:00", c.ClockText); Assert.AreEqual(2, c.Day); Assert.IsFalse(c.IsNight);
        }

        [Test]
        public void DeathCostsTwoHoursAndCanReachDawn()
        {
            var c = new GameClock(5, Normal);
            c.Set(1, GameClock.NightStart + 60);        // 22:00
            c.AddGameMinutes(120);
            Assert.AreEqual("00:00", c.ClockText); Assert.AreEqual(DayPhase.Midnight, c.Phase);
            c.Set(1, GameClock.DayLength - 30);         // 05:30
            var ev = new List<ClockEvent>();
            c.AddGameMinutes(120, ev);
            Assert.AreEqual(2, c.Day); Assert.AreEqual(ClockEventKind.Dawn, ev.Last().Kind);
        }

        [Test]
        public void LoseAtDawnAfterNightFive()
        {
            var c = new GameClock(5, Normal);
            c.Set(5, GameClock.NightStart);
            var ev = new List<ClockEvent>();
            c.Sleep(ev);
            Assert.IsTrue(c.IsLost);
            Assert.AreEqual(ClockEventKind.Lost, ev.Last().Kind);
            c.Advance(9999f);                            // đã thua thì đứng yên
            Assert.AreEqual(5, c.Day);
        }

        [Test]
        public void DifficultyScalesDayAndNightSeparately()
        {
            var easy = new GameClock(5, Normal, 9f / 7f, 1f);
            var nightmare = new GameClock(5, Normal, 5f / 7f, 25f / 23f);
            Assert.AreEqual(9f * 60f, easy.RealSeconds(DayPhase.Morning) + easy.RealSeconds(DayPhase.Dusk), 0.01f);
            Assert.AreEqual(25f * 60f, nightmare.RealSeconds(DayPhase.Evening) + nightmare.RealSeconds(DayPhase.Midnight) + nightmare.RealSeconds(DayPhase.PreDawn), 0.01f);
        }

        [Test]
        public void ChildGoesThroughFourStagesInScriptedOrder()
        {
            var ollie = new ChildProgress("ollie"); var annie = new ChildProgress("annie");
            Assert.IsFalse(ollie.ReadClue(1, false));
            Assert.IsFalse(ollie.ReadClue(0, true));
            Assert.AreEqual(ChildStage.Hunting, ollie.Stage);
            Assert.IsTrue(ollie.ReadClue(2, true));                       // 2 manh mối ★ → dịu lại
            Assert.AreEqual(ChildStage.Calmed, ollie.Stage);
            ollie.TakeRelic();
            Assert.IsFalse(ollie.TryResolve(true), "chưa dùng món khắc chế");
            Assert.IsFalse(ollie.ApplyCounter(false), "ban ngày không dùng được");
            Assert.IsTrue(ollie.ApplyCounter(true));
            Assert.IsFalse(ollie.TryResolve(false), "hóa giải chỉ ban đêm");
            Assert.IsTrue(ollie.TryResolve(true));
            Assert.AreEqual(ChildStage.Helping, ollie.Stage);
            ollie.TakeWishItem();
            Assert.IsFalse(ollie.DeliverWish(annie), "Annie chưa ở giai đoạn 3");
            annie.ReadClue(0, true); annie.ReadClue(2, true); annie.TakeRelic(); annie.ApplyCounter(true); annie.TryResolve(true);
            Assert.IsTrue(ollie.DeliverWish(annie));
            Assert.AreEqual(ChildStage.Ready, ollie.Stage);
        }

        [Test]
        public void CounterHasNoEffectBeforeCalmedAndResetsAtDawn()
        {
            var c = new ChildProgress("ollie");
            Assert.IsFalse(c.ApplyCounter(true));
            c.LoopNoteCountsAsStar = true;
            Assert.IsTrue(c.ReadClue(0, true), "ghi chú ván trước thay 1 manh mối ★");
            Assert.IsTrue(c.ApplyCounter(true));
            c.OnDawn();
            Assert.IsFalse(c.CounterUsedTonight);
        }

        [Test]
        public void ChildProgressRoundTripsThroughSave()
        {
            var a = new ChildProgress("toby");
            a.ReadClue(0, true); a.ReadClue(3, false); a.ReadClue(2, true); a.TakeRelic(); a.NoteCaught(); a.NoteCaught();
            var b = new ChildProgress("toby");
            b.Deserialize(a.Serialize());
            Assert.AreEqual(a.Stage, b.Stage); Assert.IsTrue(b.HasRelic); Assert.AreEqual(2, b.TimesCaughtPlayer);
            CollectionAssert.AreEquivalent(a.CluesRead, b.CluesRead);
            Assert.AreEqual(2, b.StarCluesRead);
        }

        [Test]
        public void CounterChargesThreePerNight()
        {
            var ch = new CounterCharges(3);
            Assert.IsTrue(ch.TryUse()); Assert.IsTrue(ch.TryUse()); Assert.IsTrue(ch.TryUse());
            Assert.IsFalse(ch.TryUse());
            ch.OnDawn();
            Assert.AreEqual(3, ch.Left);
        }

        [Test]
        public void ZoneRageFollowsTableAndCapsAt45Percent()
        {
            var r = new ZoneRage();
            Assert.AreEqual(1f, r.Multiplier(1, ChildStage.Hunting, ChildStage.Hunting), 1e-5f);
            r.Add(ZoneRage.OwnRelic); r.Add(ZoneRage.ReadClue);
            Assert.AreEqual(1.11f, r.Multiplier(1, ChildStage.Hunting, ChildStage.Hunting), 1e-5f);
            Assert.AreEqual(1.21f, r.Multiplier(4, ChildStage.Hunting, ChildStage.Hunting), 1e-5f);
            Assert.AreEqual(0.96f, r.Multiplier(1, ChildStage.Calmed, ChildStage.Hunting), 1e-5f);
            Assert.AreEqual(0.76f, r.Multiplier(1, ChildStage.Calmed, ChildStage.Helping), 1e-5f);
            for (int i = 0; i < 30; i++) r.Add(ZoneRage.CaughtPlayer);
            Assert.AreEqual(1.45f, r.Multiplier(5, ChildStage.Hunting, ChildStage.Hunting), 1e-5f);
        }
    }
}
