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
                if (GameFlow.State != FlowState.Menu && GameFlow.State != FlowState.Boot)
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
                          $"me@{(pc != null ? pc.transform.position.ToString("F1") : "-")} step={step} flow={GameFlow.State} " +
                          $"ending={(Narrative.EndingDirector.Instance != null && Narrative.EndingDirector.Instance.Running)} " +
                          $"micNoise={(Voice.MicInput.Instance != null ? Voice.MicInput.Instance.NoiseEvents : -1)}");
                }
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        /// <summary>Sau khi vào phòng: bật đèn pin, đi chậm tới trước rồi quay lại (để máy chủ thấy hoạt cảnh đi và quầng đèn).</summary>
        IEnumerator Demo(PlayerController pc)
        {
            // micro giả lập (không mở micro thật): bật voice chat + cho phép nhại, rồi "nói" vài câu bằng tín hiệu
            Voice.MicInput.SimulatedOnly = true;
            UI.BlackwoodSettings.VoiceChat = true; UI.BlackwoodSettings.AllowMimic = true;
            StartCoroutine(Speak());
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
            yield return new WaitForSecondsRealtime(3f);
            // đợt 3: ngủ một mình cạnh giường → chủ phòng từ chối
            step = "sleep_alone";
            var bed = d != null ? d.BedSpawn : null;
            if (bed != null)
            {
                if (cc != null) cc.enabled = false;
                pc.transform.position = bed.position;
                if (cc != null) cc.enabled = true;
            }
            d?.Sleep();
            yield return new WaitForSecondsRealtime(4f);
            // chờ chủ phòng tới cạnh giường rồi ngủ cùng
            step = "wait_host_bed";
            for (float t = 0f; t < 90f; t += 0.5f)
            {
                var r = NetAvatar.Remote;
                if (r != null && bed != null && Vector3.Distance(r.transform.position, bed.position) < 4f) break;
                yield return new WaitForSecondsRealtime(0.5f);
            }
            step = "sleep_both";
            d?.Sleep();
            yield return new WaitForSecondsRealtime(8f);
            step = "idle";
        }

        /// <summary>Ba "câu nói" giả: 1,5 giây âm có lên xuống như giọng, cách nhau 0,8 giây im lặng.</summary>
        IEnumerator Speak()
        {
            yield return new WaitForSecondsRealtime(2f);
            var buf = new float[320]; int t = 0;
            for (int sentence = 0; sentence < 3; sentence++)
            {
                step = "speak_" + sentence;
                for (float e = 0f; e < 1.5f; e += 0.02f)
                {
                    for (int i = 0; i < buf.Length; i++, t++)
                    {
                        float f = 180f + 60f * Mathf.Sin(t / 4000f);
                        buf[i] = 0.25f * Mathf.Sin(2f * Mathf.PI * f * t / 16000f) * (0.6f + 0.4f * Mathf.Sin(t / 900f));
                    }
                    Voice.MicInput.Instance?.Inject(buf, buf.Length);
                    yield return new WaitForSecondsRealtime(0.02f);
                }
                yield return new WaitForSecondsRealtime(0.8f);
            }
            step = "spoken";
        }

        static void Write(string s)
        {
            try { File.WriteAllText(ReportPath, System.DateTime.Now.ToString("HH:mm:ss") + " " + s); } catch (IOException) { }
        }
    }
}
#endif
