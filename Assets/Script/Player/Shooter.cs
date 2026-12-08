using UnityEngine;

public class Shooter : MonoBehaviour
{
    public Bullet bulletPrefab;
    [SerializeField] PlayerStats stats;
    public Transform muzzle;
    public float muzzleDistance = 1f;
    public float muzzleHeight = 0.5f;
    public AudioClip shootClip;

    float nextShot;
    AudioSource src;

    public const int PrewarmBullets = 24;

    void Start()
    {
        src = GetComponent<AudioSource>();
        Pools.Prewarm(bulletPrefab, PrewarmBullets);
    }

    public void Shoot(Vector3 dir)
    {
        if (Time.time < nextShot) return;
        nextShot = Time.time + stats.fireCooldown;

        Vector3 pos = muzzle != null ? muzzle.position : transform.position + dir * muzzleDistance + Vector3.up * muzzleHeight;
        Bullet b = Pools.Spawn(bulletPrefab, pos, Quaternion.LookRotation(dir));
        b.Launch(dir, stats.bulletSpeed, stats.bulletDamage, stats.bulletLifeTime);

        Juice.Play(FxKind.Muzzle, pos, dir);
        AudioManager.PlayVaried(src, shootClip, null, 0.8f);
    }
}
