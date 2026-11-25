using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>Cấu hình co-op: prefab mạng (dựng bằng BlackwoodCoopBuilder) và thông số kết nối.</summary>
    [CreateAssetMenu(menuName = "Blackwood/Coop Config", fileName = "BW_CoopConfig")]
    public class CoopConfig : ScriptableObject
    {
        [Tooltip("Hình người chơi kia (NetworkObject + NetAvatar)")] public GameObject avatarPrefab;
        [Tooltip("Đồng bộ thế giới chung: đồng hồ, lịch (NetworkObject + CoopWorldSync)")] public GameObject worldPrefab;
        [Tooltip("Quái dùng chung (NetworkObject + NetMonster): một bản cho Bà Peake, một bản cho con quỷ")] public GameObject monsterPrefab;
        [Tooltip("Cổng UDP mặc định")] public ushort port = CoopSession.DefaultPort;
        [Tooltip("Bỏ cuộc kết nối sau bấy nhiêu giây")] public float connectTimeout = 12f;
        [Tooltip("Gửi đồng hồ của máy chủ mỗi bấy nhiêu giây")] public float clockSendInterval = 0.5f;
        [Tooltip("Lệch quá bấy nhiêu phút trong game thì máy khách chỉnh theo máy chủ")] public float clockTolerance = 2f;
    }
}
