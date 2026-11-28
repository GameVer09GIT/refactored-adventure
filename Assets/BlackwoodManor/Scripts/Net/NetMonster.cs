using Blackwood.AI;
using Blackwood.Cycle;
using Unity.Netcode;
using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>
    /// Một con quái trong phòng co-op (Bà Peake hoặc con quỷ). AI chạy nguyên vẹn trên máy của người đang được giao (gần nhất, đúng
    /// lãnh thổ): máy đó cảm nhận, đuổi, bắt người chơi của chính nó như chơi đơn, và gửi vị trí/hoạt cảnh/hiện-ẩn qua đối tượng này
    /// (NetworkTransform quyền chủ sở hữu). Máy kia tắt AI, cho quái bám theo. Máy chủ phòng đổi chủ sở hữu khi người kia ở gần hơn
    /// rõ rệt và quái đang rảnh (đi tuần, chưa nghi ngờ/đuổi).
    /// </summary>
    public class NetMonster : NetworkBehaviour
    {
        public enum Kind { Peake = 0, Demon = 1 }

        public readonly NetworkVariable<int> Monster = new NetworkVariable<int>(0);
        public readonly NetworkVariable<float> Speed = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> Hidden = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> Busy = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        const float HandoverMargin = 4f, OutOfZonePenalty = 1000f;
        float decideT;

        Kind K => (Kind)Monster.Value;
        HousekeeperAI Peake => HousekeeperAI.Instance;
        DemonAI Demon => DemonAI.Instance;

        public override void OnNetworkSpawn()
        {
            name = "BW_NetMonster_" + K;
            ApplyAuthority();
            if (K == Kind.Peake) PeakeVoice.Spoke += OnPeakeSpoke;
        }

        void OnPeakeSpoke(int line) { if (IsSpawned && IsOwner) PeakeLineRpc(line); }

        [Rpc(SendTo.NotMe)]
        void PeakeLineRpc(int line) => PeakeVoice.Instance?.PlayRemote(line);

        public override void OnGainedOwnership() => ApplyAuthority();
        public override void OnLostOwnership() => ApplyAuthority();

        public override void OnNetworkDespawn()
        {
            PeakeVoice.Spoke -= OnPeakeSpoke;
            // rời phòng: AI chạy lại bình thường trên máy này
            if (K == Kind.Peake) Peake?.SetRemoteControlled(false); else Demon?.SetRemoteControlled(false);
        }

        void ApplyAuthority()
        {
            bool remote = !IsOwner;
            if (K == Kind.Peake) Peake?.SetRemoteControlled(remote); else Demon?.SetRemoteControlled(remote);
        }

        void LateUpdate()
        {
            if (!IsSpawned) return;
            if (IsOwner) Publish(); else Follow();
            if (IsServer) Decide();
        }

        /// <summary>Máy điều khiển: đối tượng mạng bám theo quái thật, gửi tốc độ / ẩn-hiện / bận.</summary>
        void Publish()
        {
            Transform t; float spd; bool hidden, busy;
            if (K == Kind.Peake)
            {
                var p = Peake; if (p == null) return;
                t = p.transform; spd = p.NetSpeed; hidden = p.Dormant; busy = p.NetBusy;
            }
            else
            {
                var d = Demon; if (d == null) return;
                t = d.transform; spd = d.NetSpeed; hidden = !d.NetVisible; busy = d.NetBusy;
            }
            transform.SetPositionAndRotation(t.position, t.rotation);
            if (Mathf.Abs(Speed.Value - spd) > 0.05f) Speed.Value = spd;
            if (Hidden.Value != hidden) Hidden.Value = hidden;
            if (Busy.Value != busy) Busy.Value = busy;
        }

        void Follow()
        {
            if (K == Kind.Peake) Peake?.ApplyRemote(transform.position, transform.rotation, Speed.Value, Hidden.Value);
            else Demon?.ApplyRemote(transform.position, transform.rotation, !Hidden.Value, Busy.Value);
        }

        /// <summary>Máy chủ: giao quái cho người ở gần nhất trong vùng nó săn (Bà Peake: lãnh thổ trong nhà; con quỷ: ngoài trời).</summary>
        void Decide()
        {
            decideT -= Time.deltaTime;
            if (decideT > 0f) return;
            decideT = 1f;
            if (Busy.Value) return;
            var remote = NetAvatar.Remote;
            var pc = FindFirstObjectByType<PlayerController>();
            if (remote == null || pc == null) { if (OwnerClientId != NetworkManager.ServerClientId) NetworkObject.ChangeOwnership(NetworkManager.ServerClientId); return; }
            float host = Score(pc.transform.position), guest = Score(remote.transform.position);
            ulong want = OwnerClientId;
            if (OwnerClientId == NetworkManager.ServerClientId && guest + HandoverMargin < host) want = remote.OwnerClientId;
            else if (OwnerClientId != NetworkManager.ServerClientId && host + HandoverMargin < guest) want = NetworkManager.ServerClientId;
            if (want != OwnerClientId) NetworkObject.ChangeOwnership(want);
        }

        float Score(Vector3 p)
        {
            float d = Vector3.Distance(p, transform.position);
            var dir = FiveDaysDirector.Instance;
            if (K == Kind.Peake) { if (dir != null && !dir.InPeakeTerritory(p)) d += OutOfZonePenalty; }
            else if (Demon != null && !Demon.IsOutdoors(p)) d += OutOfZonePenalty;
            return d;
        }
    }
}
