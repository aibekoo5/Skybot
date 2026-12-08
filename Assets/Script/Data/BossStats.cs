using UnityEngine;

[CreateAssetMenu(fileName = "BossStats", menuName = "Cloud Strike/Boss Stats")]
public class BossStats : ScriptableObject
{
    [Header("Health")]
    [Min(1)] public int maxHp = 10;
    [Min(0)] public int scoreValue = 1000;

    [Header("Attack loop")]
    [Min(0f)] public float startDelay = 2f;
    [Min(0f)] public float pause = 2f;

    [Header("Fireball fan")]
    [Min(1)] public int fanCount = 3;
    [Min(0f)] public float fanAngle = 40f;
    [Min(0f)] public float fireballSpeed = 8f;

    [Header("Rock rain")]
    [Min(0)] public int rockCount = 3;
    [Min(0f)] public float rockRadius = 3f;
    [Min(0f)] public float warningTime = 1f;
    [Min(0.1f)] public float rockLifeTime = 3f;

    [Header("Phase 2")]
    [Range(0f, 1f)] public float phase2AtHpFraction = 0.5f;
    [Range(0.1f, 1f)] public float phase2PauseMultiplier = 0.5f;
    [Min(0)] public int phase2ExtraFan = 2;
    [Min(0f)] public float phase2ExtraFanAngle = 30f;
    [Min(0)] public int phase2ExtraRocks = 2;
}
