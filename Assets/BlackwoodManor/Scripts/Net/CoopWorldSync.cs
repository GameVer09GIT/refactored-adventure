using Blackwood.Core;
using Blackwood.Cycle;
using Unity.Netcode;
using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>
    /// Thế giới chung của phòng co-op (máy chủ phòng là gốc):
    /// <list type="bullet">
    /// <item>Đồng hồ năm ngày + cuốn lịch (v11 COOP.shared_calendar): máy khách tự chạy cho mượt, lệch quá ngưỡng thì chỉnh theo.</item>
    /// <item>Trạng thái dùng chung (<see cref="SharedState"/>): túi đồ, lượt khắc chế, độ giận, tiến độ các em. Máy khách gửi phần thay đổi
    /// so với mốc (trạng thái chung lần cuối nhận được), máy chủ cộng vào rồi phát lại toàn bộ.</item>
    /// <item>Luật chết (<see cref="CoopDeathLedger"/>): ai bị giết tỉnh ở giường; cả hai cùng bị giết trong đêm thì mất đêm.</item>
    /// </list>
    /// </summary>
    public class CoopWorldSync : NetworkBehaviour
    {
        public readonly NetworkVariable<int> Day = new NetworkVariable<int>(1);
        public readonly NetworkVariable<float> Minute = new NetworkVariable<float>(0f);
        public readonly NetworkVariable<bool> Lost = new NetworkVariable<bool>(false);

        public static CoopWorldSync Instance { get; private set; }

        float sendInterval = 0.5f, tolerance = 2f, clockT, stateT;
        // máy chủ: trạng thái đã phát lần cuối; máy khách: mốc = trạng thái chung lần cuối nhận được (null = chưa nhận)
        SharedState baseline;
        string lastPushed;
        readonly CoopDeathLedger deaths = new CoopDeathLedger();

        public void Configure(float send, float tol) { sendInterval = send; tolerance = tol; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            var d = FiveDaysDirector.Instance;
            if (IsServer) { if (d != null) d.ClockChanged += OnClock; }
            else
            {
                Day.OnValueChanged += (a, b) => ApplyClock(true);
                ApplyClock(true);
                RequestStateRpc();
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && FiveDaysDirector.Instance != null) FiveDaysDirector.Instance.ClockChanged -= OnClock;
            if (Instance == this) Instance = null;
        }

        void OnClock(ClockEvent e) { if (e.Kind == ClockEventKind.Dawn) deaths.OnDawn(); }

        void Update()
        {
            if (!IsSpawned) return;
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active || d.Clock == null) return;
            clockT += Time.deltaTime; stateT += Time.deltaTime;
            if (clockT >= sendInterval)
            {
                clockT = 0f;
                if (IsServer)
                {
                    if (Day.Value != d.Clock.Day) Day.Value = d.Clock.Day;
                    if (Mathf.Abs(Minute.Value - d.Clock.Minute) > 0.05f) Minute.Value = d.Clock.Minute;
                    if (Lost.Value != d.Clock.IsLost) Lost.Value = d.Clock.IsLost;
                }
                else ApplyClock(false);
            }
            if (stateT >= 0.25f) { stateT = 0f; TickShared(d); }
        }

        void ApplyClock(bool force)
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active || d.Clock == null) return;
            if (force || d.Clock.Day != Day.Value || Mathf.Abs(d.Clock.Minute - Minute.Value) > tolerance)
                d.ApplyNetClock(Day.Value, Minute.Value, Lost.Value);
        }

        // ---------------------------------------------------------------- trạng thái dùng chung
        void TickShared(FiveDaysDirector d)
        {
            var local = d.CaptureShared();
            if (IsServer)
            {
                string s = local.ToString();
                if (s != lastPushed) { lastPushed = s; PushStateRpc(s); }
            }
            else if (baseline != null)
            {
                var delta = CoopShared.Diff(local, baseline);
                if (!delta.IsEmpty) { SubmitDeltaRpc(delta.ToString()); baseline = local; }
            }
        }

        [Rpc(SendTo.Server)]
        void RequestStateRpc()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null) return;
            lastPushed = d.CaptureShared().ToString();
            PushStateRpc(lastPushed);
        }

        [Rpc(SendTo.Server)]
        void SubmitDeltaRpc(string delta)
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            var merged = CoopShared.Apply(d.CaptureShared(), SharedState.Parse(delta), CycleInventory.Max, d.CounterPerNight);
            d.ApplyShared(merged);
            lastPushed = merged.ToString();
            PushStateRpc(lastPushed);
        }

        [Rpc(SendTo.NotServer)]
        void PushStateRpc(string state)
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            var pushed = SharedState.Parse(state);
            // giữ phần mình vừa làm mà máy chủ chưa nhận (sẽ gửi ở nhịp sau)
            var unsent = CoopShared.Diff(d.CaptureShared(), baseline);
            d.ApplyShared(CoopShared.Apply(pushed, unsent, CycleInventory.Max, d.CounterPerNight));
            baseline = pushed;
        }

        // ---------------------------------------------------------------- ngủ (cả hai cạnh giường)
        public const float BedRange = 4f;
        public void RequestSleep() { if (IsSpawned) RequestSleepRpc(); }

        [Rpc(SendTo.Server)]
        void RequestSleepRpc(RpcParams rpc = default)
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            var me = FindFirstObjectByType<PlayerController>();
            var other = NetAvatar.Remote;
            bool hostNear = me != null && d.NearBed(me.transform.position, BedRange);
            bool guestNear = other == null || d.NearBed(other.transform.position, BedRange);
            if (hostNear && guestNear) SleepRpc();
            else SleepRefusedRpc(RpcTarget.Single(rpc.Receive.SenderClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Everyone)]
        void SleepRpc() => FiveDaysDirector.Instance?.CoopSleep(IsServer);

        [Rpc(SendTo.SpecifiedInParams)]
        void SleepRefusedRpc(RpcParams rpc) => BlackwoodHUD.Toast(T.Get("coop.sleep_need_both"));

        // ---------------------------------------------------------------- đêm cuối
        public void RequestRitual() { if (IsSpawned) RequestRitualRpc(); }

        [Rpc(SendTo.Server)]
        void RequestRitualRpc() => RitualBeginRpc();

        [Rpc(SendTo.Everyone)]
        void RitualBeginRpc() => RitualV10.Instance?.CoopBegin();

        public void SendRitualPick(int pick) { if (IsSpawned && IsServer) RitualPickRpc(pick); }

        [Rpc(SendTo.NotServer)]
        void RitualPickRpc(int pick) => RitualV10.Instance?.CoopPick(pick);

        public void RequestSmash() { if (IsSpawned) RequestSmashRpc(); }

        [Rpc(SendTo.Server)]
        void RequestSmashRpc() => SmashRpc();

        [Rpc(SendTo.Everyone)]
        void SmashRpc() => RitualV10.Instance?.CoopSmash();

        // ---------------------------------------------------------------- tiếng động giọng nói (micro)
        /// <summary>Giọng to ở máy này → máy kia cũng phát tiếng động (quái có thể đang do máy kia điều khiển).</summary>
        public void RelayNoise(Vector3 pos, float radius) { if (IsSpawned) RelayNoiseRpc(pos, radius); }

        [Rpc(SendTo.NotMe)]
        void RelayNoiseRpc(Vector3 pos, float radius) => GameEvents.RaiseNoise(pos, radius, NoiseType.Voice);

        // ---------------------------------------------------------------- luật chết
        /// <summary>Người chơi máy này vừa bị giết (đã tỉnh ở giường).</summary>
        public void ReportDeath() { if (IsSpawned) ReportDeathRpc(); }

        [Rpc(SendTo.Server)]
        void ReportDeathRpc(RpcParams rpc = default)
        {
            ulong who = rpc.Receive.SenderClientId;
            int players = NetworkManager.ConnectedClientsIds.Count;
            if (deaths.Record(who, players))
            {
                FiveDaysDirector.Instance?.CoopNightLost();
                NightLostRpc();
            }
            else PartnerFellRpc(who);
        }

        /// <summary>Báo "mất đêm" tới lúc người chơi đang ở màn tỉnh dậy (màn hình đen) → để màn tỉnh dậy hiện sau.</summary>
        public static bool PendingNightLostNotice;
        public static bool ConsumeNightLostNotice() { bool v = PendingNightLostNotice; PendingNightLostNotice = false; return v; }

        [Rpc(SendTo.Everyone)]
        void NightLostRpc()
        {
            var d = FiveDaysDirector.Instance;
            if (d != null && d.IsWaking) PendingNightLostNotice = true;
            else BlackwoodHUD.Toast(T.Get("coop.night_lost"));
        }

        [Rpc(SendTo.Everyone)]
        void PartnerFellRpc(ulong who)
        {
            if (who != NetworkManager.LocalClientId) BlackwoodHUD.Toast(T.Get("coop.partner_fell"));
        }
    }
}
