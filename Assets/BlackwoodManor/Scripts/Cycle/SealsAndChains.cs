using Blackwood.Core;
using Blackwood.Horror;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Đêm cuối (§8.3): mỗi em tới giai đoạn 4 thì một dấu ấn trên cửa Sảnh Tế tắt và một sợi xích trên nắp hầm bếp đứt.
    /// Đủ 5: dinh thự rung chuyển, nắp hầm bật mở (cờ CellarOpened) và cửa Sảnh Tế mở.
    /// </summary>
    public class SealsAndChains : MonoBehaviour
    {
        [SerializeField] private GameObject[] chains = new GameObject[0];
        [SerializeField] private GameObject[] seals = new GameObject[0];
        [Tooltip("Cánh cửa đá Sảnh Tế (ẩn khi đủ 5 dấu ấn tắt)")]
        [SerializeField] private GameObject sealDoor;
        [SerializeField] private AudioClip breakClip, rumbleClip;

        public void Configure(GameObject[] chainObjs, GameObject[] sealObjs, GameObject door, AudioClip brk, AudioClip rumble)
        {
            chains = chainObjs; seals = sealObjs; sealDoor = door; breakClip = brk; rumbleClip = rumble;
        }

        int shown = -1;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (d == null || !d.Active) return;
            int n = d.ReadyCount;
            if (n == shown) return;
            bool live = shown >= 0; // lần đầu (vừa nạp) chỉ đặt trạng thái, không phát âm thanh
            for (int i = 0; i < chains.Length; i++) if (chains[i] != null) chains[i].SetActive(i >= n);
            for (int i = 0; i < seals.Length; i++) if (seals[i] != null) seals[i].SetActive(i >= n);
            if (live && n > shown && breakClip != null) AmbientScares.Play2D(breakClip, 0.8f);
            bool all = n >= Mathf.Max(1, d.Children.Count);
            if (sealDoor != null) sealDoor.SetActive(!all);
            var gm = GameManager.Instance;
            if (all && gm != null && !gm.Has(StoryFlag.CellarOpened))
            {
                gm.SetFlag(StoryFlag.CellarOpened);
                if (live)
                {
                    if (rumbleClip != null) AmbientScares.Play2D(rumbleClip, 1f);
                    CameraShake.Shake(2.5f, 0.5f);
                    BlackwoodHUD.Toast(T.Get("cycle.all_ready"));
                }
            }
            shown = n;
        }
    }
}
