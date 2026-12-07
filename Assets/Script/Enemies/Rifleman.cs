using UnityEngine;

public class Rifleman : EnemyBase
{
    public enum State { Patrol, Chase, Search, Aim, Fire, Cooldown }

    [SerializeField] RiflemanStats stats;
    [SerializeField] Transform muzzle;
    [SerializeField] LineRenderer laser;
    [SerializeField] EnemyProjectile projectilePrefab;
    [SerializeField] AudioClip shotClip;

    public State Current { get; private set; }
    protected override EnemyStats BaseStats => stats;

    Vector3 lastKnown, aimPoint;

    protected override void Start()
    {
        base.Start();
        Enter(State.Patrol);
    }

    void Update()
    {
        if (!Ready) return;
        stateTime += Time.deltaTime;
        AnimSpeed();
        bool sees = CanSeePlayer();
        if (sees) lastKnown = player.position;
        bool canShoot = sees && FlatDistanceToPlayer() <= stats.fireRange && IsOnScreen();

        switch (Current)
        {
            case State.Patrol:
                if (sees) Enter(State.Chase);
                else PatrolStep(stats.waypointWait);
                break;

            case State.Chase:
                agent.SetDestination(lastKnown);
                if (canShoot) Enter(State.Aim);
                else if (!sees && !agent.pathPending && agent.remainingDistance < 0.6f) Enter(State.Search);
                break;

            case State.Search:
                if (sees) { Enter(State.Chase); break; }
                transform.Rotate(0f, stats.searchTurnSpeed * Time.deltaTime, 0f);
                if (stateTime > stats.searchTime) Enter(State.Patrol);
                break;

            case State.Aim:
                if (!sees) { Enter(State.Chase); break; }
                FacePlayer(stats.aimTurnSpeed);
                aimPoint = PlayerChest;
                float t = stateTime / stats.aimTime;
                Telegraph(t);
                if (muzzle != null) DrawLaser(laser, muzzle.position, aimPoint, t, 0.015f, 0.05f);
                if (stateTime >= stats.aimTime) Enter(State.Fire);
                break;

            case State.Fire:
                Shoot();
                Enter(State.Cooldown);
                break;

            case State.Cooldown:
                if (sees) FacePlayer(stats.aimTurnSpeed * 0.5f);
                if (stateTime >= stats.cooldown) Enter(canShoot ? State.Aim : State.Chase);
                break;
        }
    }

    void Enter(State s)
    {
        Current = s;
        stateTime = 0f;
        ShowState(s.ToString());

        bool aiming = s == State.Aim || s == State.Fire || s == State.Cooldown;
        bool standing = aiming || s == State.Search;
        if (laser != null) laser.enabled = s == State.Aim;
        if (anim != null) anim.SetBool("Aiming", aiming);
        agent.updateRotation = !standing;

        if (standing) StopAgent();
        else
        {
            agent.isStopped = false;
            agent.speed = s == State.Chase ? stats.chaseSpeed : stats.patrolSpeed;
        }

        if (s == State.Patrol) GoToWaypoint();
        if (s == State.Aim) PlayTelegraphSound();
    }

    void Shoot()
    {
        if (anim != null) anim.SetTrigger("Fire");
        PlaySound(shotClip);
        if (muzzle != null) Fire(projectilePrefab, muzzle, (aimPoint - muzzle.position).normalized, stats.projectileSpeed, stats.damage);
    }

    protected override void OnHit()
    {
        lastKnown = player.position;
        if (Current == State.Patrol || Current == State.Search)
        {
            FacePlayer(720f);
            Enter(State.Chase);
        }
    }
}
