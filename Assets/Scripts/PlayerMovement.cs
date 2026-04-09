using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    private const int MaxStaminaRecoveryUpgradeCount = 3;

    private struct ColliderPair
    {
        public Collider2D playerCollider;
        public Collider2D monsterCollider;
    }

    private Rigidbody2D rb;
    private PlayerRuntimeStats stats;
    [HideInInspector] public float moveH, moveV;
    [SerializeField] private float moveSpeed;
    [Min(1f)][SerializeField] private float sprintMultiplier = 2f;
    [Header("Stamina")]
    [SerializeField, Min(10f)] private float maxStamina = 100f;
    [SerializeField, Min(1f)] private float sprintStaminaDrainPerSecond = 34f;
    [SerializeField, Min(0.1f)] private float staminaRecoveryPerSecond = 12f;
    [Header("Blink")]
    [SerializeField] private KeyCode blinkKey = KeyCode.R;
    [SerializeField, Min(0.5f)] private float blinkDistance = 6f;
    [SerializeField, Range(0.05f, 0.35f)] private float blinkDuration = 0.12f;

    private float externalSpeedMultiplier = 1f;
    private float stamina;
    private float staminaRecoveryMultiplier = 1f;
    private int staminaRecoveryUpgradeCount;
    private bool movementLocked;
    private bool isBlinking;
    private float nextBlinkAllowedAt;
    private Collider2D[] playerColliders;
    private readonly List<ColliderPair> ignoredMonsterCollisions = new List<ColliderPair>();
    private Vector2 explosionKnockbackVel;
    [SerializeField, Min(0f)] private float explosionKnockbackDecayRate = 11f;

    public void AddExplosionKnockback(Vector2 worldVelocityBurst)
    {
        explosionKnockbackVel += worldVelocityBurst;
    }

    public float GetBlinkCooldownRemaining()
    {
        return Mathf.Max(0f, nextBlinkAllowedAt - Time.time);
    }

    public float GetStaminaNormalized()
    {
        if (maxStamina <= 0f)
            return 0f;
        return Mathf.Clamp01(stamina / maxStamina);
    }

    public int GetStaminaRecoveryUpgradeCount()
    {
        return staminaRecoveryUpgradeCount;
    }

    public int GetStaminaRecoveryUpgradeMaxCount()
    {
        return MaxStaminaRecoveryUpgradeCount;
    }

    public float GetStaminaRecoveryMultiplier()
    {
        return Mathf.Max(1f, staminaRecoveryMultiplier);
    }

    public bool TryUpgradeStaminaRecovery(float boostMultiplier)
    {
        if (staminaRecoveryUpgradeCount >= MaxStaminaRecoveryUpgradeCount)
            return false;

        float multiplier = Mathf.Max(1f, boostMultiplier);
        if (multiplier <= 1f)
            return false;

        staminaRecoveryMultiplier *= multiplier;
        staminaRecoveryUpgradeCount++;
        return true;
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<PlayerRuntimeStats>();
        playerColliders = GetComponentsInChildren<Collider2D>(true);
        maxStamina = Mathf.Max(10f, maxStamina);
        stamina = maxStamina;

        SpriteRenderer body = GetComponent<SpriteRenderer>();
        if (body != null && body.sortingOrder < 20)
            body.sortingOrder = 40;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || GamePause.IsShopOpen || movementLocked)
        {
            moveH = moveV = 0f;
            return;
        }

        bool isSprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool hasMoveIntent = Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.01f;
        bool canSprint = isSprinting && hasMoveIntent && stamina > 0.01f;

        if (canSprint)
        {
            stamina = Mathf.Max(0f, stamina - Mathf.Max(0f, sprintStaminaDrainPerSecond) * Time.deltaTime);
            if (stamina <= 0.01f)
                canSprint = false;
        }
        else if (!isSprinting)
        {
            stamina = Mathf.Min(maxStamina, stamina + Mathf.Max(0f, staminaRecoveryPerSecond) * Mathf.Max(1f, staminaRecoveryMultiplier) * Time.deltaTime);
        }

        float mult = stats != null ? stats.moveSpeedMultiplier : 1f;
        float sprintMult = canSprint ? sprintMultiplier : 1f;
        float totalMultiplier = Mathf.Max(0f, mult) * Mathf.Clamp01(externalSpeedMultiplier);
        moveH = Input.GetAxis("Horizontal") * moveSpeed * totalMultiplier * sprintMult;
        moveV = Input.GetAxis("Vertical") * moveSpeed * totalMultiplier * sprintMult;
        Flip();

        if (!isBlinking && Input.GetKeyDown(blinkKey) && Time.time >= nextBlinkAllowedAt)
            TryStartBlink();
    }

    private void FixedUpdate()
    {
        if (Time.timeScale <= 0f || GamePause.IsShopOpen || movementLocked)
        {
            rb.velocity = Vector2.zero;
            explosionKnockbackVel = Vector2.zero;
            return;
        }

        if (isBlinking)
        {
            rb.velocity = Vector2.zero;
            explosionKnockbackVel = Vector2.zero;
            return;
        }

        Vector2 control = new Vector2(moveH, moveV);
        rb.velocity = control + explosionKnockbackVel;
        float decay = Mathf.Clamp01(explosionKnockbackDecayRate * Time.fixedDeltaTime);
        explosionKnockbackVel *= 1f - decay;
        if (explosionKnockbackVel.sqrMagnitude < 0.04f)
            explosionKnockbackVel = Vector2.zero;
    }

    private void TryStartBlink()
    {
        Vector2 direction = GetBlinkDirection();
        if (direction.sqrMagnitude < 0.0001f)
            return;

        nextBlinkAllowedAt = Time.time + PlayerSkillCooldownTuning.CurrentCooldownSeconds;
        StartCoroutine(BlinkRoutine(direction.normalized));
    }

    public void ApplyCooldownReductionImmediately(float oldCooldownSeconds, float newCooldownSeconds)
    {
        float reduction = Mathf.Max(0f, oldCooldownSeconds - newCooldownSeconds);
        if (reduction <= 0f)
            return;
        if (Time.time >= nextBlinkAllowedAt)
            return;

        nextBlinkAllowedAt = Mathf.Max(Time.time, nextBlinkAllowedAt - reduction);
    }

    private Vector2 GetBlinkDirection()
    {
        if (TryGetMouseWorldPosition(out Vector2 mouseWorld))
        {
            Vector2 from = rb != null ? rb.position : (Vector2)transform.position;
            Vector2 toMouse = mouseWorld - from;
            if (toMouse.sqrMagnitude > 0.0001f)
                return toMouse.normalized;
        }

        // Blink direction is bound to current mouse direction only.
        return Vector2.zero;
    }

    private bool TryGetMouseWorldPosition(out Vector2 mouseWorld)
    {
        mouseWorld = Vector2.zero;

        Camera cam = Camera.main;
        if (cam == null)
            return false;

        Vector3 screenPos = Input.mousePosition;
        if (!cam.orthographic)
        {
            float planeDistance = Mathf.Abs(transform.position.z - cam.transform.position.z);
            screenPos.z = planeDistance;
        }

        mouseWorld = cam.ScreenToWorldPoint(screenPos);
        return true;
    }

    private IEnumerator BlinkRoutine(Vector2 direction)
    {
        isBlinking = true;
        moveH = 0f;
        moveV = 0f;
        rb.velocity = Vector2.zero;
        explosionKnockbackVel = Vector2.zero;

        SetIgnoreMonsterCollisions(true);

        Vector2 start = rb.position;
        Vector2 end = start + direction * Mathf.Max(0.5f, blinkDistance);
        float duration = Mathf.Max(0.05f, blinkDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            Vector2 next = Vector2.Lerp(start, end, eased);
            rb.MovePosition(next);
            yield return new WaitForFixedUpdate();
        }

        rb.position = end;
        rb.velocity = Vector2.zero;

        SetIgnoreMonsterCollisions(false);
        isBlinking = false;
        CameraController.SnapToTargetGlobal();
    }

    private void SetIgnoreMonsterCollisions(bool ignore)
    {
        if (!ignore)
        {
            for (int i = 0; i < ignoredMonsterCollisions.Count; i++)
            {
                Collider2D playerCol = ignoredMonsterCollisions[i].playerCollider;
                Collider2D monsterCol = ignoredMonsterCollisions[i].monsterCollider;
                if (playerCol != null && monsterCol != null)
                    Physics2D.IgnoreCollision(playerCol, monsterCol, false);
            }

            ignoredMonsterCollisions.Clear();
            return;
        }

        ignoredMonsterCollisions.Clear();
        if (playerColliders == null || playerColliders.Length == 0)
            playerColliders = GetComponentsInChildren<Collider2D>(true);

        Vampire.Monster[] monsters = FindObjectsOfType<Vampire.Monster>();
        for (int i = 0; i < monsters.Length; i++)
        {
            if (monsters[i] == null)
                continue;

            Collider2D[] monsterCols = monsters[i].GetComponentsInChildren<Collider2D>(true);
            for (int p = 0; p < playerColliders.Length; p++)
            {
                Collider2D playerCol = playerColliders[p];
                if (playerCol == null)
                    continue;

                for (int m = 0; m < monsterCols.Length; m++)
                {
                    Collider2D monsterCol = monsterCols[m];
                    if (monsterCol == null)
                        continue;

                    Physics2D.IgnoreCollision(playerCol, monsterCol, true);
                    ignoredMonsterCollisions.Add(new ColliderPair { playerCollider = playerCol, monsterCollider = monsterCol });
                }
            }
        }
    }

    private void Flip()
    {
        const float deadZone = 0.01f;
        if (moveH > deadZone)
            transform.eulerAngles = new Vector3(0, 0, 0);
        else if (moveH < -deadZone)
            transform.eulerAngles = new Vector3(0, 180, 0);
    }

    public void SetExternalSpeedMultiplier(float multiplier)
    {
        externalSpeedMultiplier = Mathf.Clamp01(multiplier);
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
        if (locked && rb != null)
        {
            moveH = 0f;
            moveV = 0f;
            rb.velocity = Vector2.zero;
            explosionKnockbackVel = Vector2.zero;
        }
    }

    private void OnDisable()
    {
        SetIgnoreMonsterCollisions(false);
        isBlinking = false;
    }
}
