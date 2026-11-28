using Blackwood.Core;
using Blackwood.Interaction;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>Giường gỗ của thợ cả (tầng trên Nhà Hale): ngủ để lưu và chuyển buổi. Chỉ dùng được ở chế độ Năm Ngày.</summary>
    public class SleepBed : MonoBehaviour, IInteractable
    {
        public string Prompt => T.Get("prompt.sleep");

        public bool CanInteract()
        {
            var d = FiveDaysDirector.Instance;
            return d != null && d.Active && GameFlow.IsPlaying;
        }

        public void Interact() => FiveDaysDirector.Instance?.Sleep();
    }
}
