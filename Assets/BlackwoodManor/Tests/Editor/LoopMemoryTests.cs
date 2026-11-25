using Blackwood.Cycle;
using NUnit.Framework;

namespace Blackwood.Tests
{
    /// <summary>Kịch bản v11 §13: vòng khép kín — ghi nhớ sau ván thua, ghi chú thay 1 manh mối ★.</summary>
    public class LoopMemoryTests
    {
        [Test]
        public void RecordLossRemembersNamesAndRelics()
        {
            var calm = new ChildProgress("ollie"); calm.ReadClue(1, true); calm.ReadClue(2, true);
            var relicOnly = new ChildProgress("annie"); relicOnly.TakeRelic();
            var none = new ChildProgress("rosie"); none.ReadClue(1, true);
            var m = new LoopMemory();
            m.RecordLoss(new[] { calm, relicOnly, none });
            Assert.AreEqual(1, m.Loops);
            Assert.IsTrue(m.HasNote);
            CollectionAssert.AreEquivalent(new[] { "ollie" }, m.Names);
            CollectionAssert.AreEquivalent(new[] { "annie" }, m.Relics);
        }

        [Test]
        public void RoundTripsThroughString()
        {
            var m = new LoopMemory { Loops = 2 };
            m.Names.Add("toby"); m.Names.Add("henry"); m.Relics.Add("rosie");
            var p = LoopMemory.Parse(m.ToString());
            Assert.AreEqual(2, p.Loops);
            CollectionAssert.AreEquivalent(m.Names, p.Names);
            CollectionAssert.AreEquivalent(m.Relics, p.Relics);
            Assert.IsFalse(LoopMemory.Parse("").HasNote);
            Assert.IsFalse(LoopMemory.Parse(null).HasNote);
        }

        [Test]
        public void NoteCountsAsOneStarClue()
        {
            var m = new LoopMemory { Loops = 1 }; m.Names.Add("ollie");
            var ollie = new ChildProgress("ollie"); ollie.ReadClue(3, true);
            var annie = new ChildProgress("annie"); annie.ReadClue(3, true);
            Assert.IsFalse(ollie.Reevaluate());
            m.ApplyTo(new[] { ollie, annie });
            Assert.IsTrue(ollie.Reevaluate());
            Assert.AreEqual(ChildStage.Calmed, ollie.Stage);
            Assert.IsFalse(annie.Reevaluate());
            Assert.AreEqual(ChildStage.Hunting, annie.Stage);
            // ghi chú chỉ thay 1 manh mối: chưa đọc gì thì vẫn chưa đủ
            var fresh = new ChildProgress("ollie"); m.ApplyTo(new[] { fresh });
            Assert.IsFalse(fresh.Reevaluate());
        }
    }
}
