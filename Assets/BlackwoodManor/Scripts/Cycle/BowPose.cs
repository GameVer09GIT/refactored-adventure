using UnityEngine;

namespace Blackwood.Cycle
{
    /// <summary>Cúi đầu: xoay thêm xương cột sống sau khi Animator đã ghi tư thế (LateUpdate).</summary>
    public class BowPose : MonoBehaviour
    {
        public float Angle;
        Transform spine, neck;
        void Start()
        {
            var an = GetComponentInChildren<Animator>();
            if (an != null && an.isHuman) { spine = an.GetBoneTransform(HumanBodyBones.Spine); neck = an.GetBoneTransform(HumanBodyBones.Neck); }
        }
        void LateUpdate()
        {
            if (Angle <= 0.01f) return;
            var axis = transform.right;
            if (spine != null) spine.rotation = Quaternion.AngleAxis(Angle * 0.7f, axis) * spine.rotation;
            if (neck != null) neck.rotation = Quaternion.AngleAxis(Angle * 0.5f, axis) * neck.rotation;
        }
    }
}
