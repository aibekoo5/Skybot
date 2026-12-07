using UnityEngine;

public class Bullet : MonoBehaviour
{
    int damage;
    Rigidbody rb;

    public void Launch(Vector3 direction, float speed, int dmg, float lifeTime)
    {
        damage = dmg;
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (HitBoss(other.gameObject)) return;

        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
        if (enemy != null)
        {
            Spark(other.ClosestPoint(transform.position), 1f);
            enemy.TakeHit(damage);
            Destroy(gameObject);
        }
        else if (!other.isTrigger && !other.CompareTag("Player") && other.GetComponentInParent<Movement>() == null)
        {
            Spark(other.ClosestPoint(transform.position), 0.6f);
            Destroy(gameObject);
        }
    }

    void OnCollisionEnter(Collision c) => HitBoss(c.gameObject);

    bool HitBoss(GameObject target)
    {
        Boss boss = target.GetComponentInParent<Boss>();
        if (boss == null) return false;
        Spark(transform.position, 1f);
        boss.TakeHit(damage);
        Destroy(gameObject);
        return true;
    }

    void Spark(Vector3 point, float scale) => Juice.Play(FxKind.Hit, point, -rb.linearVelocity, scale);
}
