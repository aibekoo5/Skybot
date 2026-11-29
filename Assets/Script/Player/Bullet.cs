using UnityEngine;


// Ойыншының оғы. Жылдамдық, зақым, өмір уақыты — Shooter береді (PlayerStats asset-тен).
public class Bullet : MonoBehaviour
{
    int damage;

    public void Launch(Vector3 direction, float speed, int dmg, float lifeTime)
    {
        damage = dmg;
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = direction.normalized * speed;
        Destroy(gameObject, lifeTime);
    }

    // оқтың collider-і Is Trigger — сондықтан OnTriggerEnter
    void OnTriggerEnter(Collider other)
    {
        if (HitBoss(other.gameObject)) return;

        // жау (Patroller / Shooter / Charger)
        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
        if (enemy != null)
        {
            Spark(other);
            enemy.TakeHit(damage);
            Destroy(gameObject);
            return;
        }

        // қабырға/жер: оқ өтіп кетпейді (ойыншының өзі мен триггерлер — монета, шығыс — есепке алынбайды)
        if (!other.isTrigger && !other.CompareTag("Player") && other.GetComponentInParent<Movement>() == null)
        {
            Spark(other, 0.6f);
            Destroy(gameObject);
        }
    }

    // week 13: тиген жерде ұшқын. Нүкте — collider-дің оққа ең жақын нүктесі, бағыты — оқ келген жаққа
    void Spark(Collider other, float scale = 1f)
    {
        Vector3 p = other.ClosestPoint(transform.position);
        Vector3 back = -GetComponent<Rigidbody>().linearVelocity;
        Juice.Play(FxKind.Hit, p, back, scale);
    }

    void OnCollisionEnter(Collision c)
    {
        HitBoss(c.gameObject);
    }

    // бастыққа тисе — оның HP-ы азаяды, оқ жоғалады
    bool HitBoss(GameObject target)
    {
        Boss boss = target.GetComponentInParent<Boss>();
        if (boss == null) return false;
        Juice.Play(FxKind.Hit, transform.position, -GetComponent<Rigidbody>().linearVelocity);
        boss.TakeHit(damage);
        Destroy(gameObject);
        return true;
    }
}
