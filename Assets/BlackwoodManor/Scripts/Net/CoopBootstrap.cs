using System.Collections;
using Blackwood.Core;
using Blackwood.Cycle;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>
    /// Đặt trong BW_Main (BlackwoodCoopBuilder). Khi menu đã chọn co-op và ván Năm Ngày đã chạy: tạo NetworkManager + UnityTransport
    /// lúc chạy, mở phòng (máy chủ) hoặc kết nối bằng IP (máy khách). Không dùng quản lý scene của Netcode — hai máy tự nạp BW_Main.
    /// Máy chủ duyệt người vào (<see cref="CoopRules"/>), sinh hình người chơi cho từng máy và đối tượng thế giới chung.
    /// </summary>
    public class CoopBootstrap : MonoBehaviour
    {
        [SerializeField] private CoopConfig config;
        public void Configure(CoopConfig c) => config = c;

        NetworkManager nm;
        bool started;

        void Update()
        {
            if (started || CoopSession.Pending == CoopRole.None || config == null) return;
            if (!GameFlow.IsPlaying) return;
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            started = true;
            StartNetwork();
        }

        void StartNetwork()
        {
            var go = new GameObject("BW_NetworkManager");
            go.SetActive(false);
            nm = go.AddComponent<NetworkManager>();
            var transport = go.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
                ConnectionApproval = true,
                PlayerPrefab = null,
                TickRate = 30,
            };
            go.SetActive(true);
            nm.AddNetworkPrefab(config.avatarPrefab);
            nm.AddNetworkPrefab(config.worldPrefab);
            if (config.monsterPrefab != null) nm.AddNetworkPrefab(config.monsterPrefab);

            ushort port = CoopSession.Port != 0 ? CoopSession.Port : config.port;
            int me = GameManager.Instance != null ? (int)GameManager.Instance.Character : 0;
            nm.OnClientDisconnectCallback += OnDisconnected;

            if (CoopSession.Pending == CoopRole.Host)
            {
                transport.SetConnectionData("0.0.0.0", port, "0.0.0.0");
                nm.ConnectionApprovalCallback = (req, resp) =>
                {
                    var v = CoopRules.Approve(req.Payload, me, nm.ConnectedClientsIds.Count);
                    resp.Approved = v == CoopRules.Verdict.Ok;
                    resp.CreatePlayerObject = false;
                    resp.Reason = resp.Approved ? "" : CoopRules.ReasonKey(v);
                };
                nm.OnClientConnectedCallback += OnClientConnected;
                if (!nm.StartHost()) { Fail("coop.host_failed"); return; }
                CoopSession.Role = CoopRole.Host;
                var world = Instantiate(config.worldPrefab);
                world.GetComponent<CoopWorldSync>().Configure(config.clockSendInterval, config.clockTolerance);
                world.GetComponent<NetworkObject>().Spawn(true);
                SpawnAvatar(nm.LocalClientId);
                if (config.monsterPrefab != null)
                    foreach (var kind in new[] { NetMonster.Kind.Peake, NetMonster.Kind.Demon })
                    {
                        var m = Instantiate(config.monsterPrefab);
                        m.GetComponent<NetMonster>().Monster.Value = (int)kind;
                        m.GetComponent<NetworkObject>().Spawn(true);
                    }
                BlackwoodHUD.Toast(string.Format(T.Get("coop.hosting"), port));
                Debug.Log($"[Coop] Host started on port {port}");
            }
            else
            {
                transport.SetConnectionData(CoopSession.JoinAddress, port);
                nm.NetworkConfig.ConnectionData = CoopRules.Payload(me);
                if (!nm.StartClient()) { Fail("coop.join_failed"); return; }
                CoopSession.Role = CoopRole.Client;
                BlackwoodHUD.Toast(string.Format(T.Get("coop.joining"), CoopSession.JoinAddress));
                StartCoroutine(ConnectTimeout());
                Debug.Log($"[Coop] Client connecting to {CoopSession.JoinAddress}:{port}");
            }
        }

        void OnClientConnected(ulong id)
        {
            if (!nm.IsServer || id == nm.LocalClientId) return;
            SpawnAvatar(id);
            Debug.Log($"[Coop] Client {id} joined");
        }

        void SpawnAvatar(ulong owner)
        {
            var a = Instantiate(config.avatarPrefab);
            a.GetComponent<NetworkObject>().SpawnWithOwnership(owner, true);
        }

        IEnumerator ConnectTimeout()
        {
            float t = 0f;
            while (t < config.connectTimeout) { if (nm != null && nm.IsConnectedClient) { BlackwoodHUD.Toast(T.Get("coop.joined")); yield break; } t += Time.unscaledDeltaTime; yield return null; }
            Fail("coop.join_timeout");
        }

        void OnDisconnected(ulong id)
        {
            if (nm == null) return;
            if (nm.IsServer) { Debug.Log($"[Coop] Client {id} left"); return; }
            // chủ phòng thoát vì ván đã kết thúc: để màn kết thúc của máy này chạy hết
            if (Narrative.EndingDirector.Instance != null && Narrative.EndingDirector.Instance.Running) { Shutdown(); return; }
            // máy khách mất kết nối (bị từ chối / máy chủ thoát): báo lý do rồi về menu
            string reason = nm.DisconnectReason;
            Fail(string.IsNullOrEmpty(reason) ? "coop.lost_host" : reason);
        }

        void Fail(string key)
        {
            Debug.LogWarning("[Coop] " + key);
            BlackwoodHUD.Toast(T.Get(key));
            bool client = CoopSession.Pending == CoopRole.Client;
            Shutdown();
            if (client) StartCoroutine(BackToMenu());
        }

        IEnumerator BackToMenu()
        {
            yield return new WaitForSecondsRealtime(3f);
            GameFlow.PendingStart = StartMode.None;
            UI.LoadingScreen.Load();
        }

        void Shutdown()
        {
            if (nm != null)
            {
                nm.OnClientDisconnectCallback -= OnDisconnected;
                nm.OnClientConnectedCallback -= OnClientConnected;
                if (nm.IsListening) nm.Shutdown();
                Destroy(nm.gameObject);
                nm = null;
            }
            CoopSession.Role = CoopRole.None;
            Voice.MicInput.Partner.Clear(); // câu nói của đồng đội không giữ lại sau phiên
        }

        void OnDestroy()
        {
            Shutdown();
            // menu nằm ngay trong BW_Main: chọn co-op ở menu rồi nạp lại scene thì giữ Pending cho lần nạp sau;
            // còn nếu phiên đã chạy (rời ván / về menu) thì kết thúc hẳn
            if (started) CoopSession.Clear();
        }
    }
}
