using Blackwood.Cycle;
using NUnit.Framework;
using UnityEngine;

namespace Blackwood.Tests
{
    /// <summary>Logic thuần của đợt 4 (kịch bản v10): túi đồ, đèn bão, chuông đồng hồ lớn, khu săn.</summary>
    public class CycleWorldTests
    {
        [Test]
        public void InventoryRespectsMaxAndBottleFill()
        {
            var inv = new CycleInventory();
            Assert.IsTrue(inv.Add(CycleInventory.Oil));
            Assert.IsTrue(inv.Add(CycleInventory.Oil));
            Assert.IsFalse(inv.Add(CycleInventory.Oil), "tối đa 2 can dầu");
            Assert.IsFalse(inv.FillBottle(), "không có chai rỗng thì không múc được");
            inv.Add(CycleInventory.BottleEmpty);
            Assert.IsTrue(inv.FillBottle());
            Assert.AreEqual(0, inv.Count(CycleInventory.BottleEmpty));
            Assert.AreEqual(1, inv.Count(CycleInventory.BottleFull));
            Assert.IsTrue(inv.Take(CycleInventory.BottleFull));
            Assert.IsFalse(inv.Has(CycleInventory.BottleFull));
        }

        [Test]
        public void InventoryRoundTrips()
        {
            var a = new CycleInventory();
            a.Add(CycleInventory.Crowbar); a.Add(CycleInventory.Oil); a.Add(CycleInventory.BoardsOpen);
            var b = new CycleInventory();
            b.Deserialize(a.Serialize());
            Assert.IsTrue(b.Has(CycleInventory.Crowbar));
            Assert.AreEqual(1, b.Count(CycleInventory.Oil));
            Assert.IsTrue(b.Has(CycleInventory.BoardsOpen));
            b.Deserialize(new[] { "oil=9", "bad", "=3" });
            Assert.AreEqual(2, b.Count(CycleInventory.Oil), "số lượng nạp vào bị kẹp theo tối đa");
        }

        [Test]
        public void LanternBurnsOneCanAtATime()
        {
            var inv = new CycleInventory();
            var fuel = new LanternFuel();
            inv.Add(CycleInventory.Oil);
            Assert.IsFalse(fuel.Burn(1f, inv), "chưa có đèn bão thì không cháy");
            inv.Add(CycleInventory.Lantern);
            Assert.IsTrue(fuel.Burn(1f, inv));
            Assert.AreEqual(0, inv.Count(CycleInventory.Oil), "châm một can");
            Assert.AreEqual(LanternFuel.SecondsPerCan - 1f, fuel.Seconds, 1e-4f);
            Assert.IsTrue(fuel.Burn(LanternFuel.SecondsPerCan - 1f, inv));
            Assert.IsFalse(fuel.Burn(0.1f, inv), "hết dầu, không còn can");
        }

        [Test]
        public void ClockChimesEveryQuarterHour()
        {
            Assert.IsTrue(ClockChime.Crossed(14.5f, 15.2f));
            Assert.IsFalse(ClockChime.Crossed(15.2f, 29.9f));
            Assert.IsTrue(ClockChime.Crossed(1439f, 0.5f), "qua mốc nửa vòng ngày");
            Assert.IsFalse(ClockChime.Crossed(840f, 840f));
        }

        [Test]
        public void ZoneIncludeExcludeAndClamp()
        {
            var z = new ChildZone
            {
                include = new[] { new Bounds(Vector3.zero, new Vector3(20f, 4f, 20f)) },
                exclude = new[] { new Bounds(Vector3.zero, new Vector3(4f, 4f, 4f)) },
            };
            Assert.IsTrue(z.Contains(new Vector3(5f, 0f, 5f)));
            Assert.IsFalse(z.Contains(new Vector3(1f, 0f, 1f)), "trong nhà = ngoài khu");
            Assert.IsFalse(z.Contains(new Vector3(30f, 0f, 0f)));
            var c = z.Clamp(new Vector3(30f, 0f, 0f));
            Assert.IsTrue(z.Contains(c), "kẹp vào trong khu");
            var c2 = z.Clamp(new Vector3(0.5f, 0f, 1.5f));
            Assert.IsTrue(z.Contains(c2), "đẩy ra khỏi phần bị trừ");
        }
    }
}
