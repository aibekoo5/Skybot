using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class Movement : MonoBehaviour
{
    [SerializeField] PlayerStats stats;
    [SerializeField] ItemValues items;

    [Header("Ground check")]
    public Transform feet;
    public float groundRadius = 0.2f;
    public LayerMask groundMask;

    [Header("Links")]
    public Animator anim;
    public Animator gateAnimator;
    public TextMeshProUGUI coinText;
    public TextMeshProUGUI winText;
    public TextMeshProUGUI timerText;
    public float messageTime = 2f;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip coinSound;
    public AudioClip coinSound2;
    public AudioClip jumpSound;
    public AudioClip jumpSound2;
    public AudioClip winSound;

    Rigidbody rb;
    Transform cam;
    CameraFollow camFollow;
    Shooter shooter;
    Health health;
    Coroutine messageRoutine;

    Vector2 move;
    int coinsCollected, totalCoins, aimLayer = -1;
    bool grounded, gameOver, fireRequested, shootPending;
    float nextJumpTime, aimUntil, aimWeight, fallSpeed;

    public float AimWeight => aimWeight;
    bool Shooting => Time.time < aimUntil;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        shooter = GetComponent<Shooter>();
        health = GetComponent<Health>();
        if (winText != null) winText.text = "";
    }

    void Start()
    {
        cam = Camera.main.transform;
        camFollow = cam.GetComponent<CameraFollow>();
        aimLayer = anim.GetLayerIndex("AimLocomotion");
        totalCoins = GameObject.FindGameObjectsWithTag("Coin").Length;
        ShowCoins();
    }

    public void OnMove(InputValue value) => move = value.Get<Vector2>();

    public void OnFire() => fireRequested = true;

    public void OnJump()
    {
        if (gameOver || !grounded || Time.time < nextJumpTime) return;

        nextJumpTime = Time.time + stats.jumpCooldown;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * stats.jumpImpulse, ForceMode.Impulse);

        AudioManager.PlayVaried(audioSource, jumpSound, jumpSound2, 0.9f);
        Juice.Play(FxKind.Land, feet.position, 0.6f);
    }

    void Update()
    {
        if (gameOver) return;

        bool wasGrounded = grounded;
        grounded = Physics.CheckSphere(feet.position, groundRadius, groundMask);
        Landing(wasGrounded);

        Vector3 flat = rb.linearVelocity;
        flat.y = 0f;
        anim.SetFloat("Speed", flat.magnitude);
        anim.SetBool("Grounded", grounded);
        UpdateAimAnimation(flat);

        if (shootPending)
        {
            shootPending = false;
            if (shooter != null) shooter.Shoot(AimDirection());
        }

        if (fireRequested)
        {
            fireRequested = false;
            if (shooter != null && !TapOnUI())
            {
                Quaternion face = Quaternion.LookRotation(FlatAim());
                rb.rotation = face;
                transform.rotation = face;
                aimUntil = Time.time + stats.aimHoldTime;
                shootPending = true;
            }
        }
    }

    void FixedUpdate()
    {
        if (gameOver) return;

        Vector3 camF = cam.forward; camF.y = 0f; camF.Normalize();
        Vector3 camR = cam.right; camR.y = 0f; camR.Normalize();
        Vector3 dir = camF * move.y + camR * move.x;

        Vector3 target = dir * stats.moveSpeed * (Shooting ? stats.shootMoveMultiplier : 1f);
        Vector3 current = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        Vector3 horizontal = grounded
            ? Vector3.MoveTowards(current, target, stats.acceleration * Time.fixedDeltaTime)
            : Vector3.Lerp(current, target, stats.airControl);
        rb.linearVelocity = new Vector3(horizontal.x, rb.linearVelocity.y, horizontal.z);

        if (Shooting)
            rb.MoveRotation(Quaternion.LookRotation(FlatAim()));
        else if (dir.sqrMagnitude > 0.01f)
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(dir), stats.turnSpeed * Time.fixedDeltaTime));
    }

    void OnTriggerEnter(Collider other)
    {
        if (gameOver) return;

        if (other.CompareTag("Coin"))
        {
            Juice.Play(FxKind.Pickup, other.transform.position);
            AudioManager.PlayVaried(audioSource, coinSound, coinSound2);
            Destroy(other.gameObject);
            coinsCollected++;
            ShowCoins();
            if (LevelRunner.Current != null) LevelRunner.Current.OnCoinCollected();
            if (coinsCollected >= totalCoins && gateAnimator != null) gateAnimator.SetBool("Open", true);
        }

        if (other.CompareTag("Exit") && LevelRunner.Current != null)
        {
            if (LevelRunner.Current.CanExit(coinsCollected >= totalCoins, out string reason)) LevelRunner.Current.Complete();
            else ShowMessage(reason, messageTime);
        }
    }

    void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Enemy") && health != null) health.TakeDamage(items.enemyContactDamage);
    }

    bool TapOnUI()
    {
        bool fireButton = Gamepad.current != null && Gamepad.current.buttonWest.isPressed;
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        return !fireButton && !cursorLocked && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    void Landing(bool wasGrounded)
    {
        if (!grounded) { fallSpeed = Mathf.Max(fallSpeed, -rb.linearVelocity.y); return; }

        JuiceSettings s = Juice.S;
        if (!wasGrounded && s != null && fallSpeed >= s.landMinFallSpeed)
        {
            float k = Mathf.InverseLerp(s.landMinFallSpeed, 12f, fallSpeed);
            Juice.Play(FxKind.Land, feet.position, Mathf.Lerp(0.7f, 1.4f, k));
            if (fallSpeed >= s.hardLandingSpeed) Juice.Shake(s.shakeHardLanding);
        }
        fallSpeed = 0f;
    }

    void UpdateAimAnimation(Vector3 flatVelocity)
    {
        if (aimLayer < 0) return;

        aimWeight = Mathf.MoveTowards(aimWeight, Shooting && grounded ? 1f : 0f, 8f * Time.deltaTime);
        anim.SetLayerWeight(aimLayer, aimWeight);

        Vector3 local = transform.InverseTransformDirection(flatVelocity);
        float full = Mathf.Max(stats.moveSpeed * stats.shootMoveMultiplier, 0.1f);
        Vector2 m = Vector2.ClampMagnitude(new Vector2(local.x, local.z) / full, 1f);
        anim.SetFloat("MoveX", m.x, 0.1f, Time.deltaTime);
        anim.SetFloat("MoveZ", m.y, 0.1f, Time.deltaTime);
    }

    Vector3 FlatAim()
    {
        if (camFollow != null) return camFollow.FlatForward;
        Vector3 f = cam.forward; f.y = 0f;
        return f.sqrMagnitude > 0.001f ? f.normalized : transform.forward;
    }

    Vector3 AimDirection()
    {
        Vector3 from = shooter.muzzle != null ? shooter.muzzle.position : transform.position + Vector3.up * 1.4f;
        Vector3 to = camFollow != null ? camFollow.GetAimPoint() : from + cam.forward * 100f;
        Vector3 dir = to - from;
        if (dir.sqrMagnitude < 0.01f || Vector3.Dot(dir.normalized, FlatAim()) < 0.1f) return cam.forward;
        return dir.normalized;
    }

    public void EndGame(string message)
    {
        gameOver = true;
        winText.text = message;
        rb.linearVelocity = Vector3.zero;
        anim.SetFloat("Speed", 0f);
    }

    public void PlayWinSound()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayWin(winSound);
        else if (audioSource != null && winSound != null) audioSource.PlayOneShot(winSound);
    }

    void ShowCoins() => coinText.text = Loc.F("Coins: {0} / {1}", coinsCollected, totalCoins);

    public void ShowMessage(string message, float seconds)
    {
        if (gameOver) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(message, seconds));
    }

    IEnumerator MessageRoutine(string message, float seconds)
    {
        winText.text = message;
        yield return new WaitForSeconds(seconds);
        if (!gameOver) winText.text = "";
    }

    void OnDrawGizmosSelected()
    {
        if (feet == null) return;
        Gizmos.color = grounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(feet.position, groundRadius);
    }
}
