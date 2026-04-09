using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Vampire
{
    /// <summary>
    /// Non-boss death explosion for tankiest monster archetypes only. Radius / knockback / damage scale with max HP energy.
    /// </summary>
    public static class MonsterDeathExplosion
    {
        public static bool ShouldExplodeOnDeath(Monster monster, MonsterBlueprint blueprint, float scaledMaxHpAtDeath)
        {
            if (blueprint == null)
                return false;
            if (blueprint is BossMonsterBlueprint)
                return false;
            if (monster != null && monster.IsStealthAmbushSpawn)
                return false;
            float hpFactor = Mathf.Clamp01(Mathf.Sqrt(Mathf.Max(1f, scaledMaxHpAtDeath)) / 14f);
            float p = Mathf.Lerp(0.34f, 0.62f, hpFactor);
            return Random.value < p;
        }

        public static ExplosionPayload ComputePayload(float scaledMaxHp)
        {
            float energy = Mathf.Sqrt(Mathf.Max(1f, scaledMaxHp));
            // Explosion is primarily knockback; keep chip damage only.
            float rawDamage = Mathf.Max(0.15f, energy * 0.22f);
            float damage = WorldLevelRuntime.ScaleDamage(rawDamage * 0.28f);
            damage = Mathf.Min(damage, 5.5f);
            float radius = Mathf.Clamp(1.15f + energy * 0.09f, 1.15f, 7f);
            float knockback = Mathf.Clamp(3.4f + energy * 0.32f, 3f, 34f);
            return new ExplosionPayload(damage, radius, knockback);
        }

        public readonly struct ExplosionPayload
        {
            public readonly float damage;
            public readonly float radius;
            public readonly float knockback;

            public ExplosionPayload(float damage, float radius, float knockback)
            {
                this.damage = damage;
                this.radius = radius;
                this.knockback = knockback;
            }
        }

        /// <param name="entityManager">Optional — spawns floating damage numbers on player.</param>
        public static IEnumerator RunExplosionRoutine(MonoBehaviour host, Vector2 center, ExplosionPayload payload, Character player, EntityManager entityManager = null, float duration = 0.58f)
        {
            CameraController.ShakeGlobal(0.42f, 0.34f);
            ApplyExplosionKnockbackImpulse(center, payload, player);

            GameObject root = new GameObject("MonsterDeathExplosionVfx");
            root.transform.position = new Vector3(center.x, center.y, -4f);

            TilemapRenderer sortRef = ResolveSortingReference();

            SpriteRenderer flashSr = CreateExplosionChild(root.transform, "Flash", MonsterExplosionSpriteCache.FlashSprite, new Color(1f, 0.98f, 0.75f, 1f));
            SpriteRenderer coreSr = CreateExplosionChild(root.transform, "CoreRing", MonsterExplosionSpriteCache.RingSprite, new Color(1f, 0.55f, 0.08f, 1f));
            SpriteRenderer outerSr = CreateExplosionChild(root.transform, "OuterRing", MonsterExplosionSpriteCache.RingSprite, new Color(1f, 0.35f, 0.02f, 0.75f));
            SpriteRenderer shockSr = CreateExplosionChild(root.transform, "ShockRing", MonsterExplosionSpriteCache.RingSprite, new Color(1f, 0.85f, 0.35f, 0.55f));

            ApplyExplosionLayer(flashSr, sortRef, 55);
            ApplyExplosionLayer(coreSr, sortRef, 38);
            ApplyExplosionLayer(outerSr, sortRef, 28);
            ApplyExplosionLayer(shockSr, sortRef, 18);

            Dictionary<Collider2D, bool> damaged = new Dictionary<Collider2D, bool>();
            float t = 0f;
            const float visualMul = 0.68f;

            while (t < 1f)
            {
                float eased = EasingUtils.EaseOutQuart(t);
                float flashT = Mathf.Clamp01(t / 0.22f);
                float flashEase = 1f - EasingUtils.EaseOutQuad(flashT);
                float flashScale = Mathf.Lerp(0.12f, Mathf.Max(1.6f, payload.radius * 0.95f), flashT) * flashEase;
                if (flashSr != null)
                {
                    Color fc = flashSr.color;
                    fc.a = flashEase * 0.92f;
                    flashSr.color = fc;
                    flashSr.transform.localScale = Vector3.one * (flashScale * visualMul * 10f);
                }

                float ringInner = Mathf.Max(0.22f, payload.radius * 0.2f);
                float ringMain = Mathf.Lerp(ringInner, payload.radius * 0.92f, eased);
                Color c = coreSr.color;
                c.a = Mathf.Lerp(1f, 0.1f, eased);
                coreSr.color = c;
                coreSr.transform.localScale = Vector3.one * (ringMain * visualMul * 10f);

                float outerRing = Mathf.Lerp(ringInner * 0.88f, payload.radius * 1.15f, Mathf.Pow(eased, 0.85f));
                Color oc = outerSr.color;
                oc.a = Mathf.Lerp(0.78f, 0.04f, eased);
                outerSr.color = oc;
                outerSr.transform.localScale = Vector3.one * (outerRing * visualMul * 10f);
                outerSr.transform.localRotation = Quaternion.Euler(0f, 0f, t * 140f);

                float shockRing = Mathf.Lerp(payload.radius * 0.3f, payload.radius * 1.25f, eased);
                Color sc = shockSr.color;
                sc.a = Mathf.Lerp(0.45f, 0f, eased);
                shockSr.color = sc;
                shockSr.transform.localScale = Vector3.one * (shockRing * visualMul * 10f);

                Collider2D[] hits = Physics2D.OverlapCircleAll(center, ringMain);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D col = hits[i];
                    if (col == null || damaged.ContainsKey(col))
                        continue;
                    if (!IsColliderFromPlayer(col, player))
                        continue;

                    Vector2 dir = (Vector2)col.bounds.center - center;
                    if (dir.sqrMagnitude < 0.0001f)
                        dir = UnityEngine.Random.insideUnitCircle.normalized;
                    else
                        dir.Normalize();

                    PlayerHealth ph = col.GetComponentInParent<PlayerHealth>();
                    if (ph != null)
                    {
                        int dmg = Mathf.RoundToInt(payload.damage);
                        if (dmg > 0)
                        {
                            ph.TakenDamage(dmg);
                            if (entityManager != null)
                                entityManager.SpawnDamageText(ph.transform.position + Vector3.up * 0.55f, payload.damage);
                        }
                        damaged[col] = true;
                        continue;
                    }

                    IDamageable dmgable = col.GetComponentInParent<IDamageable>();
                    if (dmgable != null && !(dmgable is Monster) && !(dmgable is Character))
                    {
                        dmgable.TakeDamage(payload.damage, dir * payload.knockback);
                        damaged[col] = true;
                        continue;
                    }

                    ITakenDamage taken = col.GetComponentInParent<ITakenDamage>();
                    if (taken != null)
                    {
                        int dmg = Mathf.RoundToInt(payload.damage);
                        if (dmg > 0)
                            taken.TakenDamage(dmg);
                        damaged[col] = true;
                    }
                }

                t += Time.deltaTime / Mathf.Max(0.05f, duration);
                yield return null;
            }

            Object.Destroy(root);
        }

        private static void ApplyExplosionKnockbackImpulse(Vector2 center, ExplosionPayload payload, Character player)
        {
            if (player == null)
                return;

            float r = Mathf.Max(0.35f, payload.radius) * 1.08f;
            if (((Vector2)player.transform.position - center).sqrMagnitude > r * r)
                return;

            Vector2 dir = (Vector2)player.transform.position - center;
            if (dir.sqrMagnitude < 0.0001f)
                dir = Random.insideUnitCircle.normalized;
            else
                dir.Normalize();

            float knockSpeed = Mathf.Clamp(payload.knockback * 5.5f, 38f, 108f);

            PlayerMovement pm = player.GetComponent<PlayerMovement>();
            if (pm != null)
            {
                pm.AddExplosionKnockback(dir * knockSpeed);
                return;
            }

            Rigidbody2D prb = player.GetComponent<Rigidbody2D>();
            if (prb != null)
                prb.AddForce(dir * Mathf.Clamp(knockSpeed * 1.35f, 40f, 130f), ForceMode2D.Impulse);
        }

        private static SpriteRenderer CreateExplosionChild(Transform parent, string name, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            return sr;
        }

        private static TilemapRenderer ResolveSortingReference()
        {
            // Prefer the highest-order tilemap under InfiniteBackground so VFX stays above raised foreground layers.
            // (Ground-only reference left explosions buried under dense foreground sorting.)
            InfiniteBackground ib = Object.FindObjectOfType<InfiniteBackground>();
            if (ib != null)
            {
                TilemapRenderer[] maps = ib.GetComponentsInChildren<TilemapRenderer>(true);
                TilemapRenderer best = null;
                int bestOrder = int.MinValue;
                for (int i = 0; i < maps.Length; i++)
                {
                    if (maps[i] != null && maps[i].sortingOrder > bestOrder)
                    {
                        bestOrder = maps[i].sortingOrder;
                        best = maps[i];
                    }
                }

                if (best != null)
                    return best;
            }

            GameObject ground = GameObject.Find("Tilemaps/Ground");
            if (ground != null)
            {
                TilemapRenderer tr = ground.GetComponent<TilemapRenderer>();
                if (tr != null)
                    return tr;
            }

            return null;
        }

        private static void ApplyExplosionLayer(SpriteRenderer sr, TilemapRenderer reference, int orderOffset)
        {
            if (sr == null)
                return;

            if (reference != null)
            {
                sr.sortingLayerID = reference.sortingLayerID;
                sr.sortingOrder = reference.sortingOrder + orderOffset;
            }
            else
                sr.sortingOrder = 520 + orderOffset;
        }

        private static bool IsColliderFromPlayer(Collider2D col, Character player)
        {
            if (player == null || col == null)
                return false;
            Transform t = col.transform;
            Transform pt = player.transform;
            return t == pt || t.IsChildOf(pt);
        }
    }

    internal static class MonsterExplosionSpriteCache
    {
        private static Sprite ringSprite;
        private static Sprite flashSprite;

        public static Sprite RingSprite
        {
            get
            {
                if (ringSprite == null)
                    ringSprite = BuildRingSprite();
                return ringSprite;
            }
        }

        public static Sprite FlashSprite
        {
            get
            {
                if (flashSprite == null)
                    flashSprite = BuildFlashSprite();
                return flashSprite;
            }
        }

        private static Sprite BuildFlashSprite()
        {
            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float cx = (size - 1) * 0.5f;
            float rMax = cx * 0.98f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float tn = 1f - Mathf.Clamp01(d / rMax);
                    float a = Mathf.Pow(tn, 1.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 10f);
        }

        private static Sprite BuildRingSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            float outer = cx * 0.94f;
            float inner = cx * 0.32f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a;
                    if (d < inner)
                        a = 0f;
                    else if (d > outer)
                        a = 0f;
                    else
                    {
                        float band = (d - inner) / (outer - inner);
                        a = Mathf.SmoothStep(0f, 1f, band) * (1f - Mathf.SmoothStep(0f, 1f, (band - 0.5f) / 0.5f));
                    }

                    float heat = Mathf.Clamp01((d - inner) / (outer - inner));
                    Color col = Color.Lerp(new Color(1f, 0.95f, 0.35f, a), new Color(1f, 0.2f, 0.02f, a), heat);
                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 10f);
        }
    }
}
