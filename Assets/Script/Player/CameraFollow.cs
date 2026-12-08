using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Position")]
    public float followDistance = 3.3f;
    public float pivotHeight = 1.5f;
    public float defaultPitch = 8f;
    public Vector3 shoulderOffset = new Vector3(0.6f, 0.25f, 0f);
    public float minPitch = -10f;
    public float maxPitch = 60f;
    public float smooth = 12f;

    [Header("Look")]
    public float mouseSensitivity = 0.15f;
    public float touchSensitivity = 0.2f;
    public bool invertY = false;

    [Header("Walls")]
    public float collisionRadius = 0.25f;
    public LayerMask collisionMask = ~0;

    [Header("Aim")]
    public float aimDistance = 100f;

    float yaw, pitch, currentDist;
    Vector3 smoothPivot;
    int lookFinger = -1;
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    PointerEventData pointerData;

    public Vector3 FlatForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

    public Vector3 GetAimPoint() => GetAimPoint(out _);

    public Vector3 GetAimPoint(out Collider hitCollider)
    {
        hitCollider = null;
        Ray ray = new Ray(transform.position, transform.forward);
        float skip = Vector3.Dot(target.position + Vector3.up * pivotHeight - transform.position, transform.forward);
        Vector3 point = ray.GetPoint(aimDistance);
        float best = aimDistance;

        foreach (RaycastHit h in Physics.RaycastAll(ray, aimDistance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            if (h.transform.IsChildOf(target) || h.distance < skip || h.distance >= best) continue;
            best = h.distance;
            point = h.point;
            hitCollider = h.collider;
        }
        return point;
    }

    void OnEnable() => EnhancedTouchSupport.Enable();

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
        SetCursorLocked(false);
    }

    void Start()
    {
        yaw = target != null ? target.eulerAngles.y : transform.eulerAngles.y;
        pitch = defaultPitch;
        currentDist = followDistance;
        if (target != null) smoothPivot = target.position + Vector3.up * pivotHeight;
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool paused = Time.timeScale == 0f;
        bool useMouse = Mouse.current != null && !Application.isMobilePlatform;
        if (useMouse) SetCursorLocked(!paused);
        if (!paused)
        {
            ReadTouch();
            if (useMouse && lookFinger == -1) ReadMouse();
        }

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        smoothPivot = Vector3.Lerp(smoothPivot, target.position + Vector3.up * pivotHeight, smooth * Time.deltaTime);

        Vector3 offset = rot * (shoulderOffset + Vector3.back * followDistance);
        float full = offset.magnitude;
        Vector3 dirOut = offset / full;

        float dist = full;
        foreach (RaycastHit h in Physics.SphereCastAll(smoothPivot, collisionRadius, dirOut, full, collisionMask, QueryTriggerInteraction.Ignore))
            if (!h.transform.IsChildOf(target)) dist = Mathf.Min(dist, Mathf.Max(h.distance, 0.5f));
        currentDist = dist < currentDist ? dist : Mathf.Lerp(currentDist, dist, 5f * Time.deltaTime);

        transform.position = smoothPivot + dirOut * currentDist + rot * Juice.ShakeOffset;
        transform.rotation = rot * Quaternion.Euler(0f, 0f, Juice.ShakeRoll);
    }

    void ReadMouse()
    {
        Vector2 d = Mouse.current.delta.ReadValue();
        Turn(d * mouseSensitivity);
    }

    void ReadTouch()
    {
        bool fingerAlive = false;
        foreach (Touch t in Touch.activeTouches)
        {
            int id = t.finger.index;
            if (t.began && lookFinger == -1 && !IsOverUI(t.screenPosition)) lookFinger = id;
            if (id != lookFinger) continue;
            if (t.ended) { lookFinger = -1; continue; }
            fingerAlive = true;
            Turn(t.delta * touchSensitivity);
        }
        if (!fingerAlive) lookFinger = -1;
    }

    void Turn(Vector2 d)
    {
        yaw += d.x;
        pitch += invertY ? d.y : -d.y;
    }

    bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        if (pointerData == null) pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = screenPos;
        uiHits.Clear();
        EventSystem.current.RaycastAll(pointerData, uiHits);
        return uiHits.Count > 0;
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
