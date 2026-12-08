using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] float radius = 0.08f;
    [SerializeField] float lifeTime = 4f;

    Vector3 velocity;
    int damage;
    Transform owner;
    float lifeLeft;

    static readonly RaycastHit[] Hits = new RaycastHit[8];

    public void Launch(Vector3 vel, int dmg, Transform shooter)
    {
        velocity = vel;
        damage = dmg;
        owner = shooter;
        lifeLeft = lifeTime;
    }

    void Update()
    {
        lifeLeft -= Time.deltaTime;
        if (lifeLeft <= 0f) { Pools.Despawn(this); return; }
        float step = velocity.magnitude * Time.deltaTime;
        if (step <= 0f) return;
        Vector3 dir = velocity.normalized;

        int n = Physics.SphereCastNonAlloc(transform.position, radius, dir, Hits, step, ~0, QueryTriggerInteraction.Ignore);
        int best = -1;
        for (int i = 0; i < n; i++)
        {
            if (owner != null && Hits[i].transform.IsChildOf(owner)) continue;
            if (best < 0 || Hits[i].distance < Hits[best].distance) best = i;
        }
        if (best >= 0)
        {
            Health hp = Hits[best].collider.GetComponentInParent<Health>();
            if (hp != null) hp.TakeDamage(damage);
            Pools.Despawn(this);
            return;
        }
        transform.position += dir * step;
    }
}
