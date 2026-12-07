using UnityEngine;

[CreateAssetMenu(fileName = "BrawlerStats", menuName = "Cloud Strike/Enemy Stats/Brawler")]
public class BrawlerStats : EnemyStats
{
    [Header("Chase")]
    [Min(0f)] public float runSpeed = 6.5f;
    [Min(0f)] public float walkSpeed = 1.5f;
    [Min(0f)] public float waypointWait = 1.5f;
    [Min(0f)] public float forgetTime = 3f;
    [Min(0f)] public float shoutCooldown = 5f;

    [Header("Punch")]
    [Min(0f)] public float attackRange = 1.7f;
    [Min(0f)] public float windUp = 0.6f;
    [Min(0f)] public float hitRange = 2f;
    [Range(0f, 360f)] public float hitAngle = 80f;
    [Min(0f)] public float hitHeight = 1.5f;
    [Min(0f)] public float knockback = 6f;
    [Min(0f)] public float knockUp = 2.5f;
    [Min(0f)] public float punchTime = 0.35f;
    [Min(0f)] public float recoverTime = 1.2f;
    [Min(0f)] public float recoverTurnSpeed = 120f;
}
