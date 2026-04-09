using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    private const float FixedAllWeaponsSkillBaseCooldownSeconds = 20f;
    private const float FixedAllWeaponsSkillDurationSeconds = 10f;
    private const int FixedAllWeaponsCooldownReductionMaxPurchases = 3;
    private const float FixedAllWeaponsCooldownReductionStepSeconds = 5f;
    private const float FixedAllWeaponsMinCooldownSeconds = 5f;

    public enum WeaponTestMode
    {
        All = 0,
        Rifle = 1,
        Saber = 2,
        Gatling = 3,
        Knockback = 4,
        Cannon = 5,
        Shotgun = 6
    }
    public WeaponTestMode testMode = WeaponTestMode.Saber;
    [Header("Damage")]
    [SerializeField, Min(1f)] private float globalDamageMultiplier = 1f;
    public KeyCode rifleModeKey = KeyCode.Alpha2;
    public KeyCode saberModeKey = KeyCode.Alpha1;
    public KeyCode gatlingModeKey = KeyCode.Alpha3;
    public KeyCode knockbackModeKey = KeyCode.Alpha4;
    public KeyCode cannonModeKey = KeyCode.Alpha5;
    public KeyCode shotgunModeKey = KeyCode.Alpha6;
    public GameObject saberVisual;
    public Sprite saberWeaponSprite;
    public int saberSortingOrder = 200;
    public float saberAttackRate = 1.35f;
    public float saberAttackRange = 3f;
    public float saberThrustDistance = 1.7f;
    public float saberThrustDuration = 0.22f;
    public int saberMinAttack = 18;
    public int saberMaxAttack = 30;
    public float saberHitRadius = 0.7f;
    [Header("1. Saber Feedback")]
    [SerializeField] private float saberHitShakeAmount = 0.58f;
    [SerializeField] private float saberHitShakeDuration = 0.08f;
    [SerializeField] private string weapon1HitSfxResourcePath = "music/weapon1";
    [SerializeField, Range(0f, 1f)] private float weapon1HitSfxVolume = 0.65f;
    [SerializeField] private string weapon2FireSfxResourcePath = "music/weapon2";
    [SerializeField, Range(0f, 1f)] private float weapon2FireSfxVolume = 0.35f;
    [SerializeField] private string weapon3LoopSfxResourcePath = "music/weapon3";
    [SerializeField, Range(0f, 1f)] private float weapon3LoopSfxVolume = 0.35f;
    [SerializeField] private string weapon4HitSfxResourcePath = "music/weapon4";
    [SerializeField, Range(0f, 1f)] private float weapon4HitSfxVolume = 0.55f;
    [SerializeField] private string weapon6FireSfxResourcePath = "music/weapon6";
    [SerializeField, Range(0f, 1f)] private float weapon6FireSfxVolume = 0.45f;
    public Vector3 saberVisualScale = new Vector3(1.4f, 1.2f, 1.3f);

    private float nextSaberTime;
    private bool isSaberThrusting;
    private float saberThrustTimer;
    private readonly List<Collider2D> saberHitEnemies = new List<Collider2D>();
    private Vector2 saberAttackDirection = Vector2.right;
    private float saberVisualAngle;
    private bool saberVisualAngleInitialized;
    private AudioSource weapon1HitAudioSource;
    private AudioClip weapon1HitClip;
    private AudioSource weapon2FireAudioSource;
    private AudioClip weapon2FireClip;
    private AudioSource weapon3LoopAudioSource;
    private AudioClip weapon3LoopClip;
    private AudioSource weapon4HitAudioSource;
    private AudioClip weapon4HitClip;
    private AudioSource weapon6FireAudioSource;
    private AudioClip weapon6FireClip;
    public GameObject rifleVisual;
    public Sprite rifleWeaponSprite;
    public float rifleAttackRate = 2.0f;
    [Header("2. Rifle Feedback")]
    [SerializeField] private float rifleHitShakeAmount = 1.5f;
    [SerializeField] private float rifleHitShakeDuration = 0.4f;
    [Tooltip("Rifle max attack range")]
    public float rifleAttackRange = 18f;
    public float rifleBulletSpeed = 45f;
    public int rifleMinDamage = 95;
    public int rifleMaxDamage = 135;
    public GameObject rifleBulletPrefab;
    public Vector3 rifleVisualScale = new Vector3(1.45f, 0.95f, 1f);
    private float nextRifleTime;
    public GameObject cannonVisual;
    public Sprite cannonWeaponSprite;
    public float cannonCooldown = 1.75f;
    public float cannonAoeRadius = 2.8f;
    public int cannonMinDamage = 72;
    public int cannonMaxDamage = 108;
    public GameObject cannonballPrefab;
    public Vector3 cannonVisualScale = new Vector3(1.7f, 1.1f, 1f);
    private float nextCannonTime;
    public GameObject gatlingVisual;
    public Sprite gatlingWeaponSprite;
    public float gatlingAttackRate = 26f;
    public float gatlingAttackRange = 8f;
    public float gatlingBulletSpeed = 28f;
    public int gatlingMinDamage = 9;
    public int gatlingMaxDamage = 12;
    public float gatlingOrbitRadius = 1.2f;
    public float gatlingOrbitAngularSpeed = 5f;
    public GameObject gatlingBulletPrefab;
    public Vector3 gatlingVisualScale = new Vector3(0.16f, 0.16f, 0.8f);
    private float nextGatlingTime;

    [Header("6. Shotgun")]
    public GameObject shotgunVisual;
    public Sprite shotgunWeaponSprite;
    public float shotgunCooldown = 0.9f;
    [SerializeField] private float shotgunHitShakeAmount = 0.95f;
    [SerializeField] private float shotgunHitShakeDuration = 0.12f;
    public float shotgunRange = 7f;
    public float shotgunClusterRadius = 2.2f;
    public int shotgunPelletCount = 6;
    public float shotgunSpreadAngle = 24f;
    public float shotgunBulletSpeed = 24f;
    public int shotgunMinDamage = 30;
    public int shotgunMaxDamage = 42;
    public float shotgunKnockbackForce = 2f;
    public Vector3 shotgunVisualScale = new Vector3(1f, 1f, 1f);
    public Color shotgunProjectileColor = new Color(1f, 0.75f, 0.2f, 1f);
    public GameObject shotgunBulletPrefab;
    private float nextShotgunTime;
    private GameObject[] cachedShotgunEnemies = new GameObject[0];
    [SerializeField] private float shotgunEnemyRefreshInterval = 0.15f;
    private float nextShotgunEnemyRefreshTime;
    private Vector2 cachedShotgunAimPoint;
    private bool cachedShotgunAimFound;
    [SerializeField] private float shotgunAimRefreshInterval = 0.12f;
    private float nextShotgunAimRefreshTime;
    public GameObject knockbackWeaponVisual;
    public Sprite knockbackWeaponSprite;
    public float knockbackOrbitRadius = 1.65f;
    public float knockbackRotationSpeed = 500f;
    public float knockbackHitRadius = 0.55f;
    public float knockbackHitCooldown = 0.35f;
    [Header("4. Knockback Feedback")]
    [SerializeField] private float knockbackHitShakeAmount = 0.28f;
    [SerializeField] private float knockbackHitShakeDuration = 0.04f;
    [SerializeField, Range(0.01f, 2f)] private float knockbackDamageScale = 0.625f;
    public int knockbackMinDamage = 15;
    public int knockbackMaxDamage = 22;
    public float knockbackPushDistance = 0.08f;
    public Vector3 knockbackVisualScale = new Vector3(2.1f, 2.1f, 1f);

    private float knockbackAngle;
    private readonly Dictionary<Collider2D, float> knockbackLastHitTime = new Dictionary<Collider2D, float>();

    private Vector3 centerPos;
    private GameObject hitEffectPref;
    private GameObject damageCanvasPref;
    private Sprite rifleProjectileSprite;
    private Sprite gatlingProjectileSprite;
    private Sprite cannonProjectileSprite;
    private bool damageMultiplierApplied;
    private float shopDamageMultiplier = 1f;
    private float shopAttackSpeedMultiplier = 1f;
    private float shopProjectileSpeedMultiplier = 1f;
    private float shopRangeMultiplier = 1f;
    private float shopCooldownMultiplier = 1f;
    private readonly bool[] weaponUnlocked = new bool[7];
    private readonly int[] weaponLevels = new int[7];
    private readonly float[] weaponLevelUpDamageMultipliers = new float[7];
    private bool weaponProgressInitialized;
    [Header("Skill Pack")]
    [SerializeField] private float allWeaponsSkillBaseCooldown = 20f;
    [SerializeField] private float allWeaponsSkillDuration = 10f;
    [SerializeField] private int maxAllWeaponsCooldownReductionPurchases = 3;
    [SerializeField] private float allWeaponsCooldownReductionStepSeconds = 5f;
    [SerializeField] private float allWeaponsMinCooldownSeconds = 5f;
    private bool allWeaponsSkillActive;
    private float allWeaponsSkillEndTime;
    private float allWeaponsSkillNextReadyTime;
    private float allWeaponsSkillCooldownReductionSeconds;
    private int allWeaponsSkillCooldownReductionPurchases;
    private WeaponTestMode modeBeforeAllWeaponsSkill = WeaponTestMode.Saber;
    private static int sharedAllWeaponsSkillCooldownReductionPurchases;
    private static bool sharedAllWeaponsSkillCooldownInitialized;

    private void Start()
    {
        ApplyFixedWeaponCombatTuning();
        ApplyFixedWeaponKeys();
        ApplyFixedSkillPackConfig();
        AutoAssignWeaponSprites();
        ApplyGlobalDamageMultiplierOnce();
        CacheProjectileSprites();
        Slash slash = GetComponentInChildren<Slash>(true);
        if (slash != null)
        {
            hitEffectPref = slash.hitEffect;
            damageCanvasPref = slash.damageCanvas;
        }

        BootstrapWeaponRuntime();
        InitializeWeaponProgression();

        Slash[] legacyMelee = GetComponentsInChildren<Slash>(true);
        foreach (Slash melee in legacyMelee)
        {
            melee.gameObject.SetActive(false);
        }

        EnsureKnockbackVisualReady();
        ApplyWeaponVisualScales();
        ApplyWeaponSprites();
        EnsureSaberVisualReady();
        EnsureWeaponVisualSorting();
        EnsureWeapon1HitAudioSystem();
    }

    private void ApplyFixedWeaponCombatTuning()
    {
        // Force runtime balance values so stale Inspector serialization cannot override combat tuning.
        knockbackRotationSpeed = 500f;
        knockbackDamageScale = 0.625f;
        cannonCooldown = 1.75f;
        shotgunCooldown = 0.9f;
    }

    private void ApplyFixedWeaponKeys()
    {
        // Force the intended mapping at runtime, even if old scene serialization differs.
        saberModeKey = KeyCode.Alpha1;
        rifleModeKey = KeyCode.Alpha2;
        gatlingModeKey = KeyCode.Alpha3;
        knockbackModeKey = KeyCode.Alpha4;
        cannonModeKey = KeyCode.Alpha5;
        shotgunModeKey = KeyCode.Alpha6;
    }

    private void ApplyFixedSkillPackConfig()
    {
        // Keep runtime values deterministic even when old scene serialization contains stale overrides.
        allWeaponsSkillBaseCooldown = FixedAllWeaponsSkillBaseCooldownSeconds;
        allWeaponsSkillDuration = FixedAllWeaponsSkillDurationSeconds;
        maxAllWeaponsCooldownReductionPurchases = FixedAllWeaponsCooldownReductionMaxPurchases;
        allWeaponsCooldownReductionStepSeconds = FixedAllWeaponsCooldownReductionStepSeconds;
        allWeaponsMinCooldownSeconds = FixedAllWeaponsMinCooldownSeconds;

        if (!sharedAllWeaponsSkillCooldownInitialized)
        {
            sharedAllWeaponsSkillCooldownReductionPurchases = Mathf.Clamp(
                allWeaponsSkillCooldownReductionPurchases,
                0,
                maxAllWeaponsCooldownReductionPurchases);
            sharedAllWeaponsSkillCooldownInitialized = true;
        }

        SyncAllWeaponsCooldownReductionFromShared();
    }

    private void EnsureWeapon1HitAudioSystem()
    {
        if (weapon1HitAudioSource == null)
            weapon1HitAudioSource = GetComponent<AudioSource>();

        if (weapon1HitAudioSource == null)
            weapon1HitAudioSource = gameObject.AddComponent<AudioSource>();

        weapon1HitAudioSource.playOnAwake = false;
        weapon1HitAudioSource.loop = false;
        weapon1HitAudioSource.spatialBlend = 0f;

        if (weapon1HitClip == null)
        {
            weapon1HitClip = Resources.Load<AudioClip>(weapon1HitSfxResourcePath);
            if (weapon1HitClip == null)
                weapon1HitClip = Resources.Load<AudioClip>("Music/weapon1");
        }
    }

    private void TryPlayWeapon1HitSfx()
    {
        EnsureWeapon1HitAudioSystem();
        if (weapon1HitAudioSource == null || weapon1HitClip == null)
            return;

        // Do not replay if the previous hit sound has not finished yet.
        if (weapon1HitAudioSource.isPlaying)
            return;

        weapon1HitAudioSource.clip = weapon1HitClip;
        weapon1HitAudioSource.volume = weapon1HitSfxVolume;
        weapon1HitAudioSource.Play();
    }


    private void EnsureWeapon2FireAudioSystem()
    {
        if (weapon2FireAudioSource == null)
            weapon2FireAudioSource = gameObject.AddComponent<AudioSource>();

        weapon2FireAudioSource.playOnAwake = false;
        weapon2FireAudioSource.loop = false;
        weapon2FireAudioSource.spatialBlend = 0f;

        if (weapon2FireClip == null)
        {
            weapon2FireClip = Resources.Load<AudioClip>(weapon2FireSfxResourcePath);
            if (weapon2FireClip == null)
                weapon2FireClip = Resources.Load<AudioClip>("Music/weapon2");
        }
    }

    private void TryPlayWeapon2FireSfx()
    {
        EnsureWeapon2FireAudioSystem();
        if (weapon2FireAudioSource == null || weapon2FireClip == null)
            return;
        if (weapon2FireAudioSource.isPlaying)
            return;

        weapon2FireAudioSource.clip = weapon2FireClip;
        weapon2FireAudioSource.volume = weapon2FireSfxVolume;
        weapon2FireAudioSource.Play();
    }

    private void EnsureWeapon3LoopAudioSystem()
    {
        if (weapon3LoopAudioSource == null)
            weapon3LoopAudioSource = gameObject.AddComponent<AudioSource>();

        weapon3LoopAudioSource.playOnAwake = false;
        weapon3LoopAudioSource.loop = true;
        weapon3LoopAudioSource.spatialBlend = 0f;

        if (weapon3LoopClip == null)
        {
            weapon3LoopClip = Resources.Load<AudioClip>(weapon3LoopSfxResourcePath);
            if (weapon3LoopClip == null)
                weapon3LoopClip = Resources.Load<AudioClip>("Music/weapon3");
        }
    }

    private void UpdateWeapon3LoopState(bool shouldLoop)
    {
        EnsureWeapon3LoopAudioSystem();
        if (weapon3LoopAudioSource == null || weapon3LoopClip == null)
            return;

        if (shouldLoop)
        {
            if (weapon3LoopAudioSource.clip != weapon3LoopClip)
                weapon3LoopAudioSource.clip = weapon3LoopClip;
            weapon3LoopAudioSource.volume = weapon3LoopSfxVolume;
            if (!weapon3LoopAudioSource.isPlaying)
                weapon3LoopAudioSource.Play();
        }
        else if (weapon3LoopAudioSource.isPlaying)
        {
            weapon3LoopAudioSource.Stop();
        }
    }

    private void EnsureWeapon4HitAudioSystem()
    {
        if (weapon4HitAudioSource == null)
            weapon4HitAudioSource = gameObject.AddComponent<AudioSource>();

        weapon4HitAudioSource.playOnAwake = false;
        weapon4HitAudioSource.loop = false;
        weapon4HitAudioSource.spatialBlend = 0f;

        if (weapon4HitClip == null)
        {
            weapon4HitClip = Resources.Load<AudioClip>(weapon4HitSfxResourcePath);
            if (weapon4HitClip == null)
                weapon4HitClip = Resources.Load<AudioClip>("Music/weapon4");
        }
    }

    private void TryPlayWeapon4HitSfx()
    {
        EnsureWeapon4HitAudioSystem();
        if (weapon4HitAudioSource == null || weapon4HitClip == null)
            return;

        // Allow overlapping hits by layering one-shots instead of waiting for prior clip end.
        weapon4HitAudioSource.PlayOneShot(weapon4HitClip, weapon4HitSfxVolume);
    }

    private void EnsureWeapon6FireAudioSystem()
    {
        if (weapon6FireAudioSource == null)
            weapon6FireAudioSource = gameObject.AddComponent<AudioSource>();

        weapon6FireAudioSource.playOnAwake = false;
        weapon6FireAudioSource.loop = false;
        weapon6FireAudioSource.spatialBlend = 0f;

        if (weapon6FireClip == null)
        {
            weapon6FireClip = Resources.Load<AudioClip>(weapon6FireSfxResourcePath);
            if (weapon6FireClip == null)
                weapon6FireClip = Resources.Load<AudioClip>("Music/weapon6");
        }
    }

    private void TryPlayWeapon6FireSfx()
    {
        EnsureWeapon6FireAudioSystem();
        if (weapon6FireAudioSource == null || weapon6FireClip == null)
            return;
        if (weapon6FireAudioSource.isPlaying)
            return;

        weapon6FireAudioSource.clip = weapon6FireClip;
        weapon6FireAudioSource.volume = weapon6FireSfxVolume;
        weapon6FireAudioSource.Play();
    }
    private void Update()
    {
        if (Time.timeScale <= 0f || GamePause.IsShopOpen)
            return;
        if (UIManager.instance != null && (UIManager.instance.IsGameOver || UIManager.instance.IsVictory))
            return;
        if (Camera.main == null)
            return;

        UpdateAllWeaponsSkillState();

        HandleTestModeInput();

        centerPos = transform.parent != null ? transform.parent.position : transform.position;
        if (!TryGetMouseWorldPosition(out Vector3 mouseWorldPos))
            return;

        Vector2 mouseAimDirection = GetMouseAimDirection(mouseWorldPos);
        bool hasNearestEnemy = TryGetNearestEnemyPosition(out Vector2 nearestEnemyPosition);
        Vector2 nearestEnemyDirection = hasNearestEnemy
            ? (nearestEnemyPosition - (Vector2)centerPos).normalized
            : mouseAimDirection;
        if (nearestEnemyDirection.sqrMagnitude < 0.0001f)
        {
            nearestEnemyDirection = mouseAimDirection;
        }

        bool allWeaponsEnabled = allWeaponsSkillActive || testMode == WeaponTestMode.All;
        bool saberEnabled = (allWeaponsEnabled && IsWeaponUnlocked(WeaponTestMode.Saber)) || IsWeaponEnabled(WeaponTestMode.Saber);
        bool rifleEnabled = (allWeaponsEnabled && IsWeaponUnlocked(WeaponTestMode.Rifle)) || IsWeaponEnabled(WeaponTestMode.Rifle);
        bool cannonEnabled = (allWeaponsEnabled && IsWeaponUnlocked(WeaponTestMode.Cannon)) || IsWeaponEnabled(WeaponTestMode.Cannon);
        bool gatlingEnabled = (allWeaponsEnabled && IsWeaponUnlocked(WeaponTestMode.Gatling)) || IsWeaponEnabled(WeaponTestMode.Gatling);
        bool knockbackEnabled = (allWeaponsEnabled && IsWeaponUnlocked(WeaponTestMode.Knockback)) || IsWeaponEnabled(WeaponTestMode.Knockback);
        bool shotgunEnabled = (allWeaponsEnabled && IsWeaponUnlocked(WeaponTestMode.Shotgun)) || IsWeaponEnabled(WeaponTestMode.Shotgun);
        

        UpdateWeapon3LoopState(gatlingEnabled);

        if (saberEnabled)
        {
            if (saberVisual != null) saberVisual.SetActive(true);
            EnsureSaberVisualReady();
            UpdateSaberAttack(nearestEnemyDirection);
        }
        else
        {
            if (saberVisual != null) saberVisual.SetActive(false);
            isSaberThrusting = false;
            saberThrustTimer = 0f;
            saberHitEnemies.Clear();
            saberVisualAngleInitialized = false;
        }

        bool isCannonReady = Time.time >= nextCannonTime;
        if (cannonVisual != null) cannonVisual.SetActive(cannonEnabled);

        if (cannonEnabled && cannonVisual != null)
        {
            float cannonAngle = Mathf.Atan2(mouseAimDirection.y, mouseAimDirection.x) * Mathf.Rad2Deg;
            cannonVisual.transform.position = centerPos + (Vector3)(mouseAimDirection * 0.22f);
            cannonVisual.transform.rotation = Quaternion.Euler(0f, 0f, cannonAngle);

            SpriteRenderer cannonSr = cannonVisual.GetComponent<SpriteRenderer>();
            if (cannonSr != null)
            {
                cannonSr.flipY = mouseAimDirection.x < 0f;
            }
        }

        bool cannonFirePressed = Input.GetMouseButtonDown(1) || (testMode == WeaponTestMode.Cannon && Input.GetMouseButtonDown(0));
        if (cannonEnabled && isCannonReady && cannonFirePressed)
        {
            FireCannon(mouseWorldPos);
            nextCannonTime = Time.time + GetEffectiveCooldown(cannonCooldown);
        }

        if (rifleVisual != null)
        {
            rifleVisual.SetActive(rifleEnabled);
            if (rifleEnabled)
            {
                Vector2 aimDir = mouseAimDirection;

                float lookAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;

                rifleVisual.transform.position = centerPos + (Vector3)(aimDir * 0.2f);
                rifleVisual.transform.rotation = Quaternion.Euler(0, 0, lookAngle);
                SpriteRenderer rifleSr = rifleVisual.GetComponent<SpriteRenderer>();
                if (rifleSr != null)
                {
                    rifleSr.flipY = aimDir.x < 0f;
                }

                if (Input.GetMouseButtonDown(0) && Time.time >= nextRifleTime)
                {
                    TryFireRifleTowardsMouse();
                }
            }
        }

        if (shotgunVisual != null)
        {
            shotgunVisual.SetActive(shotgunEnabled);
            if (shotgunEnabled)
            {
                UpdateShotgunAttack();
            }
        }

        if (knockbackEnabled)
        {
            if (knockbackWeaponVisual != null) knockbackWeaponVisual.SetActive(true);
            UpdateKnockbackWeapon();
        }
        else if (knockbackWeaponVisual != null)
        {
            knockbackWeaponVisual.SetActive(false);
        }

        if (gatlingVisual != null)
        {
            gatlingVisual.SetActive(gatlingEnabled);
            if (gatlingEnabled)
            {
                float theta = Time.time * gatlingOrbitAngularSpeed;
                Vector2 gunDir = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
                gatlingVisual.transform.position = centerPos + (Vector3)(gunDir * gatlingOrbitRadius);

                // Keep gatling barrel facing outward from the player.
                float visualAngle = Mathf.Atan2(gunDir.y, gunDir.x) * Mathf.Rad2Deg + 180f;
                gatlingVisual.transform.rotation = Quaternion.Euler(0, 0, visualAngle);

                if (Time.time >= nextGatlingTime && gatlingBulletPrefab != null)
                {
                    float bulletAngle = visualAngle + 180f;
                    GameObject proj = FireProjectile(gatlingBulletPrefab, bulletAngle, gatlingVisual.transform.position, GetEffectiveProjectileSpeed(gatlingBulletSpeed));
                    if (proj != null)
                    {
                        Component pp = GetComponentByTypeName(proj, "PlayerProjectile");
                        SetFieldValue(pp, "lifeTime", GetEffectiveRange(gatlingAttackRange) / GetEffectiveProjectileSpeed(gatlingBulletSpeed));
                        SetFieldValue(pp, "minAttack", GetEffectiveDamage(gatlingMinDamage, WeaponTestMode.Gatling));
                        SetFieldValue(pp, "maxAttack", GetEffectiveDamage(gatlingMaxDamage, WeaponTestMode.Gatling));
                        nextGatlingTime = Time.time + GetEffectiveAttackInterval(1f / gatlingAttackRate);
                    }
                }
            }
        }
    }

    private void BootstrapWeaponRuntime()
    {
        if (saberVisual == null)
        {
            saberVisual = CreateWeaponVisual("SaberVisual", saberWeaponSprite, new Color(0.55f, 0.95f, 1f, 1f), saberVisualScale, saberSortingOrder);
        }

        if (rifleVisual == null)
        {
            rifleVisual = CreateWeaponVisual("RifleVisual", rifleWeaponSprite, new Color(0.2f, 0.85f, 0.3f, 1f), rifleVisualScale, 190);
        }

        if (cannonVisual == null)
        {
            cannonVisual = CreateWeaponVisual("CannonVisual", cannonWeaponSprite, new Color(0.1f, 0.1f, 0.1f, 1f), cannonVisualScale, 188);
        }

        if (gatlingVisual == null)
        {
            gatlingVisual = CreateWeaponVisual("GatlingVisual", gatlingWeaponSprite, new Color(1f, 0.78f, 0.2f, 1f), gatlingVisualScale, 192);
        }

        if (shotgunVisual == null)
        {
            shotgunVisual = CreateWeaponVisual("ShotgunVisual", shotgunWeaponSprite, new Color(1f, 0.75f, 0.2f, 1f), shotgunVisualScale, 191);
        }

        bool riflePrefabReady = EnsureProjectilePrefabReady(rifleBulletPrefab, "PlayerProjectile");

        if (!riflePrefabReady)
        {
            rifleBulletPrefab = CreateProjectileTemplate(
                "RuntimeRifleBullet",
                new Color(1f, 0.62f, 0.2f, 1f),
                0.14f,
                false,
                rifleProjectileSprite);
        }

        bool gatlingPrefabReady = EnsureProjectilePrefabReady(gatlingBulletPrefab, "PlayerProjectile");

        if (!gatlingPrefabReady)
        {
            gatlingBulletPrefab = CreateProjectileTemplate(
                "RuntimeGatlingBullet",
                new Color(1f, 0.85f, 0.35f, 1f),
                0.1f,
                false,
                gatlingProjectileSprite);
        }

            bool shotgunPrefabReady = EnsureProjectilePrefabReady(shotgunBulletPrefab, "PlayerProjectile");

        if (!shotgunPrefabReady)
        {
            shotgunBulletPrefab = CreateProjectileTemplate(
                "RuntimeShotgunBullet",
                shotgunProjectileColor,
                0.13f,
                false,
                rifleProjectileSprite);
        }

        bool cannonballPrefabReady = EnsureProjectilePrefabReady(cannonballPrefab, "Cannonball");

        if (!cannonballPrefabReady)
        {
            cannonballPrefab = CreateCannonballTemplate(
                "RuntimeCannonball",
                new Color(0.08f, 0.08f, 0.08f, 1f),
                0.28f,
                cannonProjectileSprite);
        }
    }

    private GameObject CreateWeaponVisual(string name, Sprite sprite, Color fallbackColor, Vector3 scale, int sortingOrder)
    {
        GameObject weapon = new GameObject(name);
        weapon.transform.SetParent(transform, false);
        weapon.transform.localScale = scale;
        SpriteRenderer sr = weapon.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (sr.sprite == null)
        {
            sr.sprite = GetFallbackSprite();
            sr.color = fallbackColor;
        }
        ApplyForegroundSorting(sr, sortingOrder);
        return weapon;
    }

    private GameObject CreateProjectileTemplate(string name, Color color, float colliderRadius, bool piercing, Sprite projectileSprite)
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = projectileSprite != null ? projectileSprite : GetFallbackSprite();
        sr.color = projectileSprite != null ? Color.white : color;
        sr.sortingOrder = 250;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = colliderRadius;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;

        Component projectile = AddComponentByTypeName(go, "PlayerProjectile");
        SetFieldValue(projectile, "isPiercing", piercing);
        SetFieldValue(projectile, "hitEffect", hitEffectPref);
        SetFieldValue(projectile, "damageCanvas", damageCanvasPref);
        return go;
    }

    private GameObject CreateCannonballTemplate(string name, Color color, float colliderRadius, Sprite projectileSprite)
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = projectileSprite != null ? projectileSprite : GetFallbackSprite();
        sr.color = projectileSprite != null ? Color.white : color;
        sr.sortingOrder = 230;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = colliderRadius;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;

        Component cb = AddComponentByTypeName(go, "Cannonball");
        SetFieldValue(cb, "boomEffect", hitEffectPref);
        SetFieldValue(cb, "damageCanvas", damageCanvasPref);
        return go;
    }

    private bool EnsureProjectilePrefabReady(GameObject prefab, string scriptTypeName)
    {
        if (prefab == null)
            return false;

        return HasComponentByTypeName(prefab, scriptTypeName);
    }

    private static void EnsureProjectileInstanceAppearance(
        GameObject instance,
        Sprite projectileSprite,
        Color fallbackColor,
        float colliderRadius,
        int sortingOrder,
        float defaultScale,
        bool forcePreferredSprite)
    {
        if (instance == null)
            return;

        SpriteRenderer sr = instance.GetComponent<SpriteRenderer>();
        if (sr == null)
            sr = instance.AddComponent<SpriteRenderer>();

        bool hasUsableSprite = sr.sprite != null && !string.Equals(sr.sprite.name, "Square", System.StringComparison.OrdinalIgnoreCase);
        if (projectileSprite != null && (forcePreferredSprite || !hasUsableSprite))
        {
            sr.sprite = projectileSprite;
            sr.color = Color.white;
        }
        else if (sr.sprite == null)
        {
            sr.sprite = GetFallbackSprite();
            sr.color = fallbackColor;
        }
        sr.sortingOrder = Mathf.Max(sr.sortingOrder, sortingOrder);

        CircleCollider2D col = instance.GetComponent<CircleCollider2D>();
        if (col == null)
            col = instance.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        if (col.radius <= 0f)
            col.radius = colliderRadius;

        Rigidbody2D rb = instance.GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = instance.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;

        if (instance.transform.localScale == Vector3.zero)
        {
            instance.transform.localScale = Vector3.one * defaultScale;
        }
    }

    private static Sprite GetFallbackSprite()
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color fill = Color.white;
        for (int y = 0; y < tex.height; y++)
        {
            for (int x = 0; x < tex.width; x++)
            {
                tex.SetPixel(x, y, fill);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f);
    }

    private void EnsureKnockbackVisualReady()
    {
        if (knockbackWeaponVisual != null)
            return;

        GameObject generated = new GameObject("KnockbackWeaponVisual");
        generated.transform.SetParent(transform, false);
        SpriteRenderer sr = generated.AddComponent<SpriteRenderer>();
        if (saberVisual != null)
        {
            SpriteRenderer saberSr = saberVisual.GetComponent<SpriteRenderer>();
            if (saberSr != null)
            {
                sr.sprite = knockbackWeaponSprite != null ? knockbackWeaponSprite : saberSr.sprite;
                sr.sortingOrder = saberSr.sortingOrder;
                generated.transform.localScale = saberVisual.transform.localScale * 0.7f;
            }
        }
        if (sr.sprite == null)
        {
            sr.sprite = GetFallbackSprite();
            sr.color = new Color(0.8f, 0.8f, 1f, 1f);
            generated.transform.localScale = knockbackVisualScale;
        }
        else
        {
            generated.transform.localScale = knockbackVisualScale;
        }
        ApplyForegroundSorting(sr, saberSortingOrder);
        knockbackWeaponVisual = generated;
    }

    private void ApplyWeaponVisualScales()
    {
        if (saberVisual != null)
            saberVisual.transform.localScale = saberVisualScale;
        if (rifleVisual != null)
            rifleVisual.transform.localScale = rifleVisualScale;
        if (cannonVisual != null)
            cannonVisual.transform.localScale = cannonVisualScale;
        if (gatlingVisual != null)
            gatlingVisual.transform.localScale = gatlingVisualScale;
        if (shotgunVisual != null)
            shotgunVisual.transform.localScale = shotgunVisualScale;
        if (knockbackWeaponVisual != null)
            knockbackWeaponVisual.transform.localScale = knockbackVisualScale;
    }

    private void EnsureWeaponVisualSorting()
    {
        if (saberVisual != null)
        {
            SpriteRenderer sr = saberVisual.GetComponent<SpriteRenderer>();
            if (sr != null) ApplyForegroundSorting(sr, saberSortingOrder);
        }
        if (rifleVisual != null)
        {
            SpriteRenderer sr = rifleVisual.GetComponent<SpriteRenderer>();
            if (sr != null) ApplyForegroundSorting(sr, 190);
        }
        if (cannonVisual != null)
        {
            SpriteRenderer sr = cannonVisual.GetComponent<SpriteRenderer>();
            if (sr != null) ApplyForegroundSorting(sr, 188);
        }
        if (gatlingVisual != null)
        {
            SpriteRenderer sr = gatlingVisual.GetComponent<SpriteRenderer>();
            if (sr != null) ApplyForegroundSorting(sr, 192);
        }
        if (shotgunVisual != null)
        {
            SpriteRenderer sr = shotgunVisual.GetComponent<SpriteRenderer>();
            if (sr != null) ApplyForegroundSorting(sr, 191);
        }
        if (knockbackWeaponVisual != null)
        {
            SpriteRenderer sr = knockbackWeaponVisual.GetComponent<SpriteRenderer>();
            if (sr != null) ApplyForegroundSorting(sr, saberSortingOrder);
        }
    }

    private void ApplyForegroundSorting(SpriteRenderer renderer, int fallbackOrder)
    {
        if (renderer == null) return;

        Transform owner = transform.parent != null ? transform.parent : transform;
        SpriteRenderer ownerRenderer = owner.GetComponentInChildren<SpriteRenderer>();

        if (ownerRenderer != null)
        {
            renderer.sortingLayerID = ownerRenderer.sortingLayerID;
            renderer.sortingOrder = Mathf.Max(fallbackOrder, ownerRenderer.sortingOrder + 2);
        }
        else
        {
            renderer.sortingOrder = fallbackOrder;
        }
    }

    private static System.Type FindTypeByName(string typeName)
    {
        if (string.IsNullOrEmpty(typeName))
            return null;

        System.Reflection.Assembly[] assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            System.Reflection.Assembly assembly = assemblies[i];
            System.Type directType = assembly.GetType(typeName);
            if (directType != null)
                return directType;

            System.Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch
            {
                continue;
            }

            for (int j = 0; j < types.Length; j++)
            {
                if (string.Equals(types[j].Name, typeName, System.StringComparison.Ordinal))
                    return types[j];
            }
        }

        return null;
    }

    private static Component GetComponentByTypeName(GameObject target, string typeName)
    {
        if (target == null) return null;
        System.Type type = FindTypeByName(typeName);
        if (type == null) return null;
        return target.GetComponent(type);
    }

    private static Component AddComponentByTypeName(GameObject target, string typeName)
    {
        if (target == null) return null;
        System.Type type = FindTypeByName(typeName);
        if (type == null || !typeof(Component).IsAssignableFrom(type)) return null;
        return target.AddComponent(type);
    }

    private static bool HasComponentByTypeName(GameObject target, string typeName)
    {
        return GetComponentByTypeName(target, typeName) != null;
    }

    private static void SetFieldValue(Component target, string fieldName, object value)
    {
        if (target == null || string.IsNullOrEmpty(fieldName)) return;
        System.Reflection.FieldInfo field = target.GetType().GetField(fieldName);
        if (field == null) return;

        if (value == null)
        {
            field.SetValue(target, null);
            return;
        }

        System.Type fieldType = field.FieldType;
        if (fieldType.IsInstanceOfType(value))
        {
            field.SetValue(target, value);
            return;
        }

        try
        {
            object converted = System.Convert.ChangeType(value, fieldType);
            field.SetValue(target, converted);
        }
        catch
        {
            // Keep running even if a field cannot be set.
        }
    }

    private static Sprite ResolvePreferredSprite(Sprite current, params string[] preferredNames)
    {
        Sprite preferred = TryLoadWeaponSprite(preferredNames);
        return preferred != null ? preferred : current;
    }

    private void CacheProjectileSprites()
    {
        rifleProjectileSprite = TryLoadWeaponSprite("Wizard_Bullet_0", "Wizard_Bullet", "Square");
        gatlingProjectileSprite = TryLoadWeaponSprite("Wizard_Bullet_1", "Wizard_Bullet_0", "Wizard_Bullet", "Square");
        cannonProjectileSprite = TryLoadWeaponSprite("PlayerBomb", "Bomb", "Square");
    }

    private void AutoAssignWeaponSprites()
    {
        saberWeaponSprite = ResolvePreferredSprite(saberWeaponSprite, "Lightsaber", "VS_Lightsaber", "Sword");
        rifleWeaponSprite = ResolvePreferredSprite(rifleWeaponSprite, "MachineGun");
        gatlingWeaponSprite = ResolvePreferredSprite(gatlingWeaponSprite, "GatlingGun_Clear");
        shotgunWeaponSprite = ResolvePreferredSprite(shotgunWeaponSprite, "penzi");
        cannonWeaponSprite = ResolvePreferredSprite(cannonWeaponSprite, "Bazooka");
        knockbackWeaponSprite = ResolvePreferredSprite(knockbackWeaponSprite, "VS_ShurikenAlt", "ShurikenAlt", "Shuriken");
    }

    private static Sprite TryLoadWeaponSprite(params string[] names)
    {
        if (names == null || names.Length == 0)
            return null;

        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i];
            if (string.IsNullOrEmpty(name))
                continue;

            Sprite fromResources = Resources.Load<Sprite>(name);
            if (fromResources != null)
                return fromResources;

            fromResources = Resources.Load<Sprite>("Weapons/" + name);
            if (fromResources != null)
                return fromResources;
        }

        return null;
    }

    private void HandleTestModeInput()
    {
        if (allWeaponsSkillActive)
            return;

        if (Input.GetKeyDown(rifleModeKey)) TrySelectWeapon(WeaponTestMode.Rifle);
        if (Input.GetKeyDown(saberModeKey)) TrySelectWeapon(WeaponTestMode.Saber);
        if (Input.GetKeyDown(gatlingModeKey)) TrySelectWeapon(WeaponTestMode.Gatling);
        if (Input.GetKeyDown(knockbackModeKey)) TrySelectWeapon(WeaponTestMode.Knockback);
        if (Input.GetKeyDown(cannonModeKey)) TrySelectWeapon(WeaponTestMode.Cannon);
        if (Input.GetKeyDown(shotgunModeKey)) TrySelectWeapon(WeaponTestMode.Shotgun);
    }

    private void InitializeWeaponProgression()
    {
        if (weaponProgressInitialized)
            return;

        weaponProgressInitialized = true;
        for (int i = 0; i < weaponUnlocked.Length; i++)
        {
            weaponUnlocked[i] = false;
            weaponLevels[i] = 0;
            weaponLevelUpDamageMultipliers[i] = 1f;
        }

        weaponUnlocked[(int)WeaponTestMode.Saber] = true;
        weaponLevels[(int)WeaponTestMode.Saber] = 0;
        testMode = WeaponTestMode.Saber;
    }

    public bool IsWeaponUnlocked(WeaponTestMode mode)
    {
        int index = (int)mode;
        if (index <= 0 || index >= weaponUnlocked.Length)
            return false;
        return weaponUnlocked[index];
    }

    public int GetWeaponLevel(WeaponTestMode mode)
    {
        int index = (int)mode;
        if (index <= 0 || index >= weaponLevels.Length)
            return 0;
        return weaponLevels[index];
    }

    public bool TrySelectWeapon(WeaponTestMode mode)
    {
        if (allWeaponsSkillActive)
            return false;

        if (!IsWeaponUnlocked(mode))
            return false;
        if (testMode == mode)
            return true;

        testMode = mode;
        Debug.Log("Weapon Test Mode: " + mode);
        return true;
    }

    private bool IsWeaponEnabled(WeaponTestMode mode)
    {
        return testMode == mode;
    }

    public bool PurchaseWeapon(WeaponTestMode mode)
    {
        int index = (int)mode;
        if (index <= 0 || index >= weaponUnlocked.Length)
            return false;

        if (!weaponUnlocked[index])
        {
            weaponUnlocked[index] = true;
            weaponLevels[index] = 1;
            return true;
        }

        weaponLevels[index] = Mathf.Max(1, weaponLevels[index] + 1);
        return true;
    }

    public float GetWeaponDamageMultiplier(WeaponTestMode mode)
    {
        int index = (int)mode;
        if (index <= 0 || index >= weaponLevels.Length)
            return 1f;

        int level = Mathf.Max(1, weaponLevels[index]);
        float levelMultiplier = Mathf.Pow(1.5f, level - 1);
        float levelUpMultiplier = index < weaponLevelUpDamageMultipliers.Length
            ? Mathf.Max(1f, weaponLevelUpDamageMultipliers[index])
            : 1f;
        return levelMultiplier * levelUpMultiplier;
    }

    public void ApplyOwnedWeaponLevelUpDamageBonus(float multiplier)
    {
        float clampedMultiplier = Mathf.Max(1f, multiplier);
        if (clampedMultiplier <= 1f)
            return;

        for (int i = 1; i < weaponUnlocked.Length; i++)
        {
            if (!weaponUnlocked[i])
                continue;

            weaponLevelUpDamageMultipliers[i] *= clampedMultiplier;
        }
    }

    public bool TryActivateAllWeaponsSkill(float durationSeconds)
    {
        SyncAllWeaponsCooldownReductionFromShared();

        if (allWeaponsSkillActive)
            return false;
        if (Time.time < allWeaponsSkillNextReadyTime)
            return false;

        float duration = durationSeconds > 0f ? durationSeconds : allWeaponsSkillDuration;
        float effectiveCooldown = GetAllWeaponsSkillCooldownSeconds();
        modeBeforeAllWeaponsSkill = testMode == WeaponTestMode.All ? WeaponTestMode.Saber : testMode;
        testMode = WeaponTestMode.All;
        allWeaponsSkillActive = true;
        allWeaponsSkillEndTime = Time.time + duration;
        allWeaponsSkillNextReadyTime = Time.time + effectiveCooldown;
        Debug.Log($"[SkillCD] Arsenal Overdrive activated. EffectiveCooldown={effectiveCooldown:0.0}s, Upgrades={GetAllWeaponsSkillCooldownUpgradeCount()}/{GetAllWeaponsSkillCooldownUpgradeMaxCount()}");
        return true;
    }

    public bool TryReduceAllWeaponsSkillCooldown()
    {
        SyncAllWeaponsCooldownReductionFromShared();

        if (sharedAllWeaponsSkillCooldownReductionPurchases >= maxAllWeaponsCooldownReductionPurchases)
            return false;

        float oldCooldown = GetAllWeaponsSkillCooldownSeconds();
        sharedAllWeaponsSkillCooldownReductionPurchases = Mathf.Min(
            maxAllWeaponsCooldownReductionPurchases,
            sharedAllWeaponsSkillCooldownReductionPurchases + 1);
        SyncAllWeaponsCooldownReductionFromShared();
        SyncAllWeaponsCooldownReductionToAliveInstances(this);

        float newCooldown = GetAllWeaponsSkillCooldownSeconds();
        float cooldownDelta = Mathf.Max(0f, oldCooldown - newCooldown);
        if (cooldownDelta > 0f && Time.time < allWeaponsSkillNextReadyTime)
            allWeaponsSkillNextReadyTime = Mathf.Max(Time.time, allWeaponsSkillNextReadyTime - cooldownDelta);

        return true;
    }

    public float GetAllWeaponsSkillCooldownSeconds()
    {
        SyncAllWeaponsCooldownReductionFromShared();
        return Mathf.Max(allWeaponsMinCooldownSeconds, allWeaponsSkillBaseCooldown - allWeaponsSkillCooldownReductionSeconds);
    }

    public float GetAllWeaponsSkillRemainingCooldown()
    {
        return Mathf.Max(0f, allWeaponsSkillNextReadyTime - Time.time);
    }

    public float GetAllWeaponsSkillRemainingDuration()
    {
        return allWeaponsSkillActive ? Mathf.Max(0f, allWeaponsSkillEndTime - Time.time) : 0f;
    }

    public int GetAllWeaponsSkillCooldownUpgradeCount()
    {
        return sharedAllWeaponsSkillCooldownInitialized
            ? sharedAllWeaponsSkillCooldownReductionPurchases
            : allWeaponsSkillCooldownReductionPurchases;
    }

    public int GetAllWeaponsSkillCooldownUpgradeMaxCount()
    {
        return Mathf.Max(0, maxAllWeaponsCooldownReductionPurchases);
    }

    public bool IsAllWeaponsSkillActive()
    {
        return allWeaponsSkillActive;
    }

    private void SyncAllWeaponsCooldownReductionFromShared()
    {
        if (!sharedAllWeaponsSkillCooldownInitialized)
            return;

        allWeaponsSkillCooldownReductionPurchases = Mathf.Clamp(
            sharedAllWeaponsSkillCooldownReductionPurchases,
            0,
            maxAllWeaponsCooldownReductionPurchases);

        float maxReduction = Mathf.Max(0f, allWeaponsSkillBaseCooldown - allWeaponsMinCooldownSeconds);
        allWeaponsSkillCooldownReductionSeconds = Mathf.Clamp(
            allWeaponsSkillCooldownReductionPurchases * allWeaponsCooldownReductionStepSeconds,
            0f,
            maxReduction);
    }

    private static void SyncAllWeaponsCooldownReductionToAliveInstances(PlayerAttack source)
    {
        PlayerAttack[] attacks = FindObjectsOfType<PlayerAttack>();
        for (int i = 0; i < attacks.Length; i++)
        {
            PlayerAttack attack = attacks[i];
            if (attack == null || attack == source)
                continue;
            attack.SyncAllWeaponsCooldownReductionFromShared();
        }
    }

    private void UpdateAllWeaponsSkillState()
    {
        if (!allWeaponsSkillActive)
            return;
        if (Time.time < allWeaponsSkillEndTime)
            return;

        allWeaponsSkillActive = false;
        WeaponTestMode restoreMode = modeBeforeAllWeaponsSkill;
        if (!IsWeaponUnlocked(restoreMode))
            restoreMode = WeaponTestMode.Saber;
        testMode = restoreMode;
    }

    private void UpdateSaberAttack(Vector2 aimDirection)
    {
        if (saberVisual == null) return;

        saberAttackDirection = aimDirection.sqrMagnitude > 0.0001f ? aimDirection.normalized : GetFixedHorizontalDirection();

        float targetAngle = Mathf.Atan2(saberAttackDirection.y, saberAttackDirection.x) * Mathf.Rad2Deg;
        if (!saberVisualAngleInitialized)
        {
            saberVisualAngle = saberVisual.transform.eulerAngles.z;
            saberVisualAngleInitialized = true;
        }
        saberVisualAngle = Mathf.MoveTowardsAngle(saberVisualAngle, targetAngle, 900f * Time.deltaTime);
        float baseRadius = 0.8f;
        float currentRadius = baseRadius;

        if (isSaberThrusting)
        {
            saberThrustTimer += Time.deltaTime;
            float fraction = Mathf.Clamp01(saberThrustTimer / saberThrustDuration);
            currentRadius = baseRadius + Mathf.Sin(fraction * Mathf.PI) * saberThrustDistance;

            DamageEnemiesInSaberPath();

            if (saberThrustTimer >= saberThrustDuration)
            {
                isSaberThrusting = false;
                saberThrustTimer = 0f;
                saberHitEnemies.Clear();
            }
        }
        else if (Time.time >= nextSaberTime)
        {
            isSaberThrusting = true;
            saberThrustTimer = 0f;
            saberHitEnemies.Clear();
            nextSaberTime = Time.time + GetEffectiveAttackInterval(1f / saberAttackRate);
        }

        UpdateWeaponTransform(saberVisual, saberVisualAngle, currentRadius);
    }

    private Vector2 GetFixedHorizontalDirection()
    {
        Transform owner = transform.parent != null ? transform.parent : transform;
        float yRotation = owner.eulerAngles.y;
        bool facingLeft = yRotation > 90f && yRotation < 270f;
        return facingLeft ? Vector2.left : Vector2.right;
    }

    private void ApplyWeaponSprites()
    {
        if (saberVisual != null)
        {
            SpriteRenderer sr = saberVisual.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = saberVisual.AddComponent<SpriteRenderer>();
            }
            if (saberWeaponSprite != null)
            {
                sr.sprite = saberWeaponSprite;
                sr.color = Color.white;
            }
        }

        if (rifleVisual != null)
        {
            SpriteRenderer sr = rifleVisual.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = rifleVisual.AddComponent<SpriteRenderer>();
            }
            if (rifleWeaponSprite != null)
            {
                sr.sprite = rifleWeaponSprite;
                sr.color = Color.white;
            }
        }

        if (cannonVisual != null)
        {
            SpriteRenderer sr = cannonVisual.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = cannonVisual.AddComponent<SpriteRenderer>();
            }
            if (cannonWeaponSprite != null)
            {
                sr.sprite = cannonWeaponSprite;
                sr.color = Color.white;
            }
        }

        if (gatlingVisual != null)
        {
            SpriteRenderer sr = gatlingVisual.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = gatlingVisual.AddComponent<SpriteRenderer>();
            }
            if (gatlingWeaponSprite != null)
            {
                sr.sprite = gatlingWeaponSprite;
                sr.color = Color.white;
            }
        }

        if (shotgunVisual != null)
        {
            SpriteRenderer sr = shotgunVisual.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = shotgunVisual.AddComponent<SpriteRenderer>();
            }
            if (shotgunWeaponSprite != null)
            {
                sr.sprite = shotgunWeaponSprite;
                sr.color = Color.white;
            }
        }

        if (knockbackWeaponVisual != null && knockbackWeaponSprite != null)
        {
            SpriteRenderer sr = knockbackWeaponVisual.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = knockbackWeaponSprite;
            }
        }
    }

    private void EnsureSaberVisualReady()
    {
        if (saberVisual == null) return;

        SpriteRenderer sr = saberVisual.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        if (saberWeaponSprite != null)
        {
            sr.sprite = saberWeaponSprite;
        }

        sr.enabled = true;
        sr.color = Color.white;
        if (sr.sortingOrder < saberSortingOrder)
        {
            sr.sortingOrder = saberSortingOrder;
        }
    }

    private void FireCannon(Vector3 targetLocation)
    {
        if (cannonballPrefab == null)
        {
            if (cannonProjectileSprite == null)
                CacheProjectileSprites();

            cannonballPrefab = CreateCannonballTemplate(
                "RuntimeCannonball",
                new Color(0.08f, 0.08f, 0.08f, 1f),
                0.28f,
                cannonProjectileSprite);

            if (cannonballPrefab == null)
                return;
        }

        Vector3 spawnPos = targetLocation + new Vector3(0, 20f, 0);
        GameObject cbObj = Instantiate(cannonballPrefab, spawnPos, Quaternion.identity);
        if (!cbObj.activeSelf)
            cbObj.SetActive(true);

        EnsureProjectileInstanceAppearance(
            cbObj,
            cannonProjectileSprite,
            new Color(0.08f, 0.08f, 0.08f, 1f),
            0.28f,
            230,
            0.28f,
            true);

        if (!HasComponentByTypeName(cbObj, "Cannonball"))
        {
            AddComponentByTypeName(cbObj, "Cannonball");
        }

        Component cb = GetComponentByTypeName(cbObj, "Cannonball");
        if (cb == null)
        {
            Destroy(cbObj);
            return;
        }

        SetFieldValue(cb, "targetPos", targetLocation);
        SetFieldValue(cb, "aoeRadius", cannonAoeRadius);
        SetFieldValue(cb, "minDamage", GetEffectiveDamage(cannonMinDamage, WeaponTestMode.Cannon));
        SetFieldValue(cb, "maxDamage", GetEffectiveDamage(cannonMaxDamage, WeaponTestMode.Cannon));
        SetFieldValue(cb, "boomEffect", hitEffectPref);
        SetFieldValue(cb, "damageCanvas", damageCanvasPref);
    }

    private void UpdateShotgunAttack()
    {
        if (shotgunVisual == null) return;

        RefreshShotgunEnemyCache();

        RefreshShotgunAimCache();

        Vector2 dir = cachedShotgunAimFound ? (cachedShotgunAimPoint - (Vector2)centerPos).normalized : GetFixedHorizontalDirection();
        if (dir.sqrMagnitude < 0.001f)
        {
            dir = GetFixedHorizontalDirection();
        }

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        shotgunVisual.transform.position = centerPos + (Vector3)(dir * 0.32f);
        shotgunVisual.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer sr = shotgunVisual.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.flipY = dir.x < 0f;
        }

        if (!cachedShotgunAimFound || Time.time < nextShotgunTime) return;

        float targetDistance = Vector2.Distance(centerPos, cachedShotgunAimPoint);
        FireShotgunBurst(angle, shotgunVisual.transform.position, targetDistance);
        nextShotgunTime = Time.time + GetEffectiveCooldown(shotgunCooldown);
    }

    private Vector2 GetMouseAimDirection(Vector3 mouseWorldPos)
    {
        Vector2 aimDir = mouseWorldPos - centerPos;
        if (aimDir.sqrMagnitude < 0.0001f)
            return Vector2.right;

        return aimDir.normalized;
    }

    private void TryFireRifleTowardsMouse()
    {
        if (rifleBulletPrefab == null)
            return;

        if (!TryGetMouseWorldPosition(out Vector3 mouseWorldPos))
            return;

        Vector2 fireDirection = mouseWorldPos - centerPos;
        if (fireDirection.sqrMagnitude < 0.0001f)
            return;

        float fireAngle = Mathf.Atan2(fireDirection.y, fireDirection.x) * Mathf.Rad2Deg;
        Vector2 spawnPosition = rifleVisual != null ? (Vector2)rifleVisual.transform.position : (Vector2)centerPos;
        float projectileSpeed = GetEffectiveProjectileSpeed(rifleBulletSpeed);

        GameObject proj = FireProjectile(rifleBulletPrefab, fireAngle, spawnPosition, projectileSpeed);
        

        TryPlayWeapon2FireSfx();

        Component pp = GetComponentByTypeName(proj, "PlayerProjectile");
        SetFieldValue(pp, "lifeTime", GetEffectiveRange(rifleAttackRange) / projectileSpeed);
        SetFieldValue(pp, "minAttack", GetEffectiveDamage(rifleMinDamage, WeaponTestMode.Rifle));
        SetFieldValue(pp, "maxAttack", GetEffectiveDamage(rifleMaxDamage, WeaponTestMode.Rifle));
        SetFieldValue(pp, "hitShakeAmount", rifleHitShakeAmount);
        SetFieldValue(pp, "hitShakeDuration", rifleHitShakeDuration);
        nextRifleTime = Time.time + GetEffectiveAttackInterval(1f / rifleAttackRate);
    }

    private bool TryGetMouseWorldPosition(out Vector3 mouseWorldPos)
    {
        mouseWorldPos = Vector3.zero;

        Camera cam = Camera.main;
        if (cam == null)
            return false;

        Vector3 screenPos = Input.mousePosition;
        if (!cam.orthographic)
        {
            float planeDistance = Mathf.Abs(centerPos.z - cam.transform.position.z);
            screenPos.z = planeDistance;
        }

        mouseWorldPos = cam.ScreenToWorldPoint(screenPos);
        mouseWorldPos.z = centerPos.z;
        return true;
    }

    private bool TryGetNearestEnemyPosition(out Vector2 nearestEnemyPosition)
    {
        RefreshShotgunEnemyCache();

        GameObject[] enemies = cachedShotgunEnemies;
        float bestDistanceSqr = float.MaxValue;
        bool found = false;
        Vector2 bestPosition = Vector2.zero;

        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject enemy = enemies[i];
            if (enemy == null || !enemy.activeInHierarchy)
                continue;

            Vector2 enemyPosition = enemy.transform.position;
            float distanceSqr = ((Vector2)centerPos - enemyPosition).sqrMagnitude;
            if (distanceSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distanceSqr;
                bestPosition = enemyPosition;
                found = true;
            }
        }

        nearestEnemyPosition = bestPosition;
        return found;
    }

    private bool TryGetBestShotgunAimPoint(out Vector2 aimPoint)
    {
        GameObject[] enemies = cachedShotgunEnemies;
        Vector3 mouseWorldPos = centerPos;
        TryGetMouseWorldPosition(out mouseWorldPos);
        Vector2 facingDir = GetMouseAimDirection(mouseWorldPos);
        int bestClusterCount = -1;
        float bestDistanceToPlayer = float.MaxValue;
        Vector2 bestPoint = Vector2.zero;
        bool found = false;

        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject candidateEnemy = enemies[i];
            if (candidateEnemy == null || !candidateEnemy.activeInHierarchy) continue;

            Vector2 candidatePoint = candidateEnemy.transform.position;
            Vector2 candidateDir = (candidatePoint - (Vector2)centerPos).normalized;
            if (candidateDir.sqrMagnitude < 0.0001f || Vector2.Dot(candidateDir, facingDir) <= 0f)
                continue;

            float distanceToPlayer = Vector2.Distance(centerPos, candidatePoint);
            if (distanceToPlayer > shotgunRange) continue;

            int clusterCount = 0;
            for (int j = 0; j < enemies.Length; j++)
            {
                GameObject nearbyEnemy = enemies[j];
                if (nearbyEnemy == null || !nearbyEnemy.activeInHierarchy) continue;

                if (Vector2.Distance(candidatePoint, nearbyEnemy.transform.position) <= shotgunClusterRadius)
                {
                    clusterCount++;
                }
            }

            if (!found || clusterCount > bestClusterCount || (clusterCount == bestClusterCount && distanceToPlayer < bestDistanceToPlayer))
            {
                found = true;
                bestClusterCount = clusterCount;
                bestDistanceToPlayer = distanceToPlayer;
                bestPoint = candidatePoint;
            }
        }

        aimPoint = bestPoint;
        return found;
    }

    private void RefreshShotgunAimCache()
    {
        if (Time.time < nextShotgunAimRefreshTime)
            return;

        cachedShotgunAimFound = TryGetBestShotgunAimPoint(out cachedShotgunAimPoint);
        nextShotgunAimRefreshTime = Time.time + Mathf.Max(0.03f, shotgunAimRefreshInterval);
    }

    private void RefreshShotgunEnemyCache()
    {
        if (Time.time < nextShotgunEnemyRefreshTime && cachedShotgunEnemies != null)
            return;

        cachedShotgunEnemies = GameObject.FindGameObjectsWithTag("Enemy");
        nextShotgunEnemyRefreshTime = Time.time + Mathf.Max(0.05f, shotgunEnemyRefreshInterval);
    }

    private void FireShotgunBurst(float centerAngle, Vector2 spawnPos, float targetDistance)
    {
        TryPlayWeapon6FireSfx();
        GameObject pelletPrefab = shotgunBulletPrefab != null ? shotgunBulletPrefab : rifleBulletPrefab;
        if (pelletPrefab == null) return;

        int pelletCount = Mathf.Max(1, shotgunPelletCount);
        float spreadHalf = shotgunSpreadAngle * 0.5f;
        float effectiveShotgunRange = GetEffectiveRange(shotgunRange);
        float effectiveShotgunBulletSpeed = GetEffectiveProjectileSpeed(shotgunBulletSpeed);
        float normalizedDistance = effectiveShotgunRange > 0.01f ? Mathf.Clamp01(targetDistance / effectiveShotgunRange) : 1f;
        float distanceMultiplier = Mathf.Lerp(1.5f, 0.5f, normalizedDistance);
        int scaledMinDamage = Mathf.Max(1, Mathf.RoundToInt(shotgunMinDamage * distanceMultiplier));
        int scaledMaxDamage = Mathf.Max(scaledMinDamage + 1, Mathf.RoundToInt(shotgunMaxDamage * distanceMultiplier));

        for (int i = 0; i < pelletCount; i++)
        {
            float t = pelletCount == 1 ? 0.5f : (float)i / (pelletCount - 1);
            float pelletAngle = centerAngle + Mathf.Lerp(-spreadHalf, spreadHalf, t);

            GameObject proj = FireProjectile(pelletPrefab, pelletAngle, spawnPos, effectiveShotgunBulletSpeed);
            if (proj == null) continue;

            PlayerProjectile projectile = proj.GetComponent<PlayerProjectile>();
            if (projectile == null)
                projectile = proj.AddComponent<PlayerProjectile>();

            projectile.lifeTime = effectiveShotgunRange / effectiveShotgunBulletSpeed;
            projectile.minAttack = GetEffectiveDamage(scaledMinDamage, WeaponTestMode.Shotgun);
            projectile.maxAttack = Mathf.Max(projectile.minAttack + 1, GetEffectiveDamage(scaledMaxDamage, WeaponTestMode.Shotgun));
            projectile.isPiercing = false;
            projectile.knockbackForce = shotgunKnockbackForce;
            projectile.projectileTint = shotgunProjectileColor;
            projectile.hitShakeAmount = shotgunHitShakeAmount;
            projectile.hitShakeDuration = shotgunHitShakeDuration;
        }
    }

    private void ApplyGlobalDamageMultiplierOnce()
    {
        if (damageMultiplierApplied)
            return;

        saberMinAttack = ScaleDamageStat(saberMinAttack);
        saberMaxAttack = ScaleDamageStat(saberMaxAttack);
        rifleMinDamage = ScaleDamageStat(rifleMinDamage);
        rifleMaxDamage = ScaleDamageStat(rifleMaxDamage);
        cannonMinDamage = ScaleDamageStat(cannonMinDamage);
        cannonMaxDamage = ScaleDamageStat(cannonMaxDamage);
        gatlingMinDamage = ScaleDamageStat(gatlingMinDamage);
        gatlingMaxDamage = ScaleDamageStat(gatlingMaxDamage);
        shotgunMinDamage = ScaleDamageStat(shotgunMinDamage);
        shotgunMaxDamage = ScaleDamageStat(shotgunMaxDamage);
        knockbackMinDamage = ScaleDamageStat(knockbackMinDamage);
        knockbackMaxDamage = ScaleDamageStat(knockbackMaxDamage);

        damageMultiplierApplied = true;
    }

    public void ApplyShopCombatModifier(float damageMultiplier, float attackSpeedMultiplier, float projectileSpeedMultiplier, float rangeMultiplier, float cooldownMultiplier)
    {
        if (damageMultiplier > 0f)
            shopDamageMultiplier *= damageMultiplier;
        if (attackSpeedMultiplier > 0f)
            shopAttackSpeedMultiplier *= attackSpeedMultiplier;
        if (projectileSpeedMultiplier > 0f)
            shopProjectileSpeedMultiplier *= projectileSpeedMultiplier;
        if (rangeMultiplier > 0f)
            shopRangeMultiplier *= rangeMultiplier;
        if (cooldownMultiplier > 0f)
            shopCooldownMultiplier *= cooldownMultiplier;
    }

    public float GetDamageMultiplierValue()
    {
        return shopDamageMultiplier;
    }

    public float GetAttackSpeedMultiplierValue()
    {
        return shopAttackSpeedMultiplier;
    }

    public float GetProjectileSpeedMultiplierValue()
    {
        return shopProjectileSpeedMultiplier;
    }

    public float GetRangeMultiplierValue()
    {
        return shopRangeMultiplier;
    }

    public float GetCooldownMultiplierValue()
    {
        return shopCooldownMultiplier;
    }

    public float GetEffectiveWeaponCooldownSeconds(WeaponTestMode mode)
    {
        switch (mode)
        {
            case WeaponTestMode.Saber:
                return GetEffectiveAttackInterval(1f / saberAttackRate);
            case WeaponTestMode.Rifle:
                return GetEffectiveAttackInterval(1f / rifleAttackRate);
            case WeaponTestMode.Gatling:
                return GetEffectiveAttackInterval(1f / gatlingAttackRate);
            case WeaponTestMode.Knockback:
                return GetEffectiveCooldown(knockbackHitCooldown);
            case WeaponTestMode.Cannon:
                return GetEffectiveCooldown(cannonCooldown);
            case WeaponTestMode.Shotgun:
                return GetEffectiveCooldown(shotgunCooldown);
            default:
                return 0f;
        }
    }

    private float GetEffectiveAttackRate(float baseRate)
    {
        return Mathf.Max(0.01f, baseRate * shopAttackSpeedMultiplier / shopCooldownMultiplier);
    }

    private float GetEffectiveAttackInterval(float baseInterval)
    {
        return Mathf.Max(0.01f, baseInterval * shopCooldownMultiplier / shopAttackSpeedMultiplier);
    }

    private float GetEffectiveCooldown(float baseCooldown)
    {
        return Mathf.Max(0.01f, baseCooldown * shopCooldownMultiplier / shopAttackSpeedMultiplier);
    }

    private float GetEffectiveProjectileSpeed(float baseSpeed)
    {
        return Mathf.Max(0.01f, baseSpeed * shopProjectileSpeedMultiplier);
    }

    private float GetEffectiveRange(float baseRange)
    {
        return Mathf.Max(0.01f, baseRange * shopRangeMultiplier);
    }

    private int GetEffectiveDamage(int baseDamage)
    {
        return GetEffectiveDamage(baseDamage, testMode);
    }

    private int GetEffectiveDamage(int baseDamage, WeaponTestMode mode)
    {
        float weaponMultiplier = GetWeaponDamageMultiplier(mode);
        float damage = baseDamage * shopDamageMultiplier * weaponMultiplier;
        if (mode == WeaponTestMode.Knockback)
            damage *= knockbackDamageScale;
        return Mathf.Max(1, Mathf.RoundToInt(damage));
    }

    private int ScaleDamageStat(int value)
    {
        return Mathf.Max(1, Mathf.RoundToInt(value * globalDamageMultiplier));
    }

    private void DamageEnemiesInSaberPath()
    {
        if (saberVisual == null) return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(saberVisual.transform.position, saberHitRadius);
        foreach (Collider2D hit in hits)
        {
            if (hit.CompareTag("Enemy") && !saberHitEnemies.Contains(hit))
            {
                saberHitEnemies.Add(hit);
                ITakenDamage enemy = hit.GetComponent<ITakenDamage>();
                if (enemy != null && !enemy.isAttack)
                {
                    int dmg = Random.Range(
                        GetEffectiveDamage(saberMinAttack, WeaponTestMode.Saber),
                        Mathf.Max(GetEffectiveDamage(saberMinAttack, WeaponTestMode.Saber) + 1, GetEffectiveDamage(saberMaxAttack, WeaponTestMode.Saber)));
                    enemy.TakenDamage(dmg);
                    TryPlayWeapon1HitSfx();
                    CameraController.ShakeGlobal(saberHitShakeAmount, saberHitShakeDuration);

                    if (hitEffectPref != null) Instantiate(hitEffectPref, hit.transform.position, Quaternion.identity);
                    if (damageCanvasPref != null)
                    {
                        DamageNum damagable = Instantiate(damageCanvasPref, hit.transform.position, Quaternion.identity).GetComponent<DamageNum>();
                        damagable.ShowDamage(dmg);
                    }
                }
            }
        }
    }

    private void UpdateKnockbackWeapon()
    {
        if (knockbackWeaponVisual == null) return;

        knockbackAngle += GetEffectiveAttackRate(knockbackRotationSpeed) * Time.deltaTime;
        if (knockbackAngle > 360f) knockbackAngle -= 360f;

        float rad = knockbackAngle * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        knockbackWeaponVisual.transform.position = centerPos + (Vector3)(dir * knockbackOrbitRadius);
        knockbackWeaponVisual.transform.rotation = Quaternion.Euler(0f, 0f, knockbackAngle + 90f);

        Collider2D[] hits = Physics2D.OverlapCircleAll(knockbackWeaponVisual.transform.position, knockbackHitRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (!hit.CompareTag("Enemy")) continue;
            if (IsBossCollider(hit)) continue;

            float lastHitTime;
            if (knockbackLastHitTime.TryGetValue(hit, out lastHitTime) && Time.time - lastHitTime < GetEffectiveCooldown(knockbackHitCooldown))
            {
                continue;
            }

            ITakenDamage enemy = hit.GetComponent<ITakenDamage>();
            if (enemy != null && !enemy.isAttack)
            {
                int dmg = Random.Range(
                    GetEffectiveDamage(knockbackMinDamage, WeaponTestMode.Knockback),
                    Mathf.Max(GetEffectiveDamage(knockbackMinDamage, WeaponTestMode.Knockback) + 1, GetEffectiveDamage(knockbackMaxDamage, WeaponTestMode.Knockback)));
                enemy.TakenDamage(dmg);
                TryPlayWeapon4HitSfx();
                CameraController.ShakeGlobal(knockbackHitShakeAmount, knockbackHitShakeDuration);

                Vector2 pushDir = ((Vector2)hit.transform.position - (Vector2)centerPos).normalized;
                ApplyStrongEnemyKnockback(hit, pushDir, knockbackPushDistance);

                if (hitEffectPref != null)
                {
                    Instantiate(hitEffectPref, hit.transform.position, Quaternion.identity);
                }

                if (damageCanvasPref != null)
                {
                    DamageNum damagable = Instantiate(damageCanvasPref, hit.transform.position, Quaternion.identity).GetComponent<DamageNum>();
                    damagable.ShowDamage(dmg);
                }

                knockbackLastHitTime[hit] = Time.time;
            }
        }
    }

    private static bool IsBossCollider(Collider2D hit)
    {
        if (hit == null) return false;
        return hit.GetComponentInParent<Vampire.BossMonster>() != null;
    }

    private static void ApplyStrongEnemyKnockback(Collider2D hit, Vector2 pushDir, float pushDistance)
    {
        if (hit == null) return;
        if (pushDir.sqrMagnitude < 0.0001f) pushDir = Vector2.right;
        pushDir.Normalize();

        if (IsBossCollider(hit))
            return;

        Vampire.Monster vampireMonster = hit.GetComponentInParent<Vampire.Monster>();
        if (vampireMonster != null)
        {
            vampireMonster.Knockback(pushDir * (pushDistance * 12f));
            vampireMonster.transform.position += (Vector3)(pushDir * pushDistance * 0.25f);
            return;
        }

        Rigidbody2D enemyRb = hit.attachedRigidbody;
        if (enemyRb != null)
        {
            enemyRb.velocity = Vector2.zero;
            enemyRb.AddForce(pushDir * (pushDistance * 18f), ForceMode2D.Impulse);
            enemyRb.transform.position += (Vector3)(pushDir * pushDistance * 0.18f);
            return;
        }

        hit.transform.position = (Vector2)hit.transform.position + pushDir * pushDistance;
    }

    private void UpdateWeaponTransform(GameObject weapon, float angle, float radius)
    {
        if (weapon == null) return;

        float rad = angle * Mathf.Deg2Rad;
        Vector2 offset = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
        weapon.transform.position = centerPos + (Vector3)offset;

        weapon.transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private GameObject FireProjectile(GameObject prefab, float angle, Vector2 initPosition, float flySpeed = 10f)
    {
        if (prefab == null)
            return null;

        GameObject proj = Instantiate(prefab, initPosition, Quaternion.Euler(0, 0, angle));
        if (!proj.activeSelf)
            proj.SetActive(true);

        Sprite projectileSprite = rifleProjectileSprite;
        Color fallbackColor = new Color(1f, 0.62f, 0.2f, 1f);
        float colliderRadius = 0.14f;
        float defaultScale = 0.28f;
        if (prefab == gatlingBulletPrefab)
        {
            projectileSprite = gatlingProjectileSprite;
            fallbackColor = new Color(1f, 0.85f, 0.35f, 1f);
            colliderRadius = 0.1f;
            defaultScale = 0.24f;
        }
        else if (prefab == shotgunBulletPrefab)
        {
            fallbackColor = shotgunProjectileColor;
            colliderRadius = 0.13f;
            defaultScale = 0.27f;
        }

        EnsureProjectileInstanceAppearance(
            proj,
            projectileSprite,
            fallbackColor,
            colliderRadius,
            250,
            defaultScale,
            true);

        PlayerProjectile projectile = proj.GetComponent<PlayerProjectile>();
        if (projectile == null)
            projectile = proj.AddComponent<PlayerProjectile>();

        projectile.speed = flySpeed;
        projectile.hitEffect = hitEffectPref;
        projectile.damageCanvas = damageCanvasPref;
        return proj;
    }

    public Transform GetClosestEnemy(float maxRange)
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        Transform closest = null;
        float minDistance = maxRange;

        foreach (GameObject enemy in enemies)
        {
            if (enemy.activeInHierarchy)
            {
                float dist = Vector2.Distance(centerPos, enemy.transform.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    closest = enemy.transform;
                }
            }
        }
        return closest;
    }
}
