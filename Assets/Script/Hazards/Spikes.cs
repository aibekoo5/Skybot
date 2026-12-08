using UnityEngine;

public class Spikes : Hazard
{
    protected override void Start() { }

    protected override void OnCollisionEnter(Collision c)
    {
        if (!c.gameObject.CompareTag("Player")) return;
        Health h = c.gameObject.GetComponentInParent<Health>();
        if (h != null) OnHitPlayer(h);
    }

    void OnCollisionStay(Collision c) => OnCollisionEnter(c);

    protected override void OnHitPlayer(Health player) => player.TakeDamage(items.spikeDamage);
}
