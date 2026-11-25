#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Blackwood.Core;
using Blackwood.Cycle;
using Blackwood.Net;
using UnityEngine;

namespace Blackwood.DebugTools
{
    /// <summary>
    /// Chỉ trong Editor: khi chạy trong người chơi ảo của Multiplayer Play Mode (bản sao dự án), tự vào phòng co-op ở 127.0.0.1
    /// bằng nhân vật Alex, chế độ Năm Ngày; ghi trạng thái (kết nối, đồng hồ, vị trí người chơi kia) ra file tạm chung của hệ thống
    /// (<c>%TEMP%/bw_coop_client.txt</c>) để máy chính kiểm tra. Editor chính không bị ảnh hưởng.
    /// </summary>
    public class CoopAutoTest : MonoBehaviour
    {
        public static string ReportPath => Path.Combine(Path.GetTempPath(), "bw_coop_client.txt");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Unity.Multiplayer.PlayMode.CurrentPlayer.IsMainEditor) return;
            if (FindFirstObjectByType<CoopAutoTest>() != null) return;
            var go = new GameObject("BW_CoopAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<CoopAutoTest>();
        }

        float lastRequest = -999f, connectedAt = -1f;
        string step = "";

        IEnumerator Start()
        {
            Write("boot");
            while (true)
            {
                // ở menu (lần đầu, hoặc vừa bị đá về vì chưa có phòng): chờ một chút rồi thử vào lại
                if (GameFlow.State == FlowState.Menu && Time.realtimeSinceStartup - lastRequest > 8f)
                {
                    yield return new WaitForSecondsRealtime(3f);
                    lastRequest = Time.realtimeSinceStartup;
                    CoopSession.BeginJoin("127.0.0.1", CoopSession.DefaultPort);
                    GameFlow.PendingCharacter = PlayerCharacter.Alex;
                    GameFlow.PendingMode = GameMode.FiveDays;
                    GameFlow.PendingNightmare = false;
                    SaveSystem.PendingLoad = null;
                    GameFlow.PendingStart = StartMode.NewGame;
                    ModalUI.Reset();
                    UI.LoadingScreen.Load();
                    Write("join requested");
                }
                if (GameFlow.IsPlaying)
                {
                    var pc = FindFirstObjectByType<PlayerController>();
                    if (pc != null) pc.mouseSensitivity = 0f;
                    var net = Unity.Netcode.NetworkManager.Singleton;
                    if (net != null && net.IsConnectedClient && connectedAt < 0f) { connectedAt = Time.realtimeSinceStartup; StartCoroutine(Demo(pc)); }
                    var d = FiveDaysDirector.Instance;
                    var nm = Unity.Netcode.NetworkManager.Singleton;
                    var remote = NetAvatar.Remote;
                    Write($"role={CoopSession.Role} connected={(nm != null && nm.IsConnectedClient)} " +
                          $"day={(d != null && d.Clock != null ? d.Clock.Day : -1)} minute={(d != null && d.Clock != null ? d.Clock.Minute : -1f):F1} " +
                          $"me={(GameManager.Instance != null ? GameManager.Instance.Character.ToString() : "?")} " +
                          $"remote={(remote != null ? remote.CharacterValue + "@" + remote.transform.position.ToString("F1") : "none")} " +
                          $"world={(CoopWorldSync.Instance != null)} " +
                          $"items=[{(d != null ? string.Join(",", d.Items.Serialize()) : "")}] " +
                          $"peakeRemote={(AI.HousekeeperAI.Instance != null && AI.HousekeeperAI.Instance.RemoteControlled)} " +
                          $"peake@{(AI.HousekeeperAI.Instance != null ? AI.HousekeeperAI.Instance.transform.position.ToString("F1") : "-")} " +
                          $"demonRemote={(DemonAI.Instance != null && DemonAI.Instance.RemoteControlled)} " +
                          $"me@{(pc != null ? pc.transform.position.ToString("F1") : "-")} step={step}");
                }
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        /// <summary>Sau khi vào phòng: bật đèn pin, đi chậm tới trước rồi quay lại (để máy chủ thấy hoạt cảnh đi và quầng đèn).</summary>
        IEnumerator Demo(PlayerController pc)
        {
            yield return new WaitForSecondsRealtime(4f);
            if (pc == null) yield break;
            var f = pc.GetComponentInChildren<Inventory.FlashlightItem>(true);
            if (f != null) f.SetLightStateImmediate(true);
            var cc = pc.GetComponent<CharacterController>();
            for (int leg = 0; leg < 2; leg++)
            {
                var dir = (leg % 2 == 0 ? 1f : -1f) * pc.transform.forward;
                for (float t = 0f; t < 2.5f; t += Time.deltaTime)
                {
                    if (cc != null && cc.enabled) cc.Move(dir * 1.6f * Time.deltaTime + Vector3.down * 2f * Time.deltaTime);
                    yield return null;
                }
            }
            // đợt 2: đồ dùng chung — máy khách "nhặt" xà beng
            step = "pickup";
            var d = FiveDaysDirector.Instance;
            if (d != null) d.Items.Add(CycleInventory.Crowbar);
            yield return new WaitForSecondsRealtime(4f);
            // vào dinh thự (lãnh thổ Bà Peake) → máy chủ giao Bà Peake cho máy này
            step = "enter_mansion";
            if (UnityEngine.AI.NavMesh.SamplePosition(new Vector3(84f, 11f, 14f), out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
            {
                if (cc != null) cc.enabled = false;
                pc.transform.position = hit.position;
                if (cc != null) cc.enabled = true;
            }
            yield return new WaitForSecondsRealtime(8f);
            // chết: tỉnh lại trên giường, báo chủ phòng
            step = "die";
            if (DeathScreenManager.Instance != null) DeathScreenManager.Instance.TriggerJumpscareSequence();
            yield return new WaitForSecondsRealtime(14f);
            step = "after_death";
        }

        static void Write(string s)
        {
            try { File.WriteAllText(ReportPath, System.DateTime.Now.ToString("HH:mm:ss") + " " + s); } catch (IOException) { }
        }
    }
}
#endif
