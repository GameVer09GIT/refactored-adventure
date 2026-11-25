using Blackwood.Cycle;
using Blackwood.Net;
using NUnit.Framework;

namespace Blackwood.Tests
{
    /// <summary>Co-op đợt 2: trạng thái dùng chung (mốc + phần thay đổi), gộp tiến độ em, luật chết trong đêm.</summary>
    public class CoopSharedTests
    {
        static int Max(string k) => CycleInventory.Max(k);

        [Test]
        public void BothPickingDifferentCansAddsUp_SameCrowbarStaysOne()
        {
            var baseS = new SharedState();
            var host = new SharedState(); host.Items["oil"] = 1; host.Items["crowbar"] = 1;
            var client = new SharedState(); client.Items["oil"] = 1; client.Items["crowbar"] = 1;
            var merged = CoopShared.Apply(host, CoopShared.Diff(client, baseS), Max, 3);
            Assert.AreEqual(2, merged.Items["oil"]);
            Assert.AreEqual(1, merged.Items["crowbar"]);
        }

        [Test]
        public void SharedCounterChargesSubtractBothUses()
        {
            var baseS = new SharedState(); baseS.Charges["annie"] = 3;
            var host = new SharedState(); host.Charges["annie"] = 2;
            var client = new SharedState(); client.Charges["annie"] = 2;
            var merged = CoopShared.Apply(host, CoopShared.Diff(client, baseS), Max, 3);
            Assert.AreEqual(1, merged.Charges["annie"]);
            // bình minh: cả hai hồi về 3 → không vượt quá 3
            var dawnClient = new SharedState(); dawnClient.Charges["annie"] = 3;
            var dawnHost = new SharedState(); dawnHost.Charges["annie"] = 3;
            Assert.AreEqual(3, CoopShared.Apply(dawnHost, CoopShared.Diff(dawnClient, merged), Max, 3).Charges["annie"]);
        }

        [Test]
        public void UsingAnItemRemovesIt()
        {
            var baseS = new SharedState(); baseS.Items["bottle_empty"] = 1;
            var client = new SharedState(); client.Items["bottle_full"] = 1; // đã múc nước
            var merged = CoopShared.Apply(baseS, CoopShared.Diff(client, baseS), Max, 3);
            Assert.IsFalse(merged.Items.ContainsKey("bottle_empty"));
            Assert.AreEqual(1, merged.Items["bottle_full"]);
        }

        [Test]
        public void KidProgressOnlyGoesUp()
        {
            var a = new ChildProgress("ollie"); a.ReadClue(1, true); a.ReadClue(2, true); // giai đoạn 2
            var b = new ChildProgress("ollie"); b.ReadClue(5, false); b.TakeRelic();
            var m = new ChildProgress("ollie"); m.Deserialize(CoopShared.MergeKid("ollie", a.Serialize(), b.Serialize()));
            Assert.AreEqual(ChildStage.Calmed, m.Stage);
            Assert.IsTrue(m.HasRelic);
            CollectionAssert.IsSupersetOf(m.CluesRead, new[] { 1, 2, 5 });
            var back = new ChildProgress("ollie"); back.Deserialize(CoopShared.MergeKid("ollie", m.Serialize(), new ChildProgress("ollie").Serialize()));
            Assert.AreEqual(ChildStage.Calmed, back.Stage);
        }

        [Test]
        public void StateRoundTripsAndDiffIsEmptyWhenSame()
        {
            var s = new SharedState(); s.Items["tape_3"] = 1; s.Charges["rosie"] = 2; s.Rage["toby"] = 0.07f; s.Kids["henry"] = new ChildProgress("henry").Serialize();
            var p = SharedState.Parse(s.ToString());
            Assert.AreEqual(s.ToString(), p.ToString());
            Assert.IsTrue(CoopShared.Diff(p, s).IsEmpty);
            Assert.IsTrue(CoopShared.Diff(p, null).IsEmpty);
        }

        [Test]
        public void NightLostOnlyWhenBothFell()
        {
            var l = new CoopDeathLedger();
            Assert.IsFalse(l.Record(0, 2));
            Assert.IsFalse(l.Record(0, 2)); // cùng một người chết hai lần chưa tính
            Assert.IsTrue(l.Record(1, 2));
            Assert.AreEqual(0, l.DeadCount);
            Assert.IsFalse(l.Record(1, 2));
            l.OnDawn();
            Assert.IsFalse(l.Record(0, 2));
            Assert.IsTrue(new CoopDeathLedger().Record(0, 1)); // còn một mình trong phòng: chết là mất đêm
        }
    }
}
