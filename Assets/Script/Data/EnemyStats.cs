using UnityEngine;

public abstract class EnemyStats : ScriptableObject
{
    [Header("Health")]
    [Min(1)] public int maxHp = 3;

    [Header("Sight")]
    [Min(0f)] public float viewDistance = 14f;
    [Range(10f, 360f)] public float viewAngle = 120f;

    [Header("Attack")]
    [Min(0)] public int damage = 1;

    [Header("Score")]
    [Min(0)] public int scoreValue = 150;
}
