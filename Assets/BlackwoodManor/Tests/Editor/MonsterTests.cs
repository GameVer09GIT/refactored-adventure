using Blackwood.Cycle;
using NUnit.Framework;

namespace Blackwood.Tests
{
    /// <summary>Kịch bản v11: con quỷ ngoài trời (DemonBrain) và tốc độ quái theo khu (ZoneRage.MonsterMultiplier).</summary>
    public class MonsterTests
    {
        static DemonSense Night(bool outdoors = true) => new DemonSense { night = true, playerOutdoors = outdoors, distance = 20f };

        [Test]
        public void DemonRestsByDayAndRoamsAtNight()
        {
            var b = new DemonBrain(5f, 7f, 7f, 1.35f);
            Assert.AreEqual(DemonState.Dormant, b.Tick(0.1f, new DemonSense { night = false }));
            Assert.AreEqual(DemonState.Roam, b.Tick(0.1f, Night()));
            Assert.AreEqual(DemonState.Dormant, b.Tick(0.1f, new DemonSense { night = false }));
        }

        [Test]
        public void SeeingOrFogStartsChaseAndCloseRangeCatches()
        {
            var b = new DemonBrain(5f, 7f, 7f, 1.35f);
            b.Tick(0.1f, Night());
            var s = Night(); s.sees = true;
            Assert.AreEqual(DemonState.Chase, b.Tick(0.1f, s));
            var fog = Night(); fog.inFog = true; fog.distance = 1f;
            Assert.AreEqual(DemonState.Catch, b.Tick(0.1f, fog));
        }

        [Test]
        public void GoingIndoorsOrIntoRosiesLampsLosesIt()
        {
            var b = new DemonBrain(5f, 7f, 7f, 1.35f);
            b.Tick(0.1f, Night());
            var s = Night(); s.sees = true; b.Tick(0.1f, s);
            var inside = Night(false); inside.sees = true;
            Assert.AreEqual(DemonState.Search, b.Tick(0.1f, inside), "vào nhà là thoát");

            var b2 = new DemonBrain(5f, 7f, 7f, 1.35f);
            b2.Tick(0.1f, Night()); b2.Tick(0.1f, s);
            var lamp = Night(); lamp.sees = true; lamp.inLamp = true;
            Assert.AreEqual(DemonState.Search, b2.Tick(0.1f, lamp), "đứng trong đèn Rosie là thoát");
        }

        [Test]
        public void HidingUnseenLosesItButSeenHidingDoesNot()
        {
            var b = new DemonBrain(5f, 7f, 7f, 1.35f);
            b.Tick(0.1f, Night());
            var s = Night(); s.sees = true; b.Tick(0.1f, s);
            var hid = Night(); hid.hidden = true;
            Assert.AreEqual(DemonState.Search, b.Tick(0.1f, hid));

            var b2 = new DemonBrain(5f, 7f, 7f, 1.35f);
            b2.Tick(0.1f, Night()); b2.Tick(0.1f, s);
            var seen = Night(); seen.hidden = true; seen.sawHide = true;
            Assert.AreEqual(DemonState.Chase, b2.Tick(0.1f, seen));
        }

        [Test]
        public void SilverBellMakesItLoseTrackForAWhile()
        {
            var b = new DemonBrain(5f, 7f, 7f, 1.35f);
            b.Tick(0.1f, Night());
            var s = Night(); s.sees = true; s.inFog = true; b.Tick(0.1f, s);
            b.LoseTrack(20f);
            Assert.AreEqual(DemonState.Lost, b.Tick(10f, s), "vẫn mất dấu dù đang trong sương");
            Assert.AreEqual(DemonState.Roam, b.Tick(10.5f, s));
            Assert.AreEqual(DemonState.Chase, b.Tick(0.1f, s));
        }

        [Test]
        public void MonsterSpeedFollowsZoneRules()
        {
            var r = new ZoneRage();
            Assert.AreEqual(1f, r.MonsterMultiplier(1, ChildStage.Hunting), 1e-4);
            Assert.AreEqual(1.10f, r.MonsterMultiplier(4, ChildStage.Hunting), 1e-4, "đêm 4–5 +10%");
            Assert.AreEqual(0.85f, r.MonsterMultiplier(1, ChildStage.Helping), 1e-4, "khu em đã giải trói −15%");
            for (int i = 0; i < 30; i++) r.Add(ZoneRage.OwnRelic);
            Assert.AreEqual(1.45f, r.MonsterMultiplier(5, ChildStage.Hunting), 1e-4, "trần +45%");
        }
    }
}
