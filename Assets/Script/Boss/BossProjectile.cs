using UnityEngine;

public class BossProjectile : Hazard
{
    public void Launch(Vector3 direction, float speed)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = direction.normalized * speed;
    }

    protected override void OnCollisionEnter(Collision c)
    {
        base.OnCollisionEnter(c);
        Destroy(gameObject);
    }
}
