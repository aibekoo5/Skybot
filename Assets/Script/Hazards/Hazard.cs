using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] protected ItemValues items;
    [HideInInspector] public float lifeTimeOverride = -1f;

    protected virtual void Start()
    {
        Destroy(gameObject, lifeTimeOverride > 0f ? lifeTimeOverride : items.hazardLifeTime);
    }

    protected virtual void OnCollisionEnter(Collision c)
    {
        if (!c.gameObject.CompareTag("Player")) return;
        Health h = c.gameObject.GetComponentInParent<Health>();
        if (h != null) OnHitPlayer(h);
        Destroy(gameObject);
    }

    protected virtual void OnHitPlayer(Health player) => player.TakeDamage(items.rockDamage);
}
