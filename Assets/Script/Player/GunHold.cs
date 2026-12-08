using UnityEngine;

public class GunHold : MonoBehaviour
{
    public Animator body;
    public Vector3 gripOffset = Vector3.zero;
    public float minHandGap = 0.12f;
    public float maxHandGap = 0.7f;
    public float turnSmooth = 25f;

    [Header("Aim correction")]
    [Range(0f, 1f)] public float aimCorrection = 1f;
    public float maxCorrectionAngle = 50f;

    Transform rightHand, leftHand, chest, root;
    Movement movement;
    CameraFollow follow;

    void Start()
    {
        movement = GetComponentInParent<Movement>();
        if (body == null && movement != null) body = movement.anim;
        if (body != null && body.isHuman)
        {
            rightHand = body.GetBoneTransform(HumanBodyBones.RightHand);
            leftHand = body.GetBoneTransform(HumanBodyBones.LeftHand);
            chest = body.GetBoneTransform(HumanBodyBones.UpperChest)
                 ?? body.GetBoneTransform(HumanBodyBones.Chest)
                 ?? body.GetBoneTransform(HumanBodyBones.Spine);
        }
        root = body != null ? body.transform : transform.parent;
        if (Camera.main != null) follow = Camera.main.GetComponent<CameraFollow>();
    }

    void LateUpdate()
    {
        if (rightHand == null) return;
        AimCorrect();
        HandsOnGun(out Vector3 forward);
        Quaternion want = Quaternion.LookRotation(forward, root.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, want, turnSmooth * Time.deltaTime);
        transform.position = rightHand.position + transform.rotation * gripOffset;
    }

    bool HandsOnGun(out Vector3 dir)
    {
        dir = root.forward;
        if (leftHand == null) return false;
        Vector3 toLeft = leftHand.position - rightHand.position;
        float gap = toLeft.magnitude;
        if (gap <= minHandGap || gap >= maxHandGap) return false;
        dir = toLeft / gap;
        return true;
    }

    void AimCorrect()
    {
        if (chest == null || follow == null || movement == null) return;
        float w = movement.AimWeight * aimCorrection;
        if (w <= 0.01f || !HandsOnGun(out Vector3 gunDir)) return;

        Vector3 wantDir = (follow.GetAimPoint() - rightHand.position).normalized;
        Quaternion delta = Quaternion.FromToRotation(gunDir, wantDir);
        delta = Quaternion.RotateTowards(Quaternion.identity, delta, maxCorrectionAngle);
        chest.rotation = Quaternion.Slerp(Quaternion.identity, delta, w) * chest.rotation;
    }
}
