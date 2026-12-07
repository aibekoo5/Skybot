using UnityEngine;

public class Brawler : EnemyBase
{
    public enum State { Idle, Chase, WindUp, Punch, Recover }

    [SerializeField] BrawlerStats stats;
    [SerializeField] AudioClip shoutClip;

    public State Current { get; private set; }
    protected override EnemyStats BaseStats => stats;

    float lastSeen, nextShout;
    Vector3 lockedDir;
    bool hitDone;

    protected override void Start()
    {
        base.Start();
        Enter(State.Idle);
    }

    void Update()
    {
        if (!Ready) return;
        stateTime += Time.deltaTime;
        AnimSpeed();
        bool sees = CanSeePlayer();
        if (sees) lastSeen = Time.time;

        switch (Current)
        {
            case State.Idle:
                if (sees) Enter(State.Chase);
                else PatrolStep(stats.waypointWait);
                break;

            case State.Chase:
                agent.SetDestination(player.position);
                if (!sees && Time.time - lastSeen > stats.forgetTime) Enter(State.Idle);
                else if (FlatDistanceToPlayer() <= stats.attackRange && IsOnScreen()) Enter(State.WindUp);
                break;

            case State.WindUp:
                Telegraph(stateTime / stats.windUp);
                if (stateTime >= stats.windUp) Enter(State.Punch);
                break;

            case State.Punch:
                if (!hitDone && stateTime >= stats.punchTime * 0.4f) { hitDone = true; TryHit(); }
                if (stateTime >= stats.punchTime) Enter(State.Recover);
                break;

            case State.Recover:
                FacePlayer(stats.recoverTurnSpeed);
                if (stateTime >= stats.recoverTime) Enter(sees ? State.Chase : State.Idle);
                break;
        }
    }

    void Enter(State s)
    {
        State prev = Current;
        Current = s;
        stateTime = 0f;
        ShowState(s.ToString());
        if (anim != null) anim.SetBool("Punching", s == State.WindUp || s == State.Punch);

        switch (s)
        {
            case State.Idle:
            case State.Chase:
                agent.isStopped = false;
                agent.updateRotation = true;
                agent.speed = s == State.Chase ? stats.runSpeed : stats.walkSpeed;
                if (s == State.Idle) GoToWaypoint();
                if (s == State.Chase && prev == State.Idle && Time.time >= nextShout)
                {
                    PlaySound(shoutClip, 1f, 0.1f);
                    nextShout = Time.time + stats.shoutCooldown;
                }
                break;

            case State.WindUp:
                StopAgent();
                agent.updateRotation = false;
                lockedDir = player.position - transform.position;
                lockedDir.y = 0f;
                lockedDir = lockedDir.sqrMagnitude > 0.001f ? lockedDir.normalized : transform.forward;
                transform.rotation = Quaternion.LookRotation(lockedDir);
                PlayTelegraphSound();
                break;

            case State.Punch:
                hitDone = false;
                break;

            case State.Recover:
                agent.isStopped = true;
                agent.updateRotation = false;
                break;
        }
    }

    void TryHit()
    {
        Vector3 d = player.position - transform.position;
        float dy = Mathf.Abs(d.y);
        d.y = 0f;
        bool inReach = d.magnitude <= stats.hitRange && dy < stats.hitHeight && Vector3.Angle(lockedDir, d) <= stats.hitAngle * 0.5f;
        if (!inReach) return;

        HurtPlayer(stats.damage);
        if (playerRb != null) playerRb.linearVelocity = lockedDir * stats.knockback + Vector3.up * stats.knockUp;
    }

    protected override void OnHit()
    {
        if (Current != State.Idle) return;
        lastSeen = Time.time;
        FacePlayer(720f);
        Enter(State.Chase);
    }
}
