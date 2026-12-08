using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public abstract class EnemyBase : MonoBehaviour
{
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
    const float FlashTime = 0.1f;

    [Header("Sight")]
    [SerializeField] protected Transform eye;
    [SerializeField] protected LayerMask sightBlockers = ~0;
    [SerializeField] protected float playerChestHeight = 1.2f;

    [Header("Patrol")]
    [SerializeField] protected Transform[] waypoints;

    [Header("Body")]
    [SerializeField] protected Animator anim;
    [SerializeField] protected Renderer[] bodyRenderers;
    [SerializeField] protected Color bodyTint = Color.white;
    [SerializeField] protected Color telegraphColor = new Color(1f, 0.15f, 0.1f);

    [Header("Sound")]
    [SerializeField] protected AudioClip telegraphClip;
    [SerializeField] protected AudioClip[] hitClips;
    [SerializeField] protected AudioClip deathClip;

    [Header("State label")]
    [SerializeField] protected TextMeshPro stateLabel;
    [SerializeField] protected bool showStateLabel = true;

    protected abstract EnemyStats BaseStats { get; }

    protected NavMeshAgent agent;
    protected Transform player;
    protected Health playerHealth;
    protected Rigidbody playerRb;
    protected Camera cam;
    protected AudioSource audioSource;
    protected float stateTime;

    int hp, wp;
    bool dead, tinted = true;
    float waitUntil, flashUntil, telegraphT = -1f;
    MaterialPropertyBlock mpb;
    Color[] baseColors;
    bool[] hasFlash;

    public bool IsDead => dead;
    public int ScoreValue => BaseStats != null ? BaseStats.scoreValue : 0;
    public event System.Action<EnemyBase> Died;

    protected float viewDistance => BaseStats.viewDistance;
    protected float viewAngle => BaseStats.viewAngle;
    protected bool Ready => !dead && player != null && (agent == null || agent.isOnNavMesh);
    protected Vector3 PlayerChest => player.position + Vector3.up * playerChestHeight;
    protected Vector3 EyePos => eye != null ? eye.position : transform.position + Vector3.up * 1.5f;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        mpb = new MaterialPropertyBlock();

        if (bodyRenderers == null || bodyRenderers.Length == 0)
        {
            bodyRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();
            if (bodyRenderers.Length == 0) bodyRenderers = GetComponentsInChildren<MeshRenderer>();
        }
        baseColors = new Color[bodyRenderers.Length];
        hasFlash = new bool[bodyRenderers.Length];
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            Material m = bodyRenderers[i].sharedMaterial;
            baseColors[i] = (m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white) * bodyTint;
            hasFlash[i] = m != null && m.HasProperty(FlashAmountId);
        }
    }

    protected virtual void Start()
    {
        if (BaseStats == null) { Debug.LogError($"{name}: stats asset is not assigned", this); enabled = false; return; }
        hp = BaseStats.maxHp;
        cam = Camera.main;

        Movement mv = FindAnyObjectByType<Movement>();
        if (mv != null)
        {
            player = mv.transform;
            playerHealth = mv.GetComponent<Health>();
            playerRb = mv.GetComponent<Rigidbody>();
        }
        if (stateLabel != null) stateLabel.gameObject.SetActive(showStateLabel);
    }

    protected virtual void LateUpdate()
    {
        if (stateLabel != null && showStateLabel && cam != null)
            stateLabel.transform.rotation = Quaternion.LookRotation(stateLabel.transform.position - cam.transform.position);

        if (Time.unscaledTime < flashUntil)
        {
            Tint(new Color(3f, 3f, 3f), (flashUntil - Time.unscaledTime) / FlashTime);
        }
        else if (telegraphT >= 0f)
        {
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(6f, 20f, telegraphT) * Mathf.PI);
            Tint(telegraphColor, Mathf.Lerp(0.35f, 1f, blink));
        }
        else if (tinted)
        {
            Tint(Color.black, 0f, false);
        }
        telegraphT = -1f;
    }

    public bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 toPlayer = PlayerChest - EyePos;
        float dist = toPlayer.magnitude;
        if (dist > viewDistance) return false;

        Vector3 flat = toPlayer; flat.y = 0f;
        if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;

        foreach (RaycastHit h in Physics.RaycastAll(EyePos, toPlayer / dist, dist, sightBlockers, QueryTriggerInteraction.Ignore))
        {
            if (h.transform.IsChildOf(transform) || h.transform.IsChildOf(player)) continue;
            if (h.collider.GetComponentInParent<EnemyBase>() != null) continue;
            return false;
        }
        return true;
    }

    protected bool IsOnScreen()
    {
        if (cam == null) return true;
        Vector3 v = cam.WorldToViewportPoint(transform.position + Vector3.up);
        return v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f;
    }

    protected float FlatDistanceToPlayer()
    {
        Vector3 d = player.position - transform.position; d.y = 0f;
        return d.magnitude;
    }

    protected void FacePlayer(float turnSpeed)
    {
        Vector3 d = player.position - transform.position; d.y = 0f;
        if (d.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), turnSpeed * Time.deltaTime);
    }

    protected void StopAgent()
    {
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    public void SetPatrolPoints(Transform[] points) => waypoints = points;

    protected void GoToWaypoint()
    {
        if (waypoints != null && waypoints.Length > 0 && waypoints[wp] != null)
            agent.SetDestination(waypoints[wp].position);
    }

    protected void PatrolStep(float waitTime)
    {
        if (waypoints == null || waypoints.Length == 0) { agent.isStopped = true; return; }
        if (agent.pathPending || agent.remainingDistance > 0.3f) return;
        if (waitUntil == 0f) waitUntil = Time.time + waitTime;
        if (Time.time < waitUntil) return;
        waitUntil = 0f;
        wp = (wp + 1) % waypoints.Length;
        GoToWaypoint();
    }

    protected void AnimSpeed()
    {
        if (anim != null && agent != null) anim.SetFloat("Speed", agent.velocity.magnitude);
    }

    protected void Telegraph(float t) => telegraphT = Mathf.Clamp01(t);

    protected void DrawLaser(LineRenderer laser, Vector3 from, Vector3 to, float t, float minWidth, float maxWidth)
    {
        if (laser == null) return;
        laser.SetPosition(0, from);
        laser.SetPosition(1, to);
        laser.startWidth = laser.endWidth = Mathf.Lerp(minWidth, maxWidth, t);
        laser.enabled = !(t > 0.6f && Mathf.Repeat(Time.time * 16f, 1f) < 0.5f);
    }

    protected void Fire(EnemyProjectile prefab, Transform muzzle, Vector3 dir, float speed, int damage)
    {
        if (prefab == null || muzzle == null) return;
        EnemyProjectile p = Pools.Spawn(prefab, muzzle.position, Quaternion.LookRotation(dir));
        p.Launch(dir * speed, damage, transform);
    }

    protected void HurtPlayer(int damage)
    {
        if (playerHealth != null) playerHealth.TakeDamage(damage);
    }

    protected void PlaySound(AudioClip clip, float volume = 1f, float pitchJitter = 0.08f)
    {
        if (audioSource == null || clip == null) return;
        audioSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        audioSource.PlayOneShot(clip, volume);
    }

    protected void PlayTelegraphSound() => PlaySound(telegraphClip, 1f, 0f);

    protected void ShowState(string s)
    {
        if (stateLabel != null && showStateLabel) stateLabel.text = Loc.T(s);
    }

    void Tint(Color c, float amount, bool on = true)
    {
        tinted = on;
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            if (bodyRenderers[i] == null) continue;
            bodyRenderers[i].GetPropertyBlock(mpb);
            if (hasFlash[i])
            {
                mpb.SetColor(BaseColorId, baseColors[i]);
                mpb.SetColor(FlashColorId, c);
                mpb.SetFloat(FlashAmountId, amount);
            }
            else
            {
                mpb.SetColor(BaseColorId, Color.Lerp(baseColors[i], c, amount));
                mpb.SetColor(EmissionId, c * amount * 1.5f);
            }
            bodyRenderers[i].SetPropertyBlock(mpb);
        }
    }

    public virtual void TakeHit(int damage)
    {
        if (dead) return;
        hp -= damage;
        if (Juice.Enabled) flashUntil = Time.unscaledTime + FlashTime;
        if (hp <= 0) { Die(); return; }
        if (hitClips != null && hitClips.Length > 0)
            AudioManager.PlayVaried(audioSource, hitClips[0], hitClips.Length > 1 ? hitClips[1] : null, 0.8f);
        OnHit();
    }

    protected virtual void OnHit() { }

    protected virtual void Die()
    {
        dead = true;
        StopAllCoroutines();
        if (agent != null && agent.enabled && agent.isOnNavMesh) StopAgent();
        ShowState("");
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (LineRenderer l in GetComponentsInChildren<LineRenderer>()) l.enabled = false;

        AudioManager.PlayAt(deathClip, transform.position + Vector3.up);
        Juice.Play(FxKind.Death, transform.position + Vector3.up);
        if (Juice.S != null) { Juice.Shake(Juice.S.shakeEnemyDeath); Juice.HitStop(Juice.S.hitStopEnemyDeath); }

        Died?.Invoke(this);
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        if (anim != null && HasParam("Die"))
        {
            anim.SetTrigger("Die");
            yield return new WaitForSeconds(2.5f);
        }
        Vector3 s = transform.localScale;
        for (float t = 0; t < 0.35f; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(s, Vector3.zero, t / 0.35f);
            yield return null;
        }
        Destroy(gameObject);
    }

    bool HasParam(string param)
    {
        if (anim.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter p in anim.parameters) if (p.name == param) return true;
        return false;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        if (BaseStats == null) return;
        Vector3 o = EyePos;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(o, o + Quaternion.Euler(0, -viewAngle * 0.5f, 0) * transform.forward * viewDistance);
        Gizmos.DrawLine(o, o + Quaternion.Euler(0, viewAngle * 0.5f, 0) * transform.forward * viewDistance);
        Gizmos.DrawWireSphere(transform.position, viewDistance);
    }
}
