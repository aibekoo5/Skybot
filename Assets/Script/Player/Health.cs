using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Health : MonoBehaviour
{
    [SerializeField] PlayerStats stats;
    [SerializeField] float fallLimitY = -10f;
    public int hp;
    public AudioClip hurtClip;
    public AudioClip healClip;

    public int MaxHp => stats.maxHp + bonusHearts;
    public int BonusHearts => bonusHearts;

    bool invincible, gameOver;
    int bonusHearts;
    Renderer[] renderers;
    AudioSource src;
    HUD hud;

    void Awake() => bonusHearts = SaveSystem.TakeBonusHearts();

    void Start()
    {
        hp = MaxHp;
        renderers = GetComponentsInChildren<Renderer>();
        src = GetComponent<AudioSource>();
        hud = FindAnyObjectByType<HUD>();
        UpdateHud();
    }

    void Update()
    {
        if (transform.position.y < fallLimitY) GameOver();
    }

    public void TakeDamage(int dmg)
    {
        if (invincible) return;

        hp = Mathf.Max(hp - dmg, 0);
        AudioManager.PlayVaried(src, hurtClip);
        Juice.Play(FxKind.Hurt, transform.position + Vector3.up * 1.1f);
        if (Juice.S != null) { Juice.Shake(Juice.S.shakePlayerHurt); Juice.HitStop(Juice.S.hitStopPlayerHurt); }
        UpdateHud();

        if (hp <= 0) GameOver();
        else StartCoroutine(Invincibility());
    }

    public void Heal(int amount)
    {
        hp = Mathf.Min(hp + amount, MaxHp);
        AudioManager.PlayVaried(src, healClip);
        Juice.Play(FxKind.Heal, transform.position + Vector3.up * 0.2f);
        UpdateHud();
    }

    void UpdateHud()
    {
        if (hud != null) hud.SetHearts(hp, MaxHp);
    }

    IEnumerator Invincibility()
    {
        invincible = true;
        int blinks = Mathf.CeilToInt(stats.invincibleTime / stats.blinkInterval);
        for (int i = 0; i < blinks; i++)
        {
            SetVisible(i % 2 == 1);
            yield return new WaitForSeconds(stats.blinkInterval);
        }
        SetVisible(true);
        invincible = false;
    }

    void SetVisible(bool v)
    {
        foreach (Renderer r in renderers)
            if (r != null) r.enabled = v;
    }

    void GameOver()
    {
        if (gameOver) return;
        gameOver = invincible = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayLose();
        GetComponent<Movement>().EndGame(Loc.T("You lose!"));
        StartCoroutine(ReloadAfter(1.6f));
    }

    IEnumerator ReloadAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
