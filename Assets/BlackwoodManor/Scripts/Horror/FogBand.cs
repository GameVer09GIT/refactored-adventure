using UnityEngine;

namespace Blackwood.Horror
{
    /// <summary>
    /// Logic thuần của dải sương quanh khuôn viên (Luật Giữ Mồi, kịch bản v10 §6.1; ghi chú sửa map: vòng đỏ → vòng xanh).
    /// Trong vùng chơi (vòng đỏ) không có gì xảy ra; ra ngoài càng xa sương càng dày, tới gần vòng xanh thì không thấy gì,
    /// vượt quá vòng xanh thì bị bắt (hù + chết). Không phụ thuộc MonoBehaviour để test được.
    /// </summary>
    public static class FogBand
    {
        /// <summary>Nấc sương: 0 trong vùng chơi, 1 sương dày, 2 trắng xóa, 3 bị bắt.</summary>
        public enum Stage { Inside = 0, Thick = 1, WhiteOut = 2, Caught = 3 }

        /// <summary>Khoảng cách (m) từ điểm tới hình chữ nhật vùng chơi trên mặt phẳng XZ; 0 nếu ở trong.</summary>
        public static float DistanceOutside(Rect area, Vector2 p)
        {
            float dx = Mathf.Max(area.xMin - p.x, 0f, p.x - area.xMax);
            float dz = Mathf.Max(area.yMin - p.y, 0f, p.y - area.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static Stage StageAt(float distance, float thickFrom, float whiteFrom, float caughtAt)
        {
            if (distance >= caughtAt) return Stage.Caught;
            if (distance >= whiteFrom) return Stage.WhiteOut;
            if (distance > thickFrom) return Stage.Thick;
            return Stage.Inside;
        }

        /// <summary>Độ dày sương 0..1 theo khoảng cách (mượt, tới 1 ngay trước ngưỡng bị bắt).</summary>
        public static float Density01(float distance, float caughtAt)
        {
            if (caughtAt <= 0f) return distance > 0f ? 1f : 0f;
            float t = Mathf.Clamp01(distance / (caughtAt * 0.9f));
            return t * t * (3f - 2f * t);
        }
    }
}
