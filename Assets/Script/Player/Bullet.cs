using UnityEngine;

public class Bullet : MonoBehaviour
{
    int damage;
    float lifeLeft;
    bool done;
    Rigidbody rb;

    public void Launch(Vector3 direction, float speed, int dmg, float lifeTime)
    {
        damage = dmg;
        lifeLeft = lifeTime;
        done = false;
        if (rb == null) rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = direction.normalized * speed;
    }

    void Update()
    {
        lifeLeft -= Time.deltaTime;
        if (lifeLeft <= 0f) Finish();
    }

    void OnTriggerEnter(Collider other)
    {
        if (done || HitBoss(other.gameObject)) return;

        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
        if (enemy != null)
        {
            Spark(other.ClosestPoint(transform.position), 1f);
            enemy.TakeHit(damage);
            Finish();
        }
        else if (!other.isTrigger && !other.CompareTag("Player") && other.GetComponentInParent<Movement>() == null)
        {
            Spark(other.ClosestPoint(transform.position), 0.6f);
            Finish();
        }
    }

    void OnCollisionEnter(Collision c)
    {
        if (!done) HitBoss(c.gameObject);
    }

    bool HitBoss(GameObject target)
    {
        Boss boss = target.GetComponentInParent<Boss>();
        if (boss == null) return false;
        Spark(transform.position, 1f);
        boss.TakeHit(damage);
        Finish();
        return true;
    }

    void Finish()
    {
        if (done) return;
        done = true;
        rb.linearVelocity = Vector3.zero;
        Pools.Despawn(this);
    }

    void Spark(Vector3 point, float scale) => Juice.Play(FxKind.Hit, point, -rb.linearVelocity, scale);
}
