using Blackwood.Characters;
using Blackwood.Core;
using Blackwood.Inventory;
using Unity.Netcode;
using UnityEngine;

namespace Blackwood.Net
{
    /// <summary>
    /// Hình của một người chơi trong phòng co-op. Máy sở hữu: bám theo PlayerController thật (vị trí qua NetworkTransform
    /// quyền chủ sở hữu), gửi nhân vật / tốc độ đi / đèn pin; tự ẩn hình của chính mình (đã có thân góc nhìn thứ nhất).
    /// Máy kia: hiện thân đầy đủ, chạy hoạt cảnh theo tốc độ, bật quầng đèn pin.
    /// </summary>
    public class NetAvatar : NetworkBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private PlayerLook look;
        [SerializeField] private Animator animator;
        [SerializeField] private Light beam;

        public readonly NetworkVariable<int> Character = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<float> Speed = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<bool> Flashlight = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public static NetAvatar Remote { get; private set; }
        public PlayerCharacter CharacterValue => (PlayerCharacter)Character.Value;

        PlayerController pc; FlashlightItem flash; Vector3 lastPos; float smoothSpeed;

        public void Configure(GameObject vis, PlayerLook lk, Animator an, Light lt) { visual = vis; look = lk; animator = an; beam = lt; }

        public override void OnNetworkSpawn()
        {
            if (IsOwner)
            {
                Character.Value = GameManager.Instance != null ? (int)GameManager.Instance.Character : 0;
                if (visual != null) visual.SetActive(false); // thân của mình đã có ở góc nhìn thứ nhất
                if (beam != null) beam.enabled = false;
                name = "BW_NetAvatar_Local";
            }
            else
            {
                Remote = this;
                name = "BW_NetAvatar_Remote";
                Character.OnValueChanged += OnCharacter;
                OnCharacter(0, Character.Value);
                BlackwoodHUD.Toast(string.Format(T.Get("coop.partner_here"), CharacterName(CharacterValue)));
            }
        }

        public override void OnNetworkDespawn()
        {
            Character.OnValueChanged -= OnCharacter;
            if (Remote == this)
            {
                Remote = null;
                if (GameFlow.IsPlaying) BlackwoodHUD.Toast(T.Get("coop.partner_left"));
            }
        }

        void OnCharacter(int _, int c) { if (look != null) look.Apply((PlayerCharacter)c); }

        public static string CharacterName(PlayerCharacter c) => c == PlayerCharacter.Alex ? "Alex" : "Evelyn";

        void LateUpdate()
        {
            if (!IsSpawned) return;
            if (IsOwner) FollowLocalPlayer();
            else
            {
                if (animator != null) animator.SetFloat("Speed", Speed.Value);
                if (beam != null) beam.enabled = Flashlight.Value;
            }
        }

        void FollowLocalPlayer()
        {
            if (pc == null) { pc = FindFirstObjectByType<PlayerController>(); if (pc != null) lastPos = pc.transform.position; }
            if (pc == null) return;
            var p = pc.transform.position;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, pc.transform.eulerAngles.y, 0f));
            var d = p - lastPos; d.y = 0f; lastPos = p;
            float v = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
            smoothSpeed = Mathf.Lerp(smoothSpeed, Mathf.Min(v, 8f), 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (Mathf.Abs(Speed.Value - smoothSpeed) > 0.05f) Speed.Value = smoothSpeed;
            if (flash == null) flash = pc.GetComponentInChildren<FlashlightItem>(true);
            bool on = flash != null && flash.isActiveAndEnabled && flash.IsOn;
            if (Flashlight.Value != on) Flashlight.Value = on;
        }
    }
}
