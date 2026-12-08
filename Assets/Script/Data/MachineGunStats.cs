using UnityEngine;

[CreateAssetMenu(fileName = "MachineGunStats", menuName = "Cloud Strike/Enemy Stats/Machine Gun")]
public class MachineGunStats : EnemyStats
{
    [Header("Scan")]
    [Min(0f)] public float scanAngle = 90f;
    [Min(0f)] public float scanSpeed = 0.6f;
    [Min(0f)] public float scanTurnSpeed = 60f;
    [Min(0f)] public float trackTurnSpeed = 160f;

    [Header("Fire")]
    [Min(0f)] public float spinUpTime = 0.7f;
    [Min(1)] public int burstCount = 8;
    [Min(0.01f)] public float burstInterval = 0.11f;
    [Min(0f)] public float burstTurnSpeed = 40f;
    [Min(0f)] public float spread = 2.5f;
    [Min(0f)] public float projectileSpeed = 15f;
    [Min(0f)] public float overheatTime = 2f;
}
