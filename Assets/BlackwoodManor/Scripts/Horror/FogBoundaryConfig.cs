using UnityEngine;

namespace Blackwood.Horror
{
    /// <summary>Thông số dải sương quanh khuôn viên (vòng đỏ = vùng chơi, vòng xanh = ngưỡng bị bắt). Chỉnh ở đây, không sửa code.</summary>
    [CreateAssetMenu(menuName = "Blackwood/Config/Fog Boundary", fileName = "FogBoundaryConfig")]
    public class FogBoundaryConfig : ScriptableObject
    {
        [Tooltip("Vùng chơi tự do (vòng đỏ) trên mặt phẳng XZ: x = X, y = Z")]
        public Rect playArea = Rect.MinMaxRect(0f, -110f, 150f, 55f);
        [Tooltip("Từ mép vùng chơi đi ra quá bao nhiêu mét thì bắt đầu sương dày (nấc 1)")]
        public float thickFrom = 0.5f;
        [Tooltip("Ra quá bao nhiêu mét thì trắng xóa (nấc 2)")]
        public float whiteFrom = 14f;
        [Tooltip("Ra quá bao nhiêu mét thì bị bắt — vòng xanh (nấc 3: hù + chết)")]
        public float caughtAt = 28f;
        [Tooltip("Mật độ sương exp² khi tới sát vòng xanh (gần như không thấy gì)")]
        public float maxDensity = 0.42f;
        [Tooltip("Tầm nhìn (far clip, m) của camera khi tới sát vòng xanh")]
        public float minViewDistance = 14f;
        [Tooltip("Màu sương khi dày nhất")]
        public Color deepColor = new Color(0.36f, 0.38f, 0.41f);
        [Tooltip("Âm lượng tối đa của tiếng thì thầm / nhịp tim trong sương")]
        [Range(0f, 1f)] public float maxVolume = 0.8f;
    }
}
