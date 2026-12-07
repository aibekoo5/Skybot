using UnityEngine;

[CreateAssetMenu(fileName = "ItemValues", menuName = "Cloud Strike/Item Values")]
public class ItemValues : ScriptableObject
{
    [Header("Hazards")]
    [Min(0.1f)] public float hazardLifeTime = 15f;
    [Min(0)] public int rockDamage = 1;
    [Min(0)] public int spikeDamage = 1;
    [Min(0)] public int enemyContactDamage = 1;

    [Header("Bomb")]
    [Min(0)] public int bombHitDamage = 2;
    [Min(0f)] public float bombFuse = 2f;
    [Min(0f)] public float bombBlastRadius = 0f;
    [Min(0)] public int bombBlastDamage = 2;

    [Header("Pickups")]
    [Min(0)] public int heartHeal = 1;

    [Header("Score")]
    [Min(0)] public int coinScore = 100;
    [Min(0)] public int levelClearScore = 500;
    [Min(0)] public int timeBonusPerSecond = 10;
}
