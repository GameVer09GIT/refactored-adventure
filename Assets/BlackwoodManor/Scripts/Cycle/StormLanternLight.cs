using Blackwood.Core;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Đèn bão của Julian (§10): ở trong tầng hầm (khu của Toby) mà có đèn bão + dầu thì đèn tự sáng quanh người chơi, mỗi can
    /// cháy ~90 giây. Đèn là con của camera người chơi (luôn có bóng đổ theo ShadowBudget). Không đụng tới đèn pin.
    /// </summary>
    public class StormLanternLight : MonoBehaviour
    {
        [SerializeField] private ChildZone tunnels = new ChildZone();
        [SerializeField] private Light lamp;
        [SerializeField] private float intensity = 1.6f;

        public void Configure(ChildZone zone, Light l) { tunnels = zone; lamp = l; }

        PlayerController player; bool warned;

        private void Update()
        {
            var d = FiveDaysDirector.Instance;
            if (lamp == null) return;
            if (d == null || !d.Active || !GameFlow.IsPlaying) { lamp.enabled = false; return; }
            if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
            if (player.playerCamera != null && lamp.transform.parent != player.playerCamera)
            {
                lamp.transform.SetParent(player.playerCamera, false);
                lamp.transform.localPosition = new Vector3(0.25f, -0.35f, 0.3f);
            }
            bool need = tunnels.Contains(player.transform.position) && d.Items.Has(CycleInventory.Lantern);
            bool lit = need && d.Fuel.Burn(Time.deltaTime, d.Items);
            lamp.enabled = lit;
            if (lit)
            {
                lamp.intensity = intensity * (0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 6f, 0.3f));
                warned = false;
                if (d.Fuel.Seconds < 12f && d.Fuel.Seconds + Time.deltaTime >= 12f && !d.Items.Has(CycleInventory.Oil)) BlackwoodHUD.Toast(T.Get("cycle.lantern_low"));
            }
            else if (need && !warned) { warned = true; BlackwoodHUD.Toast(T.Get("cycle.lantern_empty")); }
        }
    }
}
