using System;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Khu săn của một em: hợp các hộp "include" trừ các hộp "exclude" (vd. ngoài trời = cả sân trừ dinh thự và Nhà Hale).
    /// Em không rời khu; người chơi chạy sang khu khác là thoát (§6).
    /// </summary>
    [Serializable]
    public class ChildZone
    {
        public Bounds[] include = new Bounds[0];
        public Bounds[] exclude = new Bounds[0];

        public bool Contains(Vector3 p)
        {
            bool inside = false;
            foreach (var b in include) if (b.Contains(p)) { inside = true; break; }
            if (!inside) return false;
            foreach (var b in exclude) if (b.Contains(p)) return false;
            return true;
        }

        /// <summary>Điểm gần nhất trong khu (xấp xỉ: kẹp vào hộp include gần nhất, đẩy ra khỏi hộp exclude theo trục ngắn nhất).</summary>
        public Vector3 Clamp(Vector3 p)
        {
            if (Contains(p) || include.Length == 0) return p;
            Bounds best = include[0]; float bd = float.MaxValue;
            foreach (var b in include) { float d = b.SqrDistance(p); if (d < bd) { bd = d; best = b; } }
            var q = best.ClosestPoint(p);
            foreach (var e in exclude)
            {
                if (!e.Contains(q)) continue;
                float dx0 = q.x - e.min.x, dx1 = e.max.x - q.x, dz0 = q.z - e.min.z, dz1 = e.max.z - q.z;
                float m = Mathf.Min(Mathf.Min(dx0, dx1), Mathf.Min(dz0, dz1));
                if (m == dx0) q.x = e.min.x - 0.3f; else if (m == dx1) q.x = e.max.x + 0.3f; else if (m == dz0) q.z = e.min.z - 0.3f; else q.z = e.max.z + 0.3f;
            }
            return q;
        }
    }
}
