using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

namespace Vampire
{
    public class Projectile : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer projectileSpriteRenderer;
        [SerializeField] protected float maxDistance;
        [SerializeField] protected float rotationSpeed = 0;
        [SerializeField] protected float airResistance = 0;
        [SerializeField] protected ParticleSystem destructionParticleSystem;
        protected float despawnTime = 1;  // How long before this will be despawned once it has left the screen
        protected LayerMask targetLayer;
        protected float speed;
        protected float damage;
        protected float knockback;
        protected EntityManager entityManager;
        protected Character playerCharacter;
        protected Collider2D col;
        protected ZPositioner zPositioner;
        protected Coroutine moveCoroutine;
        protected int projectileIndex;
        protected Vector2 direction;
        protected TrailRenderer trailRenderer = null;
        public UnityEvent<float> OnHitDamageable { get; private set; }

        protected virtual void Awake()
        {
            col = GetComponent<Collider2D>();
            zPositioner = gameObject.AddComponent<ZPositioner>();
            TryGetComponent<TrailRenderer>(out trailRenderer);
            if (projectileSpriteRenderer == null)
                projectileSpriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        }

public virtual void Init(EntityManager entityManager, Character playerCharacter)
        {
            this.entityManager = entityManager;
            this.playerCharacter = playerCharacter;

            if (zPositioner == null)
                zPositioner = GetComponent<ZPositioner>();
            if (zPositioner == null)
                zPositioner = gameObject.AddComponent<ZPositioner>();

            if (playerCharacter != null)
                zPositioner.Init(playerCharacter.transform);
        }
        
public virtual void Setup(int projectileIndex, Vector2 position, float damage, float knockback, float speed, LayerMask targetLayer)
        {
            transform.position = position;
            trailRenderer?.Clear();
            this.projectileIndex = projectileIndex;
            this.damage = damage;
            this.knockback = knockback;
            this.speed = speed;
            this.targetLayer = targetLayer;

            if (col == null)
                col = GetComponent<Collider2D>();
            if (col != null)
                col.enabled = true;

            if (projectileSpriteRenderer == null)
                projectileSpriteRenderer = GetComponentInChildren<SpriteRenderer>(true);

            if (projectileSpriteRenderer != null)
            {
                projectileSpriteRenderer.enabled = true;
                Color c = projectileSpriteRenderer.color;
                if (c.a < 0.55f)
                {
                    c.a = 0.9f;
                    projectileSpriteRenderer.color = c;
                }
            }
            OnHitDamageable = new UnityEvent<float>();
        }

        public virtual void Launch(Vector2 direction)
        {
            this.direction = direction.normalized;
            //transform.rotation = Quaternion.LookRotation(direction, Vector3.back);
            moveCoroutine = StartCoroutine(Move());
        }

        public virtual IEnumerator Move()
        {
            float distanceTravelled = 0;
            float timeOffScreen = 0;
            while (distanceTravelled < maxDistance && timeOffScreen < despawnTime && speed > 0)
            {
                float step = speed * Time.deltaTime;
                transform.position += step * (Vector3)direction;
                distanceTravelled += step;
                transform.RotateAround(transform.position, Vector3.back, Time.deltaTime*100*rotationSpeed);
                if (TryManualPlayerHit())
                    yield break;
                // if (entityManager.TransformOnScreen(transform, Vector2.one))
                //     timeOffScreen = 0;
                // else
                //     timeOffScreen += Time.deltaTime;
                speed -= airResistance * Time.deltaTime;
                yield return null;
            }
            HitNothing();
        }

        protected virtual bool TryManualPlayerHit()
        {
            float checkRadius = 0.15f;
            if (col != null)
            {
                Bounds b = col.bounds;
                checkRadius = Mathf.Max(checkRadius, Mathf.Max(b.extents.x, b.extents.y));
            }

            Collider2D[] overlaps = Physics2D.OverlapCircleAll(transform.position, checkRadius);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D overlap = overlaps[i];
                if (overlap == null)
                    continue;

                ITakenDamage takenDamage;
                bool isPlayerReceiver;
                ResolveDamageReceiver(overlap, out takenDamage, out isPlayerReceiver);
                if (!isPlayerReceiver)
                    continue;

                CollisionCheck(overlap);
                return true;
            }

            return false;
        }

        protected virtual void HitDamageable(IDamageable damageable)
        {
            damageable.TakeDamage(damage, knockback * direction);
            OnHitDamageable.Invoke(damage);
            DestroyProjectile();
        }

        protected virtual void HitNothing()
        {
            DestroyProjectile();
        }

        protected virtual void DestroyProjectile()
        {
            StartCoroutine(DestroyProjectileAnimation());
        }

protected IEnumerator DestroyProjectileAnimation()
        {
            if (projectileSpriteRenderer != null)
                projectileSpriteRenderer.gameObject.SetActive(false);
            if (destructionParticleSystem != null)
            {
                destructionParticleSystem.Play();
                yield return new WaitForSeconds(destructionParticleSystem.main.duration);
            }
            if (projectileSpriteRenderer != null)
                projectileSpriteRenderer.gameObject.SetActive(true);
            entityManager.DespawnProjectile(projectileIndex, this);
        }

        protected void CollisionCheck(Collider2D collider)
        {
            if (collider == null)
                return;

            // Decorative / chunk tilemaps (wild cover) should not block enemy shots — only the player hitbox stops the projectile.
            if (collider.GetComponentInParent<Tilemap>() != null)
            {
                ITakenDamage td = collider.GetComponentInParent<ITakenDamage>();
                Character ch = collider.GetComponentInParent<Character>();
                if (td is PlayerHealth || ch != null)
                {
                    // allow hit logic below
                }
                else
                    return;
            }

            ITakenDamage takenDamage;
            bool hasPlayerDamageReceiver;
            ResolveDamageReceiver(collider, out takenDamage, out hasPlayerDamageReceiver);
            bool matchesLayerMask = (targetLayer & (1 << collider.gameObject.layer)) != 0;
            bool hitsPlayer = playerCharacter != null && collider.GetComponentInParent<Character>() == playerCharacter;
            if (matchesLayerMask || hitsPlayer || hasPlayerDamageReceiver)
            {
                col.enabled = false;
                if (moveCoroutine != null)
                    StopCoroutine(moveCoroutine);

                // In this project, player hurt flow is handled by ITakenDamage/PlayerHealth.
                // Prefer that route when hitting the player so enemy projectiles always apply damage.
                if ((hitsPlayer || hasPlayerDamageReceiver) && takenDamage != null)
                {
                    int intDamage = Mathf.Max(1, Mathf.RoundToInt(damage));
                    takenDamage.TakenDamage(intDamage);
                    OnHitDamageable.Invoke(damage);
                    DestroyProjectile();
                    return;
                }

                IDamageable damageable = collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                    HitDamageable(damageable);
                else if (takenDamage != null)
                {
                    int intDamage = Mathf.Max(1, Mathf.RoundToInt(damage));
                    takenDamage.TakenDamage(intDamage);
                    OnHitDamageable.Invoke(damage);
                    DestroyProjectile();
                }
                else
                    HitNothing();
            }
        }

        private static void ResolveDamageReceiver(Collider2D collider, out ITakenDamage takenDamage, out bool isPlayerReceiver)
        {
            takenDamage = null;
            isPlayerReceiver = false;
            if (collider == null)
                return;

            takenDamage = collider.GetComponentInParent<ITakenDamage>();
            if (takenDamage != null)
            {
                isPlayerReceiver = takenDamage is PlayerHealth;
                if (isPlayerReceiver)
                    return;
            }

            Transform t = collider.transform;
            while (t != null)
            {
                if (t.CompareTag("Player"))
                {
                    if (takenDamage == null)
                        takenDamage = t.GetComponent<ITakenDamage>() ?? t.GetComponentInParent<ITakenDamage>();

                    if (takenDamage == null)
                        takenDamage = Object.FindObjectOfType<PlayerHealth>();

                    isPlayerReceiver = takenDamage != null;
                    return;
                }

                t = t.parent;
            }
        }

        protected virtual void OnTriggerEnter2D(Collider2D collider)
        {
            CollisionCheck(collider);
        }

        protected virtual void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision == null)
                return;

            CollisionCheck(collision.collider);
        }
    }
}
