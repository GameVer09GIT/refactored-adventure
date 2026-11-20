using System.Collections;
using Blackwood.Core;
using Blackwood.Interaction;
using Blackwood.Sequences;
using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>
    /// Lối tắt của Toby (§5.2): khi Toby đã chuyển sang giúp đỡ, đoạn hầm sập mở thành đường bò dài từ hầm Nhà Hale tới hành lang
    /// xà lim của hầm tế dưới bếp (cửa Sảnh Tế vẫn bị 5 dấu ấn phong kín). Đi hai chiều.
    /// </summary>
    public class TunnelPassage : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform exit;
        [Tooltip("Đống đất đá chắn lối (ẩn khi Toby đã mở)")]
        [SerializeField] private GameObject rubble;
        [SerializeField] private bool needsToby = true;

        public void Configure(Transform exitPoint, GameObject rubbleObj, bool toby) { exit = exitPoint; rubble = rubbleObj; needsToby = toby; }

        bool Open
        {
            get
            {
                var d = FiveDaysDirector.Instance;
                if (d == null || !d.Active) return false;
                var t = d.Child("toby");
                return !needsToby || t != null && t.Stage >= ChildStage.Helping;
            }
        }

        bool moving;

        private void Update()
        {
            if (rubble != null && FiveDaysDirector.Instance != null && FiveDaysDirector.Instance.Active && rubble.activeSelf == Open) rubble.SetActive(!Open);
        }

        public string Prompt => Open ? T.Get("cycle.tunnel_go") : T.Get("cycle.tunnel_blocked");
        public bool CanInteract() => Open && !moving && exit != null && GameFlow.IsPlaying;
        public void Interact() { if (CanInteract()) StartCoroutine(Go()); }

        IEnumerator Go()
        {
            moving = true;
            var pc = FindFirstObjectByType<PlayerController>();
            pc.SetControlEnabled(false);
            yield return CutsceneKit.Fade(1f, 1f);
            BlackwoodHUD.Subtitle(T.Get("cycle.tunnel_crawl"), 2.5f);
            yield return new WaitForSeconds(2.2f);
            var cc = pc.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            pc.transform.SetPositionAndRotation(exit.position, Quaternion.Euler(0f, exit.eulerAngles.y, 0f));
            if (cc != null) cc.enabled = true;
            pc.SetPitch(0f);
            yield return CutsceneKit.Fade(0f, 1f);
            pc.SetControlEnabled(true);
            moving = false;
        }
    }
}
