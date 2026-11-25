using Blackwood.Core;
using Blackwood.Cycle;
using Unity.Netcode;
using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>
    /// Thế giới chung của phòng co-op (máy chủ phòng là gốc): đồng hồ năm ngày và cuốn lịch dùng chung (v11 COOP.shared_calendar).
    /// Máy khách vẫn tự chạy đồng hồ cho mượt, lệch quá ngưỡng thì chỉnh theo máy chủ.
    /// </summary>
    public class CoopWorldSync : NetworkBehaviour
    {
        public readonly NetworkVariable<int> Day = new NetworkVariable<int>(1);
        public readonly NetworkVariable<float> Minute = new NetworkVariable<float>(0f);
        public readonly NetworkVariable<bool> Lost = new NetworkVariable<bool>(false);

        public static CoopWorldSync Instance { get; private set; }

        float sendInterval = 0.5f, tolerance = 2f, t;

        public void Configure(float send, float tol) { sendInterval = send; tolerance = tol; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer)
            {
                Day.OnValueChanged += (a, b) => Apply(true);
                Apply(true);
            }
        }

        public override void OnNetworkDespawn() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (!IsSpawned) return;
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active || d.Clock == null) return;
            t += Time.deltaTime;
            if (t < sendInterval) return;
            t = 0f;
            if (IsServer)
            {
                if (Day.Value != d.Clock.Day) Day.Value = d.Clock.Day;
                if (Mathf.Abs(Minute.Value - d.Clock.Minute) > 0.05f) Minute.Value = d.Clock.Minute;
                if (Lost.Value != d.Clock.IsLost) Lost.Value = d.Clock.IsLost;
            }
            else Apply(false);
        }

        void Apply(bool force)
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active || d.Clock == null) return;
            if (force || d.Clock.Day != Day.Value || Mathf.Abs(d.Clock.Minute - Minute.Value) > tolerance)
                d.ApplyNetClock(Day.Value, Minute.Value, Lost.Value);
        }
    }
}
