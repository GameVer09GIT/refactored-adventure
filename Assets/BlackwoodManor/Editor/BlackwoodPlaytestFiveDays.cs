using System.Linq;
using Blackwood.Core;
using Blackwood.Cycle;
using Blackwood.Narrative;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Chơi thử tự động chế độ Năm Ngày (kịch bản v11), trọn mạch chơi đơn: ban ngày nhặt đồ + đọc manh mối ★ + lấy kỷ vật,
    /// ngủ sang đêm, kiểm tra hai con quái (Bà Peake đi tuần trong nhà, con quỷ thấy đèn pin ngoài trời), giải trói cả 5 đốm sáng bằng
    /// đúng vật gọi hồn (Annie trong sương, Rosie lúc mưa nửa đêm, Toby ngồi hết bài hát),
    /// giao vòng nguyện vọng, nắp hầm mở, vào Sảnh Tế: từ chối con quỷ → trận cuối → đập Cổ Vật (Kết Siêu Thoát) hoặc nhận lời
    /// (Kết Tân Chủ Nhân). Đi qua IInteractable thật; kiểm tra giai đoạn từng em sau mỗi bước. Chạy trên slot 2.
    /// </summary>
    public static partial class BlackwoodPlaytestFiveDays
    {
        [MenuItem("Blackwood/Test/Auto Playthrough - Five Days (Set Free)")]
        static void MenuFree() => BlackwoodPlaytest.StartFiveDays(PlayerCharacter.Evelyn, false);
        [MenuItem("Blackwood/Test/Auto Playthrough - Five Days (New Master)")]
        static void MenuMaster() => BlackwoodPlaytest.StartFiveDays(PlayerCharacter.Alex, true);
    }

    public static partial class BlackwoodPlaytest
    {
        static FiveDaysDirector FD => FiveDaysDirector.Instance;
        static ChildProgress Kid(string k) => FD != null ? FD.Child(k) : null;
        static ChildGhostAI Ghost(string k) => Object.FindObjectsByType<ChildGhostAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(g => g.Key == k);
        static readonly string[] Kids = { "ollie", "annie", "rosie", "toby", "henry" };

        public static string StartFiveDays(PlayerCharacter who, bool accept)
        {
            if (!EditorApplication.isPlaying) return "Cần vào Play trước (đang ở menu chính).";
            steps.Clear();
            tag = "FiveDays_" + who + (accept ? "_Master" : "_Free");
            BuildFiveDays(who, accept);
            Begin();
            return "PLAYTEST bắt đầu: " + tag + " (" + steps.Count + " bước)";
        }

        /// <summary>Đứng cách vật <paramref name="dist"/> m, nhìn vào nó (chụp ảnh hồn ma đang săn mà không bị bắt ngay).</summary>
        static void StandAway(Transform t, float dist)
        {
            var target = t.position + Vector3.up * 0.9f;
            for (int k = 0; k < 12; k++)
            {
                var probe = t.position + Quaternion.Euler(0, k * 30f, 0) * Vector3.forward * dist;
                if (UnityEngine.AI.NavMesh.SamplePosition(probe, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas) && !Physics.Linecast(hit.position + Vector3.up * 1.5f, target, ~0, QueryTriggerInteraction.Ignore))
                {
                    var flat = target - hit.position; flat.y = 0f;
                    Teleport(hit.position, Quaternion.LookRotation(flat).eulerAngles.y, 8f);
                    return;
                }
            }
            StandNear(t);
        }

        static string StageIs(string k, ChildStage s) { var c = Kid(k); return c == null ? "không có " + k : c.Stage == s ? null : k + " đang ở " + c.Stage + " (cần " + s + ")"; }

        static void UseStep(string label, string spot, System.Func<string> check = null)
        {
            string err = null;
            Add(label, () => { err = Use(spot); }, After(0.4f), () => { CloseReader(); return err ?? check?.Invoke(); });
        }

        static void BuildFiveDays(PlayerCharacter who, bool accept)
        {
            Add("Menu chính", null, () => GameFlow.State == FlowState.Menu && Elapsed > 1.5f, 60f, null, true);
            Add("Trò chơi mới — Năm Ngày (" + who + ", slot " + TestSlot + ")", () =>
            {
                SaveSystem.CurrentSlot = TestSlot;
                GameFlow.PendingCharacter = who;
                GameFlow.PendingMode = GameMode.FiveDays;
                GameFlow.PendingNightmare = false;
                // giả lập đã tua lại một lần (không nhớ tên em nào → không đổi tiến độ) để kiểm tra ghi chú của chính mình
                LoopMemoryStore.Save(new LoopMemory { Loops = 1 });
                SaveSystem.PendingLoad = null;
                PlayerPrefs.SetInt("kh_deaths_run", 0);
                GameFlow.PendingStart = StartMode.NewGame;
                ModalUI.Reset();
                UI.LoadingScreen.Load();
            }, () => GameFlow.State == FlowState.Playing && PC != null && FD != null && FD.Active, 300f,
                () => GM.Mode != GameMode.FiveDays ? "sai chế độ " + GM.Mode : FD.Clock.IsNight ? "ván mới phải bắt đầu ban ngày" : null, true);
            Add("Ổn định", () => { PC.mouseSensitivity = 0f; DebugTools.CheatSettings.AIEnabled = false; Shot(tag + "_00_day1"); }, After(2f), () =>
            {
                // nội dung chiến dịch cũ phải ẩn, của Năm Ngày phải hiện
                if (Find("Relic_Moc") != null && Find("Relic_Moc").gameObject.activeInHierarchy) return "kỷ vật chiến dịch cũ còn hiện";
                var hk = AI.HousekeeperAI.Instance;
                if (hk == null || !hk.FiveDaysMode) return "bà Peake không ở chế độ Năm Ngày";
                if (DemonAI.Instance == null) return "không có con quỷ ngoài trời";
                return Find("BW_FiveDaysWorld") != null && Find("BW_FiveDaysWorld").gameObject.activeInHierarchy ? null : "thế giới Năm Ngày bị tắt";
            });

            Add("Trại Nhà Hale: ghi chú của chính mình", () => StandNear(Find("LoopNote")), After(1f), () =>
            {
                var n = Find("LoopNote_Paper");
                if (n == null || !n.gameObject.activeInHierarchy) return "ghi chú vòng lặp không hiện";
                var err = Use("LoopNote"); Shot(tag + "_00b_loopnote"); CloseReader();
                return err ?? (FD.Items.Has(CycleInventory.LoopNoteRead) ? null : "chưa ghi nhận đã đọc ghi chú");
            });

            // ---------------- ban ngày: đồ mở đường + món khắc chế
            UseStep("Kho: xà beng", "Item_Crowbar", () => FD.Items.Has(CycleInventory.Crowbar) ? null : "chưa có xà beng");
            UseStep("Kho: can dầu", "Item_Oil", () => FD.Items.Has(CycleInventory.Oil) ? null : "chưa có dầu");
            UseStep("Nhà Hale: đèn bão", "Item_Lantern", () => FD.Items.Has(CycleInventory.Lantern) ? null : "chưa có đèn bão");
            UseStep("Chai rỗng", "Item_Bottle_1", () => FD.Items.Has(CycleInventory.BottleEmpty) ? null : "chưa có chai");
            UseStep("Giếng: múc nước", "Well_Fill", () => FD.Items.Has(CycleInventory.BottleFull) && Kid("rosie").HasCounterItem ? null : "chưa có nước giếng");
            UseStep("Va li: túi đất (khắc chế Ollie)", "Counter_Soil", () => Kid("ollie").HasCounterItem ? null : "chưa có túi đất");
            UseStep("Trạm gác: chuông bạc (khắc chế Annie)", "Counter_Bell", () => Kid("annie").HasCounterItem ? null : "chưa có chuông");
            UseStep("Phòng Trẻ Em: hộp nhạc (khắc chế Toby)", "Counter_MusicBox", () => Kid("toby").HasCounterItem ? null : "chưa có hộp nhạc");
            UseStep("Phòng Trẻ Em: cây nến (khắc chế Henry)", "Counter_Candle", () => Kid("henry").HasCounterItem ? null : "chưa có nến");
            UseStep("Hầm Nhà Hale: nạy ván chắn", "Barrier_Boards", () => FD.Items.Has(CycleInventory.BoardsOpen) ? null : "ván chưa mở");
            Add("Đi vào đường hầm (đèn bão cháy)", () => Teleport(new Vector3(86f, 1.05f, -75.5f), 90f), After(1.5f), () =>
            {
                var l = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == "StormLanternLight");
                Shot(tag + "_01_tunnel");
                return l != null && l.enabled ? null : "đèn bão không sáng trong hầm";
            });

            // ---------------- manh mối ★ (2 mỗi em) → giai đoạn 2
            var stars = new (string kid, string a, string b)[]
            {
                ("ollie", "Clue_Diary_1812", "Clue_Suitcase"), ("annie", "Clue_Mailbox", "Clue_Swing"), ("rosie", "Clue_Diary_2012", "Clue_WellDrawing"),
                ("toby", "Clue_Diary_2112", "Clue_Lullaby"), ("henry", "Clue_Diary_2212", "Clue_AgnesNote"),
            };
            foreach (var s in stars)
            {
                UseStep("Manh mối ★ " + s.kid + " (1)", s.a);
                UseStep("Manh mối ★ " + s.kid + " (2)", s.b, () => StageIs(s.kid, ChildStage.Calmed));
            }
            // ---------------- kỷ vật (ban ngày)
            foreach (var r in new[] { ("ollie", "Relic_Boat"), ("annie", "Spot_Hollow"), ("rosie", "Relic_Ribbon"), ("toby", "Relic_Marble"), ("henry", "Relic_Watch") })
                UseStep("Kỷ vật " + r.Item1, r.Item2, () => Kid(r.Item1).HasRelic ? null : "chưa có kỷ vật");
            // ---------------- bảy cuộn băng của Julian (chỉ kịch bản thắng: đủ băng thì có cảnh dấu tay Julian)
            if (!accept)
                for (int t = 1; t <= 7; t++)
                {
                    int tt = t;
                    UseStep("Băng Julian " + tt, "Tape_" + tt, () => FD.TapesHeard >= tt ? null : "mới nghe " + FD.TapesHeard + " cuộn");
                }
            Add("Ảnh: đồng hồ lớn, bể nước, cây sồi", () => { StandNear(Find("GrandClock")); }, After(0.6f), () => { Shot(tag + "_02_clock"); return null; });
            Add("Ảnh: cây sồi + xích đu", () => StandNear(Find("Annie_Swing")), After(0.6f), () => { Shot(tag + "_03_oak"); return null; });

            // ---------------- ngủ → đêm 1
            Add("Ngủ trên giường → 21:00", () => FD.Sleep(), () => FD.Clock.IsNight && GameFlow.IsPlaying && Elapsed > 4f, 20f,
                () => SaveSystem.SlotExists(TestSlot) ? null : "ngủ không lưu game");
            Add("Nửa đêm (mưa to)", () => FD.Clock.Set(FD.Clock.Day, 1030f, false), After(1.5f), () => FD.IsRaining ? null : "không mưa lúc nửa đêm");
            // ---------------- hai con quái
            Add("Đêm: Bà Peake đi tuần (trong lãnh thổ)", () => { DebugTools.CheatSettings.AIEnabled = true; Teleport(new Vector3(89.4f, 10.2f, -48f), 0f); }, After(2.5f), () =>
            {
                var hk = AI.HousekeeperAI.Instance;
                if (hk.Dormant) return "Bà Peake vẫn nghỉ lúc nửa đêm";
                var hp = hk.transform.position;
                bool inMansion = hp.x > 65f && hp.x < 112f && hp.z > 6f && hp.z < 29f && hp.y > 9f;
                bool under = hp.y < 8f && hp.z < -60f;
                return inMansion || under ? null : "Bà Peake ở ngoài lãnh thổ " + hp.ToString("F1");
            });
            Add("Đêm: bật đèn pin ngoài sân → con quỷ thấy", () =>
            {
                var dm = DemonAI.Instance;
                var p = dm.transform.position + (new Vector3(75f, dm.transform.position.y, -27f) - dm.transform.position).normalized * 18f;
                if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 6f, UnityEngine.AI.NavMesh.AllAreas)) p = h.position;
                var flat = dm.transform.position - p; flat.y = 0f;
                Teleport(p, Quaternion.LookRotation(flat).eulerAngles.y);
                Inventory.HotbarInventory.Instance.SelectSlot(0);
                Items.BatteryPool.Instance?.SetValue(100f);
            }, After(0.8f));
            Add("  bật đèn pin", () => { var fl = PC.GetComponentInChildren<Inventory.FlashlightItem>(true); if (fl != null && !fl.IsOn) fl.ToggleFlashlight(); },
                () => { bool ok = DemonAI.Instance.State == DemonState.Chase; if (!ok && Elapsed > 7.85f && Elapsed < 7.95f) Log("  con quỷ: " + DemonAI.Instance.DebugLine()); return ok; }, 8f, () =>
            {
                Log("  con quỷ: " + DemonAI.Instance.DebugLine());
                Shot(tag + "_03b_demon");
                DebugTools.CheatSettings.AIEnabled = false;
                var fl = PC.GetComponentInChildren<Inventory.FlashlightItem>(true);
                if (fl != null && fl.IsOn) fl.ToggleFlashlight();
                return null;
            });
            Add("Đêm: chạy vào Nhà Hale → con quỷ mất dấu", () => { DebugTools.CheatSettings.AIEnabled = true; Teleport(new Vector3(89.4f, 10.2f, -62f), 0f); },
                () => DemonAI.Instance.State != DemonState.Chase, 10f, () => { DebugTools.CheatSettings.AIEnabled = false; return deaths > 0 ? "bị bắt" : null; });

            foreach (var k in new[] { "ollie", "henry", "toby" })
            {
                string kk = k;
                Add("Đêm: " + kk + " xuất hiện", null, () => Ghost(kk) != null && Ghost(kk).Present, 25f);
                Add("Đêm: dùng vật gọi hồn lên " + kk, () => { var g = Ghost(kk); StandNear(g.transform); if (g.CanInteract()) g.Interact(); }, After(0.6f),
                    () => Ghost(kk).Revealed && Kid(kk).CounterUsedTonight ? null : kk + " không hiện rõ");
                Add("Ảnh: " + kk, () => StandNear(Ghost(kk).transform), After(0.6f), () => { Shot(tag + "_04_" + kk); return null; });
                if (kk == "toby")
                    Add("Toby: ngồi cạnh em tới hết bài hát", null, () => Ghost("toby").CanInteract(), 40f,
                        () => Elapsed >= 28.5f ? null : $"trao kỷ vật được quá sớm (đã ngồi {Time.time - Field<float>(Ghost("toby"), "revealedAt"):F1} s, prompt {Ghost("toby").Prompt})");
                Add("Đêm: trao kỷ vật cho " + kk, () => { var g = Ghost(kk); if (g.CanInteract()) g.Interact(); }, After(0.8f), () => StageIs(kk, ChildStage.Helping));
            }
            Add("Henry đưa vỏ ốc", null, null, 1f, () => Kid("henry").HasWishItem ? null : "chưa nhận vỏ ốc");
            // Rosie: tạt nước giếng (biến mất) rồi buộc ruy băng lên đèn lồng lúc mưa
            Add("Đêm: Rosie xuất hiện", null, () => Ghost("rosie") != null && Ghost("rosie").Present, 25f);
            Add("Ảnh: Rosie (từ xa 8 m)", () => StandAway(Ghost("rosie").transform, 8f), After(0.5f), () => { Shot(tag + "_04_rosie"); return null; });
            Add("Đêm: tạt nước giếng vào đốm sáng Rosie", () => { var g = Ghost("rosie"); StandNear(g.transform); if (g.CanInteract()) g.Interact(); }, After(0.6f),
                () => Ghost("rosie").Revealed && Kid("rosie").CounterUsedTonight && !FD.Items.Has(CycleInventory.BottleFull) ? null : "Rosie chưa hiện rõ / chai chưa dùng");
            UseStep("Đêm: buộc ruy băng lên đèn lồng", "Spot_Lantern", () => StageIs("rosie", ChildStage.Helping));
            // Annie: bước vào sương nấc 2 → em đếm → rung chuông → đặt búp bê vào hốc cây
            Add("Đêm: bước vào sương (nấc 2)", () => Teleport(new Vector3(-10f, 10.2f, -44f), 270f), () => Object.FindFirstObjectByType<AnnieFogGame>().CanInteract(), 10f,
                () => { Shot(tag + "_05_annie_fog"); return null; });
            Add("Rung chuông bạc", () => Object.FindFirstObjectByType<AnnieFogGame>().Interact(), After(1.5f), () => Kid("annie").CounterUsedTonight ? null : "chuông không có tác dụng");
            UseStep("Đặt búp bê vào hốc cây sồi", "Spot_Hollow", () => StageIs("annie", ChildStage.Helping));

            // ---------------- vòng nguyện vọng
            UseStep("Bức vẽ của Ollie", "Wish_Drawing", () => Kid("ollie").HasWishItem ? null : "chưa có bức vẽ");
            UseStep("Vòng hoa của Annie", "Clue_Swing", () => Kid("annie").HasWishItem ? null : "chưa có vòng hoa");
            UseStep("Chăn len của Rosie", "Wish_Blanket", () => Kid("rosie").HasWishItem ? null : "chưa có chăn");
            UseStep("Đắp chăn cho Toby", "Spot_TobyCorner", () => StageIs("rosie", ChildStage.Ready));
            UseStep("Bản đồ phấn của Toby", "Spot_TobyCorner", () => Kid("toby").HasWishItem ? null : "chưa có bản đồ");
            UseStep("Bức vẽ → hốc cây (Annie xem)", "Spot_Hollow", () => StageIs("ollie", ChildStage.Ready));
            UseStep("Vòng hoa → đèn lồng của Rosie", "Spot_Lantern", () => StageIs("annie", ChildStage.Ready));
            UseStep("Bản đồ → đồng hồ lớn (Henry)", "Spot_ClockBase", () => StageIs("toby", ChildStage.Ready));
            UseStep("Vỏ ốc → Ollie (bể nước)", "Clue_Scratches", () => StageIs("henry", ChildStage.Ready));
            Add("5 em trên bậc thềm Nhà Hale, xích đứt, nắp hầm mở", () => StandNear(Find("Porch_2")), After(2f), () =>
            {
                Shot(tag + "_06_porch");
                if (FD.ReadyCount != 5) return "mới " + FD.ReadyCount + "/5 em sẵn sàng";
                if (!GM.Has(StoryFlag.CellarOpened)) return "nắp hầm chưa mở";
                var door = Find("SealDoor"); if (door != null && door.gameObject.activeInHierarchy) return "cửa 5 dấu ấn chưa mở";
                return Kids.All(k => Ghost(k) == null || Vector3.Distance(Ghost(k).transform.position, Find("Porch_2").position) < 6f) ? null : "có em chưa đứng ở bậc thềm";
            });

            // ---------------- nhật ký bà Peake: trang đầu (trại Nhà Hale) + trang cuối (trước cửa Sảnh Tế) → đủ 7 trang
            UseStep("Nhật ký: trang đầu", "Diary_FirstPage");
            Add("Nhật ký: trang 23/12 trước cửa Sảnh Tế", () => StandNear(Find("Diary_LastPage_Paper")), After(1f), () =>
            {
                Shot(tag + "_06b_lastpage");
                var err = Use("Diary_LastPage"); CloseReader();
                return err ?? (FD.DiaryPagesRead == FiveDaysDirector.DiaryPageCount ? null : "mới đọc " + FD.DiaryPagesRead + "/7 trang");
            });

            // ---------------- Sảnh Tế
            Add("Vào Sảnh Tế", () => Teleport(new Vector3(58.7f, 1.05f, 13.0f), 180f), () => GameFlow.State == FlowState.Intro, 8f, null, true);
            Add("Con quỷ nói, hiện lựa chọn", null, () => Find("BW_RitualV10Choice") != null, 40f, () => { Shot(tag + "_07_demon"); return null; }, true);
            Add(accept ? "Nhận lời con quỷ" : "Từ chối con quỷ", () =>
            {
                var b = FindButtonByLabel(T.Get(accept ? "cycle.choice_accept" : "cycle.choice_refuse"));
                b?.onClick.Invoke();
            }, () => Find("BW_RitualV10Choice") == null, 5f);
            if (accept)
            {
                Add("Kết Tân Chủ Nhân", null, () => EndingDirector.Instance != null && EndingDirector.Instance.Running, 20f,
                    () => GM.Has(StoryFlag.Ending2) ? null : "chưa vào kết Tân Chủ Nhân");
            }
            else
            {
                // Trận cuối: tránh con quỷ (luôn đứng phía đối diện trong sảnh) trong lúc 5 em giữ chân nó và đặt kỷ vật
                var rv = new RitualV10[1];
                Add("Trận cuối: năm em giữ chân con quỷ", () => rv[0] = Object.FindFirstObjectByType<RitualV10>(), () =>
                {
                    var demon = Find("Demon_Blackwood");
                    if (demon != null && PC != null && demon.gameObject.activeInHierarchy && Vector3.Distance(demon.position, PC.transform.position) < 4.5f)
                    {
                        // né sang điểm trống xa con quỷ nhất trong 8 điểm quanh tâm sảnh (người chơi thật chạy vòng quanh bệ đá)
                        var c = new Vector3(58.7f, 1.05f, 8.3f);
                        var best = c; float bd = -1f;
                        for (int k = 0; k < 8; k++)
                        {
                            var q = c + Quaternion.Euler(0, k * 45f, 0) * Vector3.forward * 4.3f;
                            if (!UnityEngine.AI.NavMesh.SamplePosition(q, out var hh, 1.2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                            float dd = Vector3.Distance(hh.position, demon.position);
                            if (dd > bd) { bd = dd; best = hh.position; }
                        }
                        Teleport(best, 0f);
                    }
                    return rv[0] != null && rv[0].CanSmash;
                }, 50f, () => { Shot(tag + "_08_final"); return deaths > 0 ? "bị con quỷ bắt" : null; }, true);
                Add("Đập vỡ Cổ Vật", () =>
                {
                    var at = Object.FindFirstObjectByType<ArtifactTarget>();
                    StandNear(at.transform);
                    if (at.CanInteract()) at.Interact();
                }, () => EndingDirector.Instance != null && EndingDirector.Instance.Running, 40f,
                    () => GM.Has(StoryFlag.Ending1) ? null : "chưa vào Kết Siêu Thoát");
            }
            AddEndingTail();
        }
    }
}
