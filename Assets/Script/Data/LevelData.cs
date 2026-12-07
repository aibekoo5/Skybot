using System.Collections.Generic;
using UnityEngine;

public enum LevelGoal { CollectCoins, DefeatAllEnemies, DefeatBoss }

[System.Serializable]
public class EnemySpawn
{
    public EnemyBase prefab;
    public Vector3 position;
    public float yaw;
    public Vector3[] patrolPoints;
}

[System.Serializable]
public class HazardWave
{
    public Hazard[] hazards;
    public Vector3 center;
    public Vector2 halfSize = new Vector2(8f, 8f);
    public float spawnHeight = 6f;
    [Min(0f)] public float firstDelay = 1f;
    [Min(0.05f)] public float interval = 2f;
}

[CreateAssetMenu(fileName = "Level_00", menuName = "Cloud Strike/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Level")]
    [Min(1)] public int levelNumber = 1;
    public string displayName = "Level";
    public string sceneName;
    public LevelGoal goal = LevelGoal.CollectCoins;
    [TextArea] public string goalText = "Collect every coin and reach the gate";
    [Min(0f)] public float timeLimit = 90f;

    [Header("Enemies")]
    public List<EnemySpawn> enemies = new List<EnemySpawn>();

    [Header("Falling hazards")]
    public List<HazardWave> hazardWaves = new List<HazardWave>();
}
