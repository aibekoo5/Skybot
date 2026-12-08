using UnityEngine;

public class BombHazard : Hazard
{
    public GameObject explosionPrefab;
    public AudioClip explodeClip;

    bool armed;

    protected override void OnCollisionEnter(Collision c)
    {
        if (c.gameObject.CompareTag("Player"))
        {
            base.OnCollisionEnter(c);
            PlayFx();
        }
        else if (!armed)
        {
            armed = true;
            Invoke(nameof(Explode), items.bombFuse);
        }
    }

    protected override void OnHitPlayer(Health player) => player.TakeDamage(items.bombHitDamage);

    void Explode()
    {
        if (items.bombBlastRadius > 0f)
        {
            foreach (Collider col in Physics.OverlapSphere(transform.position, items.bombBlastRadius))
            {
                Health h = col.CompareTag("Player") ? col.GetComponentInParent<Health>() : null;
                if (h != null) { h.TakeDamage(items.bombBlastDamage); break; }
            }
        }
        PlayFx();
        Destroy(gameObject);
    }

    void PlayFx()
    {
        if (explosionPrefab != null) Destroy(Instantiate(explosionPrefab, transform.position, Quaternion.identity), 3f);
        AudioManager.PlayAt(explodeClip, transform.position);
    }
}
