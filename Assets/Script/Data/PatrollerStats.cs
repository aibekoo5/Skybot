using UnityEngine;

[CreateAssetMenu(fileName = "PatrollerStats", menuName = "Cloud Strike/Enemy Stats/Patroller")]
public class PatrollerStats : ScriptableObject
{
    [Min(0f)] public float speed = 2.5f;
}
