using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>Thông số săn của một hồn ma trẻ con (kịch bản v10). Mỗi em một asset trong Data/Configs.</summary>
    [CreateAssetMenu(menuName = "Blackwood/Config/Child Ghost", fileName = "BW_ChildGhost")]
    public class ChildGhostConfig : ScriptableObject
    {
        public enum NavRule { GroundFloorOnly, Floor2Only, Anywhere }
        public enum CounterEffect { Stun, Vanish }
        public enum ResolveWhere { AtGhost, AtSpot }

        [Header("Tốc độ (m/s, trước hệ số tiến độ)")]
        public float patrolSpeed = 1.0f;
        public float suspiciousSpeed = 2.0f;
        public float huntSpeed = 3.3f;
        [Header("Giác quan")]
        [Range(30f, 180f)] public float fieldOfView = 120f;
        [Tooltip("Tầm nhìn khi đèn pin tắt (m)")] public float sightDark = 8f;
        [Tooltip("Tầm nhìn khi đèn pin bật (m) — Rosie thấy ánh đèn từ rất xa ngoài trời")] public float sightLit = 13f;
        [Tooltip("Nghe tiếng chạy trong tầm này (m)")] public float hearRunRange = 11f;
        [Tooltip("Nghe tiếng đi bộ trong tầm này (m)")] public float hearWalkRange = 3.5f;
        public float detectInterval = 0.15f;
        [Header("Hành vi")]
        [Tooltip("Mất tầm nhìn bao lâu thì chuyển sang tìm (s)")] public float loseSightTime = 4f;
        public Vector2 searchTime = new Vector2(5f, 9f);
        public float killRange = 1.2f;
        public float hidingInspectTime = 5f;
        [Tooltip("Đi lại trên NavMesh: Ollie chỉ tầng trệt, Henry chỉ tầng 2 (không xuống cầu thang)")]
        public NavRule navRule = NavRule.GroundFloorOnly;
        [Tooltip("Henry: mỗi lần đồng hồ lớn điểm chuông thì lao tới chỗ người chơi (nếu người chơi ở trong khu)")]
        public bool rushOnChime;
        [Tooltip("Rosie: trời mưa to thì chậm lại (hệ số tốc độ)")]
        public float rainSpeedFactor = 1f;
        [Header("Món khắc chế / hóa giải")]
        [Tooltip("Stun = đứng lại (Ollie quỳ ôm đất, Toby ngồi nghe nhạc, Henry đứng trước ngọn nến); Vanish = biến mất (Rosie)")]
        public CounterEffect counterEffect = CounterEffect.Stun;
        [Tooltip("Thời gian món khắc chế giữ chân em (s)")] public float counterStun = 15f;
        [Tooltip("Món khắc chế tiêu hao một món trong túi (vd. chai nước giếng); để trống nếu dùng lại được")]
        public string counterConsumes = "";
        [Tooltip("Hóa giải tại chính em (trao kỷ vật khi em đang đứng yên) hay tại một chỗ (hốc cây sồi, đèn lồng)")]
        public ResolveWhere resolveWhere = ResolveWhere.AtGhost;
        [Tooltip("Phải ngồi cạnh em bao lâu sau món khắc chế mới trao kỷ vật được (Toby: tới hết bài hát)")]
        public float resolveDelay;
        [Tooltip("Hóa giải cần trời mưa (Rosie)")] public bool resolveNeedsRain;
        [Tooltip("Được hóa giải thì em trao luôn vật nguyện vọng (Henry đưa vỏ ốc)")] public bool wishGivenOnResolve;
        [Header("Hình")]
        [Tooltip("Cỡ thân so với khung xương người lớn (trẻ 9 tuổi ≈ 0,67)")] public float bodyScale = 0.67f;
        [Tooltip("Tốc độ tự nhiên của clip đi / chạy ở cỡ người lớn (m/s) — builder chép từ HousekeeperConfig")]
        public float walkClipSpeed = 1.3f, runClipSpeed = 5.5f;
    }
}
