using TMPro;
using UnityEngine;

namespace Blackwood.Core
{
    /// <summary>Chữ TextMeshPro trong scene lấy theo khóa của bảng chữ (đổi theo ngôn ngữ đang chọn khi bật).</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedLabel : MonoBehaviour
    {
        [SerializeField] private string key;
        public void Configure(string textKey) { key = textKey; Refresh(); }
        private void OnEnable() => Refresh();
        public void Refresh() { var t = GetComponent<TMP_Text>(); if (t != null && !string.IsNullOrEmpty(key)) t.text = T.Get(key); }
    }
}
