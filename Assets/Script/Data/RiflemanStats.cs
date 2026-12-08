using UnityEngine;

[CreateAssetMenu(fileName = "RiflemanStats", menuName = "Cloud Strike/Enemy Stats/Rifleman")]
public class RiflemanStats : EnemyStats
{
    [Header("Patrol")]
    [Min(0f)] public float patrolSpeed = 1.6f;
    [Min(0f)] public float waypointWait = 1.5f;

    [Header("Chase / Search")]
    [Min(0f)] public float chaseSpeed = 2.8f;
    [Min(0f)] public float searchTime = 4f;
    [Min(0f)] public float searchTurnSpeed = 90f;

    [Header("Aim / Fire")]
    [Min(0f)] public float fireRange = 11f;
    [Min(0f)] public float aimTime = 0.6f;
    [Min(0f)] public float aimTurnSpeed = 200f;
    [Min(0f)] public float projectileSpeed = 10f;
    [Min(0f)] public float cooldown = 1.4f;
}
