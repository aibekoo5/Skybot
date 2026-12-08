using UnityEngine;

[CreateAssetMenu(fileName = "PlayerStats", menuName = "Cloud Strike/Player Stats")]
public class PlayerStats : ScriptableObject
{
    [Header("Movement")]
    [Min(0f)] public float moveSpeed = 6f;
    [Min(0f)] public float turnSpeed = 6f;
    [Min(0f)] public float jumpImpulse = 5f;
    [Range(0f, 1f)] public float airControl = 0.4f;
    [Min(0f)] public float acceleration = 30f;
    [Range(0f, 1f)] public float shootMoveMultiplier = 0.2f;
    [Min(0f)] public float jumpCooldown = 0.25f;
    [Min(0f)] public float aimHoldTime = 0.6f;

    [Header("Health")]
    [Min(1)] public int maxHp = 3;
    [Min(0f)] public float invincibleTime = 2f;
    [Min(0.02f)] public float blinkInterval = 0.2f;

    [Header("Shooting")]
    [Min(0f)] public float fireCooldown = 0.3f;
    [Min(0f)] public float bulletSpeed = 12f;
    [Min(1)] public int bulletDamage = 1;
    [Min(0.1f)] public float bulletLifeTime = 3f;
}
