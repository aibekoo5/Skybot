using UnityEngine;

public class Patrol : MonoBehaviour
{
    public Vector3 offset = new Vector3(4f, 0f, 0f);
    [SerializeField] PatrollerStats stats;

    Vector3 pointA, pointB, target;

    void Start()
    {
        pointA = transform.position;
        pointB = pointA + offset;
        target = pointB;
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, target, stats.speed * Time.deltaTime);

        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);

        if (Vector3.Distance(transform.position, target) < 0.05f) target = target == pointA ? pointB : pointA;
    }
}
