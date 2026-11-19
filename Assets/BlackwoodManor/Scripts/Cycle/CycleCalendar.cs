using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Cuốn lịch bút sáp 5 ô trên tường cạnh giường (kịch bản v10 §7): mỗi ô do một em vẽ, mỗi sáng một ô bị gạch.
    /// Hình vẽ dựng sẵn bằng công cụ; ở đây chỉ bật dấu gạch của các ngày đã qua.
    /// </summary>
    public class CycleCalendar : MonoBehaviour
    {
        [Tooltip("Dấu gạch chéo của 5 ô (theo thứ tự ngày)")]
        [SerializeField] private GameObject[] crosses = new GameObject[0];
        [Tooltip("Ô cuối (Henry vẽ): rỉ mực đỏ từ ngày 4")]
        [SerializeField] private GameObject bleed;

        public void Configure(GameObject[] crossMarks, GameObject bleedMark) { crosses = crossMarks; bleed = bleedMark; }

        /// <summary>Đang ở ngày <paramref name="day"/>: gạch các ngày trước đó.</summary>
        public void SetDay(int day)
        {
            for (int i = 0; i < crosses.Length; i++) if (crosses[i] != null) crosses[i].SetActive(i < day - 1);
            if (bleed != null) bleed.SetActive(day >= 4);
        }
    }
}
