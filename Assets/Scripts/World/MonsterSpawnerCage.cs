using UnityEngine;

namespace Vampire
{
    /// <summary>
    /// Wild spawner with HP: periodic spawns near the cage; destroyed at 0 HP (player weapons hit Enemy-tagged child).
    /// </summary>
    public class MonsterSpawnerCage : MonoBehaviour, ITakenDamage
    {
        public bool isAttack { get; set; }

        [SerializeField] private float maxHp = 200f;
        private float currentHp;
        private EntityManager entityManager;
        private float spawnTimer;
        private float spawnInterval = 3.5f;
        private float spawnInnerRadius = 1.05f;
        private float spawnOuterRadius = 3.4f;
        private SpriteRenderer spriteRenderer;

        public void Configure(float hp, float interval, float innerRadius, float outerRadius)
        {
            maxHp = Mathf.Max(10f, hp);
            currentHp = maxHp;
            spawnInterval = Mathf.Max(0.35f, interval);
            spawnInnerRadius = Mathf.Max(0.15f, innerRadius);
            spawnOuterRadius = Mathf.Max(spawnInnerRadius + 0.1f, outerRadius);
        }

        private void Awake()
        {
            if (currentHp <= 0f)
                currentHp = maxHp;
            BuildVisualsAndHitbox();
        }

        private void Start()
        {
            entityManager = FindObjectOfType<EntityManager>();
        }

        private void Update()
        {
            if (currentHp <= 0f)
                return;

            spawnTimer += Time.deltaTime;
            if (spawnTimer < spawnInterval)
                return;

            spawnTimer = 0f;
            TrySpawnOne();
        }

        public void TakenDamage(int amount)
        {
            if (amount <= 0 || currentHp <= 0f)
                return;

            isAttack = true;
            currentHp -= amount;
            if (spriteRenderer != null)
                spriteRenderer.color = Color.Lerp(Color.red, new Color(0.45f, 0.2f, 0.55f, 1f), Mathf.Clamp01(currentHp / Mathf.Max(1f, maxHp)));

            CancelInvoke(nameof(ResetAttackFlag));
            Invoke(nameof(ResetAttackFlag), 0.12f);

            if (currentHp <= 0f)
                Destroy(gameObject);
        }

        private void ResetAttackFlag()
        {
            isAttack = false;
        }

        private void TrySpawnOne()
        {
            if (entityManager == null || LevelManager.Instance == null)
                return;

            LevelManager.Instance.TryPickRegularMonsterForWorldAtPosition(transform.position, out int poolIndex, out MonsterBlueprint blueprint);
            if (blueprint == null)
                return;

            float t = Random.value;
            float radius = Mathf.Lerp(spawnInnerRadius, spawnOuterRadius, t);
            float ang = Random.value * Mathf.PI * 2f;
            Vector2 offset = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
            Vector2 spawnPos = (Vector2)transform.position + offset;

            if (entityManager.IsBlockedSpawnPositionPublic(spawnPos))
            {
                for (int i = 0; i < 12; i++)
                {
                    ang = Random.value * Mathf.PI * 2f;
                    radius = Mathf.Lerp(spawnInnerRadius, spawnOuterRadius, Random.value);
                    spawnPos = (Vector2)transform.position + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
                    if (!entityManager.IsBlockedSpawnPositionPublic(spawnPos))
                        break;
                }
            }

            if (entityManager.IsBlockedSpawnPositionPublic(spawnPos))
                return;

            float hpBuff = LevelManager.Instance != null
                ? LevelManager.Instance.GetRegularMonsterSpawnHpBuff(blueprint)
                : 0f;

            entityManager.SpawnMonster(poolIndex, spawnPos, blueprint, hpBuff);
        }

        private void BuildVisualsAndHitbox()
        {
            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float edge = Mathf.Min(Mathf.Min(px, size - 1 - px), Mathf.Min(py, size - 1 - py));
                Color glow = new Color(0.95f, 0.35f, 0.85f, 1f);
                Color core = new Color(0.55f, 0.12f, 0.62f, 1f);
                Color c = edge <= 3 ? glow : (edge <= 5 ? Color.Lerp(glow, core, 0.55f) : core);
                tex.SetPixel(px, py, c);
            }
            tex.Apply();

            transform.localScale = Vector3.one * 2.45f;

            var sharedSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.32f), size);

            var glowGo = new GameObject("SpawnerGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = Vector3.zero;
            glowGo.transform.localScale = Vector3.one * 1.38f;
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = sharedSprite;
            glowSr.color = new Color(1f, 0.55f, 0.95f, 0.42f);
            glowSr.sortingOrder = 72;

            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sharedSprite;
            spriteRenderer.sortingOrder = 80;

            var hitGo = new GameObject("SpawnerHitbox");
            hitGo.transform.SetParent(transform, false);
            hitGo.tag = "Enemy";
            var box = hitGo.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.1f, 1.35f);
            var proxy = hitGo.AddComponent<DamageableProxy>();
            proxy.target = this;
        }
    }
}
