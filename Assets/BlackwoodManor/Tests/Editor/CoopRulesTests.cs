using Blackwood.Net;
using NUnit.Framework;

namespace Blackwood.Tests
{
    /// <summary>Co-op 2 người (v11): luật vào phòng — tối đa 2 người, nhân vật không trùng, đúng phiên bản giao thức.</summary>
    public class CoopRulesTests
    {
        [Test]
        public void PayloadRoundTrips()
        {
            Assert.IsTrue(CoopRules.TryReadPayload(CoopRules.Payload(1), out int c));
            Assert.AreEqual(1, c);
            Assert.IsFalse(CoopRules.TryReadPayload(null, out _));
            Assert.IsFalse(CoopRules.TryReadPayload(System.Text.Encoding.UTF8.GetBytes("BW10|1"), out _));
            Assert.IsFalse(CoopRules.TryReadPayload(System.Text.Encoding.UTF8.GetBytes("BW11|7"), out _));
        }

        [Test]
        public void ApproveChecksRoomAndCharacter()
        {
            Assert.AreEqual(CoopRules.Verdict.Ok, CoopRules.Approve(CoopRules.Payload(1), 0, 1));
            Assert.AreEqual(CoopRules.Verdict.SameCharacter, CoopRules.Approve(CoopRules.Payload(0), 0, 1));
            Assert.AreEqual(CoopRules.Verdict.Full, CoopRules.Approve(CoopRules.Payload(1), 0, 2));
            Assert.AreEqual(CoopRules.Verdict.BadProtocol, CoopRules.Approve(new byte[] { 1, 2 }, 0, 1));
            Assert.AreEqual("coop.reject_same", CoopRules.ReasonKey(CoopRules.Verdict.SameCharacter));
            Assert.AreEqual("", CoopRules.ReasonKey(CoopRules.Verdict.Ok));
        }
    }
}
