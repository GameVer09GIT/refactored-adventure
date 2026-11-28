using UnityEngine;

namespace Blackwood.Rendering
{
    /// <summary>
    /// Khu ngầm dưới Nhà Hale (tầng hầm map cũ, ~1.500 renderer) chỉ vẽ và bật đèn khi người chơi ở trong/dưới Nhà Hale.
    /// Ở ngoài thì tắt renderer + đèn (collider giữ nguyên) để khỏi tốn GPU — từ mặt đất không nhìn thấy khu này.
    /// </summary>
    public class UndergroundCulling : MonoBehaviour
    {
        [Tooltip("Vùng XZ bật khu ngầm (Nhà Hale + chân cầu thang); ra khỏi vùng và đứng trên mặt đất thì tắt")]
        [SerializeField] private Rect activeArea = Rect.MinMaxRect(58f, -102f, 118f, -42f);
        [Tooltip("Thấp hơn độ cao này (m) thì luôn bật (đang ở dưới đất)")]
        [SerializeField] private float undergroundY = 9.6f;

        private Renderer[] renderers;
        private Light[] lights;
        private bool[] lightWasOn;
        private Transform player;
        private bool visible = true;

        public void Configure(Rect area, float y) { activeArea = area; undergroundY = y; }

        private void Start()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            lights = GetComponentsInChildren<Light>(true);
            lightWasOn = new bool[lights.Length];
            for (int i = 0; i < lights.Length; i++) lightWasOn[i] = lights[i].enabled;
            Apply(false);
        }

        private void Update()
        {
            if (player == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc == null) return;
                player = pc.transform;
            }
            var p = player.position;
            bool want = p.y < undergroundY || activeArea.Contains(new Vector2(p.x, p.z));
            if (want != visible) Apply(want);
        }

        private void Apply(bool on)
        {
            visible = on;
            foreach (var r in renderers) if (r != null) r.enabled = on;
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].enabled = on && lightWasOn[i];
        }
    }
}
