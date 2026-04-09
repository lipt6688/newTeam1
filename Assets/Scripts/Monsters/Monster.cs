using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Vampire
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Monster : IDamageable, ISpatialHashGridClient, ITakenDamage
    {
        public bool isAttack { get; set; }

        public void TakenDamage(int _amount)
        {
            if (isAttack) return;
            isAttack = true;
            StartCoroutine(ResetAttackCo());
            CameraController.ShakeGlobal(0.22f);
            this.TakeDamage((float)_amount, Vector2.zero);
        }

        private IEnumerator ResetAttackCo()
        {
            yield return new WaitForSeconds(0.2f);
            isAttack = false;
        }

        [SerializeField] protected Material defaultMaterial, whiteMaterial, dissolveMaterial;
        [SerializeField] protected ParticleSystem deathParticles;
        [SerializeField] protected GameObject shadow;
        protected BoxCollider2D monsterHitbox;
        protected CircleCollider2D monsterLegsCollider;
        protected int monsterIndex;
        protected MonsterBlueprint monsterBlueprint;
        protected SpriteAnimator monsterSpriteAnimator;
        protected SpriteRenderer monsterSpriteRenderer;
        protected ZPositioner zPositioner;
        protected float currentHealth;  // 琛€閲?
        protected float maxHealth;
        protected EntityManager entityManager;  // 鎬墿姹?
        protected Character playerCharacter;  // 瑙掕壊
        protected Rigidbody2D rb;
        protected int currWalkSequenceFrame = 0;
        protected bool knockedBack = false;
        protected Coroutine hitAnimationCoroutine = null;
        protected Coroutine attackAnimationCoroutine;
        protected bool alive = true;
        protected bool trapConsumed;
        protected bool kingCityCalmActive;
        protected bool kingCityCalmWander;
        protected Vector2 kingCityWanderDirection;
        protected float nextKingCityWanderChangeTime;
        protected Transform centerTransform;
        [SerializeField] private float grassKingCenterSnapHalfWidth = 0.75f;
        [SerializeField, Range(0.2f, 1.2f)] private float grassKingHitboxWidthScale = 0.38f;
        [SerializeField, Range(0.2f, 1.2f)] private float grassKingHitboxHeightScale = 0.48f;
        [SerializeField, Range(0f, 0.4f)] private float grassKingHitboxSideOffsetScale = 0.14f;
        [SerializeField, Min(0.2f)] private float grassKingHitboxMaxWorldWidth = 1.35f;
        [SerializeField, Min(0.2f)] private float grassKingHitboxMaxWorldHeight = 1.15f;
        private bool isGrassKingBoss;
        private float grassKingSideOffsetX;
        private float grassKingBaseOffsetY;
        private bool stealthAmbushActive;
        private float stealthRevealDistance;
        private float stealthBurstSpeed;
        private RigidbodyConstraints2D stealthAmbushSavedConstraints;
        private bool stealthAmbushPositionFrozen;
        private Color stealthAmbushBaseColor = Color.white;
        private bool stealthAmbushHasBaseColor;
        private bool stealthAmbushLifetimeFlag;
        /// <summary>本轮生成是否Roll到过伏击潜伏（用于结算爆炸等，与 reveal 后 stealthAmbushActive 无关）。</summary>
        public bool IsStealthAmbushSpawn => stealthAmbushLifetimeFlag;
        /// <summary>伏击待机：半透明埋伏，不完全隐身（过低会几乎看不见）。</summary>
        private const float AmbushLurkAlpha = 0.52f;
        private const float StealthHpMinRef = 10f;
        private const float StealthHpMaxRef = 260f;
        private const float StealthMoveMinRef = 0.35f;
        private const float StealthMoveMaxRef = 5f;
        public Transform CenterTransform { get => centerTransform; }
        public UnityEvent<Monster> OnKilled { get; } = new UnityEvent<Monster>();
        public float HP => currentHealth;
        public float MaxHP => maxHealth;

        public void ApplyWorldLevelHealth(float hpBuff = 0f, bool refillHealth = true)
        {
            if (monsterBlueprint == null)
                return;

            float baseHealth = Mathf.Max(1f, monsterBlueprint.hp + hpBuff);
            maxHealth = WorldLevelRuntime.ScaleHealth(baseHealth);
            if (refillHealth || currentHealth > maxHealth)
                currentHealth = maxHealth;
        }

        // Spatial Hash Grid Client Interface
        public Vector2 Position => transform.position;
        public Vector2 Size => monsterLegsCollider.bounds.size;
        public Dictionary<int, int> ListIndexByCellIndex { get; set; }
        public int QueryID { get; set; } = -1;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            monsterLegsCollider = GetComponent<CircleCollider2D>();
            monsterSpriteAnimator = GetComponentInChildren<SpriteAnimator>();
            monsterSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
            zPositioner = gameObject.AddComponent<ZPositioner>();
            monsterHitbox = monsterSpriteRenderer.gameObject.AddComponent<BoxCollider2D>();
            monsterHitbox.isTrigger = false;
        monsterHitbox.gameObject.tag = "Enemy"; // For old weapon systems
        var proxy = monsterHitbox.gameObject.AddComponent<DamageableProxy>();
        proxy.target = this;
        }

        public virtual void Init(EntityManager entityManager, Character playerCharacter)
        {
            this.entityManager = entityManager;
            this.playerCharacter = playerCharacter;
            zPositioner.Init(playerCharacter.transform);
        }

        public virtual void Setup(int monsterIndex, Vector2 position, MonsterBlueprint monsterBlueprint, float hpBuff = 0)
        {
            this.monsterIndex = monsterIndex;
            this.monsterBlueprint = monsterBlueprint;
            rb.position = position;
            transform.position = position;
            // Reset health to max
            float baseHealth = Mathf.Max(1f, monsterBlueprint.hp + hpBuff);
            currentHealth = WorldLevelRuntime.ScaleHealth(baseHealth);
            maxHealth = currentHealth;
            // Toggle alive flag on
            alive = true;
            trapConsumed = false;
            stealthAmbushActive = false;
            stealthAmbushLifetimeFlag = false;
            stealthAmbushHasBaseColor = false;
            kingCityCalmActive = false;
            // Add to list of living monsters
            entityManager.LivingMonsters.Add(this);
            // Initialize the animator
            monsterSpriteAnimator.Init(monsterBlueprint.walkSpriteSequence, monsterBlueprint.walkFrameTime, true);
            // Start and reset animation
            monsterSpriteAnimator.StartAnimating(true);
            float visualScale = Mathf.Max(0.01f, monsterBlueprint.visualScale);
            if (monsterSpriteRenderer != null)
            {
                monsterSpriteRenderer.transform.localScale = new Vector3(visualScale, visualScale, 1f);
                Color vis = monsterSpriteRenderer.color;
                vis.a = 1f;
                monsterSpriteRenderer.color = vis;
            }
            // Ensure colliders are enabled and sized correctly
            monsterHitbox.enabled = true;
            monsterHitbox.size = monsterSpriteRenderer.bounds.size / visualScale;
            monsterHitbox.offset = Vector2.zero;
            monsterLegsCollider.radius = monsterHitbox.size.x/2.5f;
            isGrassKingBoss = false;
            grassKingSideOffsetX = 0f;
            grassKingBaseOffsetY = 0f;

            if (IsFireKingBossBlueprint(monsterBlueprint))
            {
                monsterHitbox.size = new Vector2(monsterHitbox.size.x * 0.25f, monsterHitbox.size.y * 0.333f);
                monsterHitbox.offset = Vector2.zero;
                monsterLegsCollider.radius *= 0.65f;
                IgnoreCollisionWithPlayer();
            }
            else if (IsGrassKingBossBlueprint(monsterBlueprint))
            {
                float scaledWidth = monsterHitbox.size.x * Mathf.Clamp(grassKingHitboxWidthScale, 0.08f, 1.2f);
                float scaledHeight = monsterHitbox.size.y * Mathf.Clamp(grassKingHitboxHeightScale, 0.08f, 1.2f);
                monsterHitbox.size = new Vector2(
                    Mathf.Min(scaledWidth, Mathf.Max(0.2f, grassKingHitboxMaxWorldWidth)),
                    Mathf.Min(scaledHeight, Mathf.Max(0.2f, grassKingHitboxMaxWorldHeight)));
                isGrassKingBoss = true;
                grassKingSideOffsetX = monsterHitbox.size.x * Mathf.Clamp(grassKingHitboxSideOffsetScale, 0f, 0.4f);
                grassKingBaseOffsetY = 0f;
                monsterHitbox.offset = new Vector2(-grassKingSideOffsetX, grassKingBaseOffsetY);
            }
            else if (IsIceKingBossBlueprint(monsterBlueprint))
            {
                monsterHitbox.size *= 0.5f;
                monsterHitbox.offset = Vector2.zero;
            }
            else if (IsDragonWarriorInjectedBlueprint(monsterBlueprint))
            {
                monsterHitbox.size = new Vector2(monsterHitbox.size.x * 0.2f, monsterHitbox.size.y * 0.26f);
                monsterHitbox.offset = Vector2.zero;
                monsterHitbox.isTrigger = true;
                monsterLegsCollider.radius = Mathf.Max(0.1f, monsterHitbox.size.x * 0.18f);
                monsterLegsCollider.offset = Vector2.zero;
            }
            else if (IsFantasySpritesInjectedBlueprint(monsterBlueprint))
            {
                monsterHitbox.size *= (2f / 7f);
                if (IsMushroomOrGoblinBlueprint(monsterBlueprint))
                    monsterHitbox.size = new Vector2(monsterHitbox.size.x * 0.5f, monsterHitbox.size.y);
                monsterHitbox.offset = Vector2.zero;
            }

            centerTransform = (new GameObject("Center Transform")).transform;
            centerTransform.SetParent(transform);
            centerTransform.position = transform.position;
            // Set the drag based on acceleration and movespeed
            float spd = Random.Range(monsterBlueprint.movespeed-0.1f, monsterBlueprint.movespeed+0.1f);
            rb.drag = monsterBlueprint.acceleration / (spd * spd);
            // Reset the velocity
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            stealthAmbushPositionFrozen = false;
            StopAllCoroutines();
        }

        /// <summary>
        /// Called after Setup from EntityManager. Low HP + fast monsters get higher ambush chance.
        /// </summary>
        public bool TryConfigureStealthAmbush()
        {
            if (this is BossMonster)
                return false;
            if (!(this is MeleeMonster))
                return false;
            if (monsterBlueprint == null || playerCharacter == null)
                return false;

            float baseHp = Mathf.Max(1f, monsterBlueprint.hp);
            float hpT = Mathf.InverseLerp(StealthHpMinRef, StealthHpMaxRef, baseHp);
            float spdT = Mathf.InverseLerp(StealthMoveMinRef, StealthMoveMaxRef, monsterBlueprint.movespeed);
            float p = Mathf.Clamp01(0.30f + (1f - hpT) * 0.48f + spdT * 0.38f);
            if (Random.value > p)
                return false;

            stealthAmbushActive = true;
            stealthAmbushLifetimeFlag = true;
            // ~4–5 grid cells at runtime tile scale (~0.72): keep reveal inside/near screen.
            stealthRevealDistance = Mathf.Clamp(Mathf.Lerp(4.4f, 3.0f, spdT), 2.6f, 4.8f);
            stealthBurstSpeed = Mathf.Clamp(monsterBlueprint.movespeed * 4.75f, 7f, 21f);
            ApplyStealthAmbushVisuals(true);
            if (monsterSpriteAnimator != null)
                monsterSpriteAnimator.StopAnimating(true);
            return true;
        }

        private void ApplyStealthAmbushVisuals(bool lurking)
        {
            if (monsterSpriteRenderer != null)
            {
                if (lurking)
                {
                    if (!stealthAmbushHasBaseColor)
                    {
                        stealthAmbushBaseColor = monsterSpriteRenderer.color;
                        stealthAmbushBaseColor.a = 1f;
                        stealthAmbushHasBaseColor = true;
                    }
                    Color c = stealthAmbushBaseColor;
                    c.a = AmbushLurkAlpha;
                    c.r *= 0.94f;
                    c.g *= 0.96f;
                    c.b *= 0.98f;
                    monsterSpriteRenderer.color = c;
                }
                else
                {
                    stealthAmbushHasBaseColor = false;
                    Color c = stealthAmbushBaseColor;
                    c.a = 1f;
                    monsterSpriteRenderer.color = c;
                }
            }
            if (shadow != null)
                shadow.SetActive(true);
            if (monsterHitbox != null)
                monsterHitbox.enabled = !lurking;
            if (monsterLegsCollider != null)
                monsterLegsCollider.enabled = !lurking;

            if (!lurking && monsterBlueprint != null && monsterSpriteRenderer != null)
            {
                float v = Mathf.Max(0.01f, monsterBlueprint.visualScale);
                monsterSpriteRenderer.transform.localScale = new Vector3(v, v, 1f);
            }

            if (rb != null)
            {
                if (lurking)
                {
                    if (!stealthAmbushPositionFrozen)
                        stealthAmbushSavedConstraints = rb.constraints;
                    rb.constraints = RigidbodyConstraints2D.FreezePosition | RigidbodyConstraints2D.FreezeRotation;
                    stealthAmbushPositionFrozen = true;
                    rb.velocity = Vector2.zero;
                    rb.angularVelocity = 0f;
                }
                else if (stealthAmbushPositionFrozen)
                {
                    rb.constraints = stealthAmbushSavedConstraints;
                    stealthAmbushPositionFrozen = false;
                }
            }
        }

        private void RevealStealthAmbush()
        {
            if (!stealthAmbushActive)
                return;

            stealthAmbushActive = false;
            ApplyStealthAmbushVisuals(false);
            CameraController.ShakeGlobal(0.14f);
            PlayAttackAnimationIfAvailable(0.14f);

            if (monsterSpriteAnimator != null)
                monsterSpriteAnimator.StartAnimating(true);

            if (rb != null && playerCharacter != null)
            {
                Vector2 dir = (Vector2)playerCharacter.transform.position - rb.position;
                if (dir.sqrMagnitude < 0.0001f)
                    dir = Random.insideUnitCircle.normalized;
                else
                    dir.Normalize();
                rb.velocity = dir * stealthBurstSpeed;
            }
        }

        /// <summary>Whether foreground cover tiles sit between the hero and this monster (for ranged peek AI).</summary>
        protected bool PlayerToSelfBlockedByForegroundCover()
        {
            if (entityManager == null || playerCharacter == null || rb == null)
                return false;
            return entityManager.HasForegroundCoverBetween(playerCharacter.transform.position, rb.position);
        }

        /// <summary>Stable ~50% per spawn: same monsterIndex + position always matches.</summary>
        protected static bool StableRangedSkirmishArchetype(int monsterIndex, Vector2 spawnPosition)
        {
            unchecked
            {
                int ix = Mathf.RoundToInt(spawnPosition.x * 64f);
                int iy = Mathf.RoundToInt(spawnPosition.y * 64f);
                uint h = (uint)(monsterIndex * 374761393 + ix * 668265263 + iy * 1274126177);
                return (h & 1u) == 0u;
            }
        }

        /// <summary>Foreground decoration **or** world obstacles (wild walls / rivers) for guerrilla pattern.</summary>
        protected bool UseRangedGuerrillaCover(bool skirmishArchetype)
        {
            if (PlayerToSelfBlockedByForegroundCover())
                return true;
            if (!skirmishArchetype || entityManager == null || playerCharacter == null || rb == null)
                return false;
            return entityManager.HasWorldObstacleBetween(playerCharacter.transform.position, rb.position);
        }

        protected bool BlockedByStealthAmbush()
        {
            if (!stealthAmbushActive)
                return false;
            if (rb != null)
                rb.velocity = Vector2.zero;
            if (entityManager != null && entityManager.Grid != null)
                entityManager.Grid.UpdateClient(this);
            return true;
        }

        private static bool IsFireKingBossBlueprint(MonsterBlueprint blueprint)
        {
            if (blueprint == null)
                return false;
            if (!(blueprint is BossMonsterBlueprint))
                return false;
            return blueprint.homeWorld == MonsterWorldKind.Fire;
        }

        private static bool IsIceKingBossBlueprint(MonsterBlueprint blueprint)
        {
            if (blueprint == null)
                return false;
            if (!(blueprint is BossMonsterBlueprint))
                return false;
            return blueprint.homeWorld == MonsterWorldKind.Ice;
        }

        private static bool IsGrassKingBossBlueprint(MonsterBlueprint blueprint)
        {
            if (blueprint == null)
                return false;
            if (!(blueprint is BossMonsterBlueprint))
                return false;
            return blueprint.homeWorld == MonsterWorldKind.Grass;
        }

        private static bool IsFantasySpritesInjectedBlueprint(MonsterBlueprint blueprint)
        {
            if (blueprint == null || string.IsNullOrEmpty(blueprint.name))
                return false;
            if (!blueprint.name.EndsWith("_Injected"))
                return false;
            if (blueprint.name == "Bat_Injected" || blueprint.name == "Wizard_Injected")
                return false;
            if (IsDragonWarriorInjectedBlueprint(blueprint))
                return false;
            return true;
        }

        private static bool IsMushroomOrGoblinBlueprint(MonsterBlueprint blueprint)
        {
            if (blueprint == null || string.IsNullOrEmpty(blueprint.name))
                return false;

            string n = blueprint.name.ToLowerInvariant();
            return n.Contains("mushroom") || n.Contains("goblin");
        }

        private static bool IsDragonWarriorInjectedBlueprint(MonsterBlueprint blueprint)
        {
            if (blueprint == null)
                return false;

            string configuredName = blueprint.name ?? string.Empty;
            string assetName = ((Object)blueprint).name ?? string.Empty;
            string key = (configuredName + "|" + assetName).ToLowerInvariant();
            return key.Contains("dragonwarrior_injected");
        }

        private void IgnoreCollisionWithPlayer()
        {
            if (playerCharacter == null)
                return;

            Collider2D[] playerColliders = playerCharacter.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < playerColliders.Length; i++)
            {
                Collider2D playerCol = playerColliders[i];
                if (playerCol == null)
                    continue;
                if (monsterLegsCollider != null)
                    Physics2D.IgnoreCollision(monsterLegsCollider, playerCol, true);
                if (monsterHitbox != null)
                    Physics2D.IgnoreCollision(monsterHitbox, playerCol, true);
            }
        }

        public virtual void FallIntoTrap(Vector2 trapCenter, float scatter = 0.65f)
        {
            if (!alive || trapConsumed)
                return;

            trapConsumed = true;
            alive = false;

            StopAllCoroutines();
            if (monsterHitbox != null)
                monsterHitbox.enabled = false;
            if (monsterLegsCollider != null)
                monsterLegsCollider.enabled = false;

            if (entityManager != null)
                entityManager.LivingMonsters.Remove(this);

            DropLootNear(trapCenter, scatter);

            OnKilled.Invoke(this);
            OnKilled.RemoveAllListeners();

            if (entityManager != null)
                entityManager.DespawnMonster(monsterIndex, this, true);
            else
                Destroy(gameObject);
        }

        private void DropLootNear(Vector2 center, float scatter)
        {
            if (entityManager == null || monsterBlueprint == null)
                return;

            if (monsterBlueprint.gemLootTable.TryDropLoot(out GemType gemType))
                entityManager.SpawnExpGem(center + Random.insideUnitCircle * scatter, gemType);
            if (monsterBlueprint.coinLootTable.TryDropLoot(out CoinType coinType))
            {
                entityManager.SpawnCoin(center + Random.insideUnitCircle * scatter, coinType);
                SpawnBonusCoin(center, scatter, coinType);
            }
        }

        protected void PlayAttackAnimationIfAvailable(float minDuration = 0.1f)
        {
            if (monsterBlueprint == null || monsterSpriteRenderer == null || monsterSpriteAnimator == null)
                return;

            if (monsterBlueprint.attackSpriteSequence == null || monsterBlueprint.attackSpriteSequence.Length == 0)
                return;

            if (attackAnimationCoroutine != null)
                StopCoroutine(attackAnimationCoroutine);

            attackAnimationCoroutine = StartCoroutine(PlayAttackAnimationRoutine(minDuration));
        }

        private IEnumerator PlayAttackAnimationRoutine(float minDuration)
        {
            Sprite[] attackSeq = monsterBlueprint.attackSpriteSequence;
            if (attackSeq == null || attackSeq.Length == 0)
            {
                attackAnimationCoroutine = null;
                yield break;
            }

            float attackFrame = Mathf.Max(0.02f, monsterBlueprint.attackFrameTime);
            float elapsed = 0f;

            monsterSpriteAnimator.StopAnimating();

            int frameIndex = 0;
            while (alive && frameIndex < attackSeq.Length)
            {
                if (attackSeq[frameIndex] != null)
                    monsterSpriteRenderer.sprite = attackSeq[frameIndex];

                yield return new WaitForSeconds(attackFrame);
                elapsed += attackFrame;
                frameIndex++;
            }

            while (alive && elapsed < minDuration)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            if (alive && monsterBlueprint.walkSpriteSequence != null && monsterBlueprint.walkSpriteSequence.Length > 0)
            {
                monsterSpriteAnimator.Init(monsterBlueprint.walkSpriteSequence, Mathf.Max(0.02f, monsterBlueprint.walkFrameTime), true);
                monsterSpriteAnimator.StartAnimating(true);
            }

            attackAnimationCoroutine = null;
        }

        protected virtual void Update()
        {
            if (stealthAmbushActive && alive && playerCharacter != null && rb != null)
            {
                float d = Vector2.Distance(rb.position, (Vector2)playerCharacter.transform.position);
                if (d <= stealthRevealDistance)
                    RevealStealthAmbush();
            }

            if (!stealthAmbushActive)
                monsterSpriteRenderer.flipX = ((playerCharacter.transform.position.x - rb.position.x) < 0);
            else if (monsterBlueprint != null && monsterSpriteRenderer != null)
            {
                float v = Mathf.Max(0.01f, monsterBlueprint.visualScale);
                float pulse = 1f + 0.055f * Mathf.Sin(Time.time * 7.5f);
                monsterSpriteRenderer.transform.localScale = new Vector3(v * pulse, v * pulse, 1f);
            }

            UpdateGrassKingHitboxByWorldPosition();
        }

        private void UpdateGrassKingHitboxByWorldPosition()
        {
            if (!isGrassKingBoss || monsterHitbox == null)
                return;

            float centerX = transform.position.x;
            if (entityManager != null && entityManager.TryGetKingCityCenter(MonsterWorldKind.Grass, out Vector2 center))
                centerX = center.x;

            float deltaX = transform.position.x - centerX;
            float snapHalf = Mathf.Max(0.05f, grassKingCenterSnapHalfWidth);
            float offsetX = 0f;
            if (Mathf.Abs(deltaX) > snapHalf)
            {
                // Outside center portal zone: align hitbox toward player's side relative to the boss.
                if (playerCharacter != null)
                {
                    float playerDelta = playerCharacter.transform.position.x - transform.position.x;
                    if (playerDelta < 0f)
                        offsetX = -grassKingSideOffsetX;
                    else if (playerDelta > 0f)
                        offsetX = grassKingSideOffsetX;
                }
                else
                {
                    // Fallback to world-side when player reference is unavailable.
                    if (deltaX < 0f)
                        offsetX = -grassKingSideOffsetX;
                    else if (deltaX > 0f)
                        offsetX = grassKingSideOffsetX;
                }
            }

            monsterHitbox.offset = new Vector2(offsetX, grassKingBaseOffsetY);
        }

        private void OnDrawGizmosSelected()
        {
            DrawMonsterGizmos(new Color(0.15f, 0.9f, 1f, 1f), new Color(1f, 0.45f, 0.15f, 1f));
        }

        protected virtual void OnDrawGizmos()
        {
            DrawMonsterGizmos(new Color(0.15f, 0.9f, 1f, 0.75f), new Color(1f, 0.45f, 0.15f, 0.75f));
        }

        private void DrawMonsterGizmos(Color hitboxColor, Color bodyColor)
        {
            BoxCollider2D box = monsterHitbox != null ? monsterHitbox : GetComponentInChildren<BoxCollider2D>(true);
            CircleCollider2D circle = monsterLegsCollider != null ? monsterLegsCollider : GetComponent<CircleCollider2D>();

            if (box != null)
            {
                Gizmos.color = hitboxColor;
                Vector3 boxCenter = box.transform.TransformPoint(box.offset);
                Vector3 boxSize = Vector3.Scale(box.size, box.transform.lossyScale);
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawWireCube(boxCenter, boxSize);
            }

            if (circle != null)
            {
                Gizmos.color = bodyColor;
                Vector3 circleCenter = circle.transform.TransformPoint(circle.offset);
                float scale = Mathf.Max(circle.transform.lossyScale.x, circle.transform.lossyScale.y);
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawWireSphere(circleCenter, circle.radius * scale);
            }

            if (monsterBlueprint != null && monsterBlueprint.homeWorld == MonsterWorldKind.Fire)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireCube(transform.position, Vector3.one * 0.35f);
            }
        }

        protected virtual void FixedUpdate()
        {
            if (!alive || rb == null || entityManager == null)
                return;

            if (this is BossMonster)
                return;

            // Ambush lurk: lock before any subclass adds velocity (same FixedUpdate).
            if (stealthAmbushActive)
            {
                rb.constraints = RigidbodyConstraints2D.FreezePosition | RigidbodyConstraints2D.FreezeRotation;
                rb.velocity = Vector2.zero;
                rb.angularVelocity = 0f;
                if (entityManager.Grid != null)
                    entityManager.Grid.UpdateClient(this);
            }
        }

        public virtual void EnterKingCityCalmState()
        {
            if (this is BossMonster)
                return;
            if (stealthAmbushActive)
                return;

            kingCityCalmActive = true;
            kingCityCalmWander = Random.value < 0.5f;
            kingCityWanderDirection = Random.insideUnitCircle.normalized;
            if (kingCityWanderDirection == Vector2.zero)
                kingCityWanderDirection = Vector2.right;
            nextKingCityWanderChangeTime = Time.time + Random.Range(0.7f, 1.6f);
            if (rb != null)
                rb.velocity = Vector2.zero;
        }

        public virtual void ExitKingCityCalmState()
        {
            kingCityCalmActive = false;
        }

        protected bool HandleKingCityCalmBehavior()
        {
            if (!kingCityCalmActive || rb == null || monsterBlueprint == null)
                return false;

            if (!kingCityCalmWander)
            {
                rb.velocity = Vector2.zero;
                return true;
            }

            if (Time.time >= nextKingCityWanderChangeTime)
            {
                kingCityWanderDirection = Random.insideUnitCircle.normalized;
                if (kingCityWanderDirection == Vector2.zero)
                    kingCityWanderDirection = Vector2.up;
                nextKingCityWanderChangeTime = Time.time + Random.Range(0.7f, 1.6f);
            }

            float wanderSpeed = Mathf.Max(0.3f, monsterBlueprint.movespeed * 0.4f);
            rb.velocity = kingCityWanderDirection * wanderSpeed;
            return true;
        }

        public override void Knockback(Vector2 knockback)
        {
            rb.velocity += knockback * Mathf.Sqrt(rb.drag);
        }

        public override void TakeDamage(float damage, Vector2 knockback = default(Vector2))
        {
            if (alive)
            {
                currentHealth -= damage;
                if (hitAnimationCoroutine != null) StopCoroutine(hitAnimationCoroutine);
                if (knockback != default(Vector2))
                {
                    rb.velocity += knockback * Mathf.Sqrt(rb.drag);
                    knockedBack = true;
                }
                if (currentHealth > 0)
                    hitAnimationCoroutine = StartCoroutine(HitAnimation());
                else
                    StartCoroutine(Killed());
            }
        }

        protected IEnumerator HitAnimation()
        {
            monsterSpriteRenderer.sharedMaterial = whiteMaterial;
            yield return new WaitForSeconds(0.15f);
            monsterSpriteRenderer.sharedMaterial = defaultMaterial;
            knockedBack = false;
        }

        public virtual IEnumerator Killed(bool killedByPlayer = true)
        {
            // Toggle alive flag off and disable hitbox
            alive = false;
            monsterHitbox.enabled = false;
            // Remove from list of living monsters
            entityManager.LivingMonsters.Remove(this);
            // Drop loot
            if (killedByPlayer)
                DropLoot();

            if (deathParticles != null)
            {       
                deathParticles.Play();
            }

            if (killedByPlayer && !(this is BossMonster) && monsterBlueprint != null &&
                MonsterDeathExplosion.ShouldExplodeOnDeath(this, monsterBlueprint, maxHealth))
            {
                MonsterDeathExplosion.ExplosionPayload payload = MonsterDeathExplosion.ComputePayload(maxHealth);
                yield return MonsterDeathExplosion.RunExplosionRoutine(this, transform.position, payload, playerCharacter, entityManager);
            }

            yield return HitAnimation();

            if (deathParticles != null)
            {
                monsterSpriteRenderer.enabled = false;
                shadow.SetActive(false);
                yield return new WaitForSeconds(deathParticles.main.duration - 0.15f);
                monsterSpriteRenderer.enabled = true;
                shadow.SetActive(true);
            }
            // monsterSpriteRenderer.material = dissolveMaterial;
            // float t = 0;
            // while (t < 1)
            // {
            //     monsterSpriteRenderer.material.SetFloat("_Dissolve", t);
            //     t += Time.deltaTime*2;
            //     yield return null;
            // }
            // monsterSpriteRenderer.sharedMaterial = defaultMaterial;
            //yield return new WaitForSeconds(0.2f);

            // Invoke monster killed callback and remove all listeners
            if (this is BossMonster && monsterBlueprint is BossMonsterBlueprint bossBlueprint && UIManager.instance != null)
            {
                UIManager.instance.NotifyBossDefeated(bossBlueprint.homeWorld);
            }

            OnKilled.Invoke(this);
            OnKilled.RemoveAllListeners();
            entityManager.DespawnMonster(monsterIndex, this, true);
        }

        protected virtual void DropLoot()
        {
            if (monsterBlueprint.gemLootTable.TryDropLoot(out GemType gemType))
                entityManager.SpawnExpGem((Vector2)transform.position, gemType);
            if (monsterBlueprint.coinLootTable.TryDropLoot(out CoinType coinType))
            {
                entityManager.SpawnCoin((Vector2)transform.position, coinType);
                SpawnBonusCoin((Vector2)transform.position, 0.25f, coinType);
                SpawnBonusCoin((Vector2)transform.position + Random.insideUnitCircle * 0.2f, 0.35f, coinType);
            }
        }

        private void SpawnBonusCoin(Vector2 center, float scatter, CoinType primaryCoin)
        {
            if (entityManager == null)
                return;

            CoinType bonus = primaryCoin;
            switch (primaryCoin)
            {
                case CoinType.Bronze1:
                    bonus = CoinType.Bronze1;
                    break;
                case CoinType.Silver2:
                    bonus = CoinType.Bronze1;
                    break;
                case CoinType.Gold5:
                    bonus = CoinType.Silver2;
                    break;
                case CoinType.Pouch30:
                    bonus = CoinType.Gold5;
                    break;
                case CoinType.Bag50:
                    bonus = CoinType.Pouch30;
                    break;
            }

            entityManager.SpawnCoin(center + Random.insideUnitCircle * scatter, bonus);
        }
    }
}







