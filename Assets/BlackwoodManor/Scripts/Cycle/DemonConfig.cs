using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>Thông số cân chỉnh con quỷ Blackwood ngoài trời (kịch bản v11, PHẦN 5). Dựng bởi BlackwoodChildGhostBuilder.</summary>
    [CreateAssetMenu(menuName = "Blackwood/Demon Config", fileName = "BW_DemonConfig")]
    public class DemonConfig : ScriptableObject
    {
        [Header("Tốc độ (m/s)")]
        [Tooltip("Đi chậm quanh sân, đường, cổng, Nhà Hale, kho dụng cụ")] public float roamSpeed = 1.15f;
        [Tooltip("Đi tới chỗ có tiếng động / ánh đèn")] public float investigateSpeed = 2.0f;
        [Tooltip("Đuổi (nhân thêm hệ số tốc độ theo khu, tối đa +45%)")] public float chaseSpeed = 3.1f;
        [Tooltip("Trong màn sương nó nhanh hơn")] public float fogSpeedFactor = 1.3f;
        [Tooltip("Mưa to thì chậm lại")] public float rainSpeedFactor = 0.75f;

        [Header("Giác quan")]
        [Tooltip("Bật đèn pin ngoài trời: nó thấy từ xa")] public float lightSightRange = 42f;
        [Tooltip("Tắt đèn: chỉ thấy khi ở rất gần")] public float darkSightRange = 5.5f;
        [Tooltip("Tắt đèn và đứng yên: gần như vô hình")] public float stillDarkSightRange = 2.2f;
        public float fieldOfView = 150f;
        [Tooltip("Nghe tiếng chạy")] public float hearRunRange = 15f;
        [Tooltip("Nghe tiếng đi")] public float hearWalkRange = 5f;
        [Tooltip("Mất dấu sau bao lâu không thấy")] public float loseSightTime = 5f;
        [Tooltip("Lục tìm quanh chỗ mất dấu")] public Vector2 searchTime = new Vector2(7f, 11f);
        public float catchRange = 1.35f;

        [Header("Khắc chế")]
        [Tooltip("Rung chuông bạc trong sương (từ khi Annie ở giai đoạn 2): mất dấu")] public float bellLoseTrack = 20f;
        [Tooltip("Không bước vào vùng sáng của đèn Rosie thắp")] public float lampAvoidRadius = 8.5f;
    }
}
