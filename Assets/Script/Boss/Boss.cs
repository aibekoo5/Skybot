using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Boss : MonoBehaviour
{
    [SerializeField] BossStats stats;
    public Slider hpBar;

    [Header("Attack")]
    public Transform player;
    public BossProjectile fireballPrefab;
    public Hazard rockPrefab;
    public GameObject warningPrefab;
    public LayerMask groundMask;

    [Header("Sound")]
    public AudioClip shootClip;
    public AudioClip hitClip;
    public AudioClip deathClip;

    int hp, fanCount, rockCount;
    float pause, fanAngle;
    bool phase2, dead;
    HitFlash flash;
    AudioSource src;

    void Start()
    {
        hp = stats.maxHp;
        pause = stats.pause;
        fanCount = stats.fanCount;
        fanAngle = stats.fanAngle;
        rockCount = stats.rockCount;
        src = GetComponent<AudioSource>();
        flash = GetComponent<HitFlash>();
        if (hpBar != null) { hpBar.maxValue = stats.maxHp; hpBar.value = hp; }
        StartCoroutine(AttackLoop());
    }

    void Update()
    {
        if (dead || player == null) return;
        Vector3 look = player.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
    }

    IEnumerator AttackLoop()
    {
        yield return new WaitForSeconds(stats.startDelay);
        while (!dead)
        {
            FireFan();
            yield return new WaitForSeconds(pause);
            yield return RockRain();
            yield return new WaitForSeconds(pause);
        }
    }

    void FireFan()
    {
        if (fireballPrefab == null) return;
        for (int i = 0; i < fanCount; i++)
        {
            float t = fanCount > 1 ? (float)i / (fanCount - 1) : 0.5f;
            Vector3 dir = Quaternion.Euler(0f, Mathf.Lerp(-fanAngle / 2f, fanAngle / 2f, t), 0f) * transform.forward;
            Vector3 pos = transform.position + dir * 2.5f;
            pos.y = player.position.y + 0.5f;
            Instantiate(fireballPrefab, pos, Quaternion.LookRotation(dir)).Launch(dir, stats.fireballSpeed);
        }
        if (src != null && shootClip != null) src.PlayOneShot(shootClip);
    }

    IEnumerator RockRain()
    {
        if (rockPrefab == null || player == null) yield break;

        Vector3[] points = new Vector3[rockCount];
        GameObject[] warnings = new GameObject[rockCount];
        float r = stats.rockRadius;
        for (int i = 0; i < rockCount; i++)
        {
            Vector3 p = player.position + new Vector3(Random.Range(-r, r), 5f, Random.Range(-r, r));
            if (!Physics.Raycast(p, Vector3.down, out RaycastHit hit, 20f, groundMask)) continue;
            points[i] = hit.point;
            if (warningPrefab != null) warnings[i] = Instantiate(warningPrefab, hit.point + Vector3.up * 0.02f, Quaternion.identity);
        }

        yield return new WaitForSeconds(stats.warningTime);

        for (int i = 0; i < rockCount; i++)
        {
            if (warnings[i] == null) continue;
            Destroy(warnings[i]);
            Instantiate(rockPrefab, points[i] + Vector3.up * 8f, Quaternion.identity).lifeTimeOverride = stats.rockLifeTime;
        }
    }

    public void TakeHit(int dmg)
    {
        if (dead) return;

        hp = Mathf.Max(hp - dmg, 0);
        if (hpBar != null) hpBar.value = hp;
        AudioManager.PlayVaried(src, hitClip);
        if (flash != null) flash.Flash();
        if (Juice.S != null) Juice.Shake(Juice.S.shakeBossHit);

        if (!phase2 && hp <= stats.maxHp * stats.phase2AtHpFraction)
        {
            phase2 = true;
            pause *= stats.phase2PauseMultiplier;
            fanCount += stats.phase2ExtraFan;
            fanAngle += stats.phase2ExtraFanAngle;
            rockCount += stats.phase2ExtraRocks;
        }

        if (hp <= 0) Die();
    }

    void Die()
    {
        dead = true;
        StopAllCoroutines();
        AudioManager.PlayAt(deathClip, transform.position);
        Juice.Play(FxKind.Death, transform.position + Vector3.up * 1.5f, 2f);
        if (Juice.S != null) { Juice.Shake(Juice.S.shakeBossDeath); Juice.HitStop(Juice.S.hitStopBossDeath); }

        if (LevelRunner.Current == null) { SceneManager.LoadScene("Win"); return; }
        LevelRunner.Current.AddScore(stats.scoreValue);
        LevelRunner.Current.Complete();
    }
}
