using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>Khối Cổ Vật trong Sảnh Tế: khi đủ 5 kỷ vật trên bệ đá thì người chơi đập vỡ được (chế độ Năm Ngày).</summary>
    public class ArtifactTarget : MonoBehaviour, IInteractable
    {
        [SerializeField] private RitualV10 ritual;
        public void Configure(RitualV10 r) => ritual = r;

        public string Prompt => ritual != null && ritual.CanSmash ? T.Get("cycle.smash") : "";
        public bool CanInteract() => ritual != null && ritual.CanSmash && GameFlow.IsPlaying;
        public void Interact() { if (CanInteract()) ritual.Smash(); }
    }
}
