using UnityEngine;

public class MachineGunTurret : EnemyBase
{
    public enum State { Scan, SpinUp, Burst, Overheat }

    const float MaxSpin = 1440f;

    [SerializeField] MachineGunStats stats;
    [SerializeField] Transform yawPivot;
    [SerializeField] Transform barrels;
    [SerializeField] Transform muzzle;
    [SerializeField] LineRenderer laser;
    [SerializeField] Renderer barrelRenderer;
    [SerializeField] EnemyProjectile projectilePrefab;
    [SerializeField] AudioClip shotClip;

    public State Current { get; private set; }
    protected override EnemyStats BaseStats => stats;

    float spin, nextShot;
    int shotsLeft;
    MaterialPropertyBlock heatBlock;

    Vector3 Forward => yawPivot != null ? yawPivot.forward : transform.forward;

    protected override void Start()
    {
        base.Start();
        heatBlock = new MaterialPropertyBlock();
        Enter(State.Scan);
    }

    void Update()
    {
        if (!Ready) return;
        stateTime += Time.deltaTime;
        bool sees = CanSeePlayer();

        switch (Current)
        {
            case State.Scan:
                float yaw = Mathf.Sin(Time.time * stats.scanSpeed) * stats.scanAngle * 0.5f;
                TurnHead(transform.eulerAngles.y + yaw, stats.scanTurnSpeed);
                spin = Mathf.MoveTowards(spin, 0f, 600f * Time.deltaTime);
                if (sees && IsOnScreen()) Enter(State.SpinUp);
                break;

            case State.SpinUp:
                if (!sees) { Enter(State.Scan); break; }
                float t = stateTime / stats.spinUpTime;
                AimHead(stats.trackTurnSpeed);
                spin = Mathf.Lerp(0f, MaxSpin, t);
                Telegraph(t);
                UpdateLaser(t);
                if (stateTime >= stats.spinUpTime) Enter(State.Burst);
                break;

            case State.Burst:
                AimHead(stats.burstTurnSpeed);
                spin = MaxSpin;
                if (Time.time >= nextShot)
                {
                    Shoot();
                    nextShot = Time.time + stats.burstInterval;
                    if (--shotsLeft <= 0) Enter(State.Overheat);
                }
                break;

            case State.Overheat:
                spin = Mathf.MoveTowards(spin, 0f, 900f * Time.deltaTime);
                Heat(1f - stateTime / stats.overheatTime);
                if (stateTime >= stats.overheatTime) Enter(sees && IsOnScreen() ? State.SpinUp : State.Scan);
                break;
        }

        if (barrels != null) barrels.Rotate(0f, 0f, spin * Time.deltaTime, Space.Self);
    }

    void Enter(State s)
    {
        Current = s;
        stateTime = 0f;
        ShowState(s.ToString());
        if (laser != null) laser.enabled = s == State.SpinUp;
        if (s == State.SpinUp) PlayTelegraphSound();
        if (s == State.Burst) { shotsLeft = stats.burstCount; nextShot = Time.time; }
        if (s == State.Scan) Heat(0f);
    }

    void TurnHead(float targetYaw, float speed)
    {
        if (yawPivot == null) return;
        float rel = Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, targetYaw), -viewAngle * 0.5f, viewAngle * 0.5f);
        Quaternion target = Quaternion.Euler(0f, transform.eulerAngles.y + rel, 0f);
        yawPivot.rotation = Quaternion.RotateTowards(yawPivot.rotation, target, speed * Time.deltaTime);
    }

    void AimHead(float speed)
    {
        Vector3 d = player.position - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.001f) TurnHead(Quaternion.LookRotation(d).eulerAngles.y, speed);
    }

    Vector3 GunDirection()
    {
        Vector3 dir = Forward;
        dir.y = (PlayerChest - muzzle.position).normalized.y;
        return dir.normalized;
    }

    void UpdateLaser(float t)
    {
        if (laser == null || muzzle == null) return;
        Vector3 dir = GunDirection();
        float len = viewDistance;
        if (Physics.Raycast(muzzle.position, dir, out RaycastHit h, len, sightBlockers, QueryTriggerInteraction.Ignore)) len = h.distance;
        DrawLaser(laser, muzzle.position, muzzle.position + dir * len, t, 0.02f, 0.06f);
    }

    void Shoot()
    {
        PlaySound(shotClip, 0.8f, 0.12f);
        if (muzzle == null) return;
        Quaternion spread = Quaternion.Euler(Random.Range(-stats.spread, stats.spread), Random.Range(-stats.spread, stats.spread), 0f);
        Fire(projectilePrefab, muzzle, spread * GunDirection(), stats.projectileSpeed, stats.damage);
    }

    void Heat(float k)
    {
        if (barrelRenderer == null) return;
        barrelRenderer.GetPropertyBlock(heatBlock);
        heatBlock.SetColor("_EmissionColor", new Color(2.5f, 0.6f, 0.1f) * Mathf.Clamp01(k));
        barrelRenderer.SetPropertyBlock(heatBlock);
    }
}
