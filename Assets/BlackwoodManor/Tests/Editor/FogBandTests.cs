using Blackwood.Horror;
using NUnit.Framework;
using UnityEngine;

namespace Blackwood.Tests
{
    public class FogBandTests
    {
        static readonly Rect Area = Rect.MinMaxRect(0f, 0f, 100f, 50f);

        [Test]
        public void DistanceIsZeroInsideAndEuclideanOutside()
        {
            Assert.AreEqual(0f, FogBand.DistanceOutside(Area, new Vector2(50f, 25f)));
            Assert.AreEqual(10f, FogBand.DistanceOutside(Area, new Vector2(110f, 25f)), 1e-4f);
            Assert.AreEqual(5f, FogBand.DistanceOutside(Area, new Vector2(103f, 54f)), 1e-4f); // góc: 3-4-5
        }

        [Test]
        public void StagesFollowThresholds()
        {
            Assert.AreEqual(FogBand.Stage.Inside, FogBand.StageAt(0f, 0.5f, 14f, 28f));
            Assert.AreEqual(FogBand.Stage.Thick, FogBand.StageAt(5f, 0.5f, 14f, 28f));
            Assert.AreEqual(FogBand.Stage.WhiteOut, FogBand.StageAt(20f, 0.5f, 14f, 28f));
            Assert.AreEqual(FogBand.Stage.Caught, FogBand.StageAt(28f, 0.5f, 14f, 28f));
        }

        [Test]
        public void DensityRisesMonotonicallyAndSaturatesBeforeCaught()
        {
            float prev = -1f;
            for (float d = 0f; d <= 28f; d += 1f)
            {
                float k = FogBand.Density01(d, 28f);
                Assert.GreaterOrEqual(k, prev);
                prev = k;
            }
            Assert.AreEqual(0f, FogBand.Density01(0f, 28f));
            Assert.AreEqual(1f, FogBand.Density01(27f, 28f), 1e-4f);
        }
    }
}
