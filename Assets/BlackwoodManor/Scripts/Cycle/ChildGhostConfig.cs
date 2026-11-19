using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>Thông số săn của một hồn ma trẻ con (kịch bản v10). Mỗi em một asset trong Data/Configs.</summary>
    [CreateAssetMenu(menuName = "Blackwood/Config/Child Ghost", fileName = "BW_ChildGhost")]
    public class ChildGhostConfig : ScriptableObject
    {
        [Header("Tốc độ (m/s, trước hệ số tiến độ)")]
        public float patrolSpeed = 1.0f;
        public float suspiciousSpeed = 2.0f;
        public float huntSpeed = 3.3f;
        [Header("Giác quan")]
        [Range(30f, 180f)] public float fieldOfView = 120f;
        [Tooltip("Tầm nhìn khi đèn pin tắt (m)")] public float sightDark = 8f;
        [Tooltip("Tầm nhìn khi đèn pin bật (m)")] public float sightLit = 13f;
        [Tooltip("Nghe tiếng chạy trong tầm này (m)")] public float hearRunRange = 11f;
        [Tooltip("Nghe tiếng đi bộ trong tầm này (m)")] public float hearWalkRange = 3.5f;
        public float detectInterval = 0.15f;
        [Header("Hành vi")]
        [Tooltip("Mất tầm nhìn bao lâu thì chuyển sang tìm (s)")] public float loseSightTime = 4f;
        public Vector2 searchTime = new Vector2(5f, 9f);
        public float killRange = 1.2f;
        [Tooltip("Món khắc chế: em dừng lại bao lâu (s) — Ollie quỳ ôm nắm đất 15 giây")] public float counterStun = 15f;
        public float hidingInspectTime = 5f;
        [Header("Hình")]
        [Tooltip("Cỡ thân so với khung xương người lớn (trẻ 9 tuổi ≈ 0,67)")] public float bodyScale = 0.67f;
        [Tooltip("Tốc độ tự nhiên của clip đi / chạy ở cỡ người lớn (m/s) — builder chép từ HousekeeperConfig")]
        public float walkClipSpeed = 1.3f, runClipSpeed = 5.5f;
    }
}
