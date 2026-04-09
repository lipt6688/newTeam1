using UnityEngine;

namespace Vampire
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class WorldPortal : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 3f)] private float holdDuration = 1.2f;

        private static float nextGlobalTeleportAllowedAt;

        private WorldMapCoordinator coordinator;
        private MonsterWorldKind sourceWorld;
        private MonsterWorldKind targetWorld;
        private CircleCollider2D triggerCollider;
        private SpriteRenderer portalRenderer;
        private Collider2D currentPlayerCollider;
        private float holdTimer;
        private int localTeleportNonce;
        private Color basePortalColor = Color.white;
        private bool hasFixedDestination;
        private Vector2 fixedDestination;

        public void Configure(WorldMapCoordinator worldMapCoordinator, MonsterWorldKind source, MonsterWorldKind target, Color portalColor)
        {
            coordinator = worldMapCoordinator;
            sourceWorld = source;
            targetWorld = target;
            basePortalColor = portalColor;

            if (portalRenderer == null)
                portalRenderer = GetComponent<SpriteRenderer>();
            if (triggerCollider == null)
                triggerCollider = GetComponent<CircleCollider2D>();

            portalRenderer.color = basePortalColor;
            triggerCollider.isTrigger = true;
            triggerCollider.radius = 0.9f;

            holdTimer = 0f;
            localTeleportNonce = Random.Range(1, int.MaxValue);
            hasFixedDestination = false;
            name = $"Portal_{sourceWorld}_to_{targetWorld}";
        }

        public void SetFixedDestination(Vector2 destination)
        {
            hasFixedDestination = true;
            fixedDestination = destination;
        }

        private void Awake()
        {
            portalRenderer = GetComponent<SpriteRenderer>();
            triggerCollider = GetComponent<CircleCollider2D>();
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * 4f) * 0.5f + 0.5f;
            portalRenderer.color = Color.Lerp(basePortalColor * 0.8f, basePortalColor, wave);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other))
                return;

            currentPlayerCollider = other;
            holdTimer = 0f;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!IsPlayer(other) || coordinator == null)
                return;

            if (Time.time < nextGlobalTeleportAllowedAt)
                return;

            if (currentPlayerCollider != other)
            {
                currentPlayerCollider = other;
                holdTimer = 0f;
            }

            holdTimer += Time.deltaTime;
            if (holdTimer < holdDuration)
                return;

            TeleportPlayer(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (currentPlayerCollider != other)
                return;

            holdTimer = 0f;
            currentPlayerCollider = null;
        }

        private void TeleportPlayer(Collider2D playerCollider)
        {
            if (coordinator == null)
                return;

            Vector2 targetPos = hasFixedDestination
                ? fixedDestination
                : coordinator.GetRandomSpawnInKingCityRing(targetWorld, localTeleportNonce++);

            if (!float.IsFinite(targetPos.x) || !float.IsFinite(targetPos.y) || targetPos == Vector2.zero)
                targetPos = coordinator.GetKingCityCenterWorld(targetWorld);

            Transform player = playerCollider.transform;
            Vector3 p = player.position;
            player.position = new Vector3(targetPos.x, targetPos.y, p.z);

            Rigidbody2D rb = playerCollider.attachedRigidbody;
            if (rb == null)
                rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = targetPos;
                rb.velocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            holdTimer = 0f;
            currentPlayerCollider = null;
            nextGlobalTeleportAllowedAt = Time.time + 0.9f;
        }

        private static bool IsPlayer(Collider2D other)
        {
            return other != null && other.CompareTag("Player");
        }
    }
}
