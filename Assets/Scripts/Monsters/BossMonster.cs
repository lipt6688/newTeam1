using System.Collections;
using System.Linq;
using UnityEngine;

namespace Vampire
{
    public class BossMonster : Monster
    {
        protected new BossMonsterBlueprint monsterBlueprint;
        protected BossAbility[] abilities;
        protected Coroutine act = null;
        public Rigidbody2D Rigidbody { get => rb; }
        public SpriteAnimator Animator { get => monsterSpriteAnimator; }
        protected float timeSinceLastMeleeAttack;
        private bool leashEnabled;
        private Rect leashRect;
        private bool chaseActivationEnabled;
        private Rect chaseActivationRect;
        private bool bossUiVisible;

public override void Setup(int monsterIndex, Vector2 position, MonsterBlueprint monsterBlueprint, float hpBuff = 0)
        {
            base.Setup(monsterIndex, position, monsterBlueprint, hpBuff);
            bossUiVisible = false;
            this.monsterBlueprint = monsterBlueprint as BossMonsterBlueprint;
            if (this.monsterBlueprint == null)
            {
                Debug.LogError($"BossMonster.Setup: expected BossMonsterBlueprint, got {(monsterBlueprint != null ? monsterBlueprint.GetType().Name : "null")}");
                abilities = new BossAbility[0];
                act = StartCoroutine(Act());
                return;
            }

            GameObject[] abilityPrefabs = this.monsterBlueprint.abilityPrefabs;
            if (abilityPrefabs == null || abilityPrefabs.Length == 0)
            {
                Debug.LogWarning($"BossMonster.Setup: no ability prefabs assigned for '{this.monsterBlueprint.name}'. Boss will spawn without abilities.");
                abilities = new BossAbility[0];
                act = StartCoroutine(Act());
                return;
            }

            System.Collections.Generic.List<BossAbility> abilityList = new System.Collections.Generic.List<BossAbility>();
            for (int i = 0; i < abilityPrefabs.Length; i++)
            {
                GameObject abilityPrefab = abilityPrefabs[i];
                if (abilityPrefab == null)
                    continue;

                BossAbility ability = Instantiate(abilityPrefab, transform).GetComponent<BossAbility>();
                if (ability == null)
                    continue;

                ability.Init(this, entityManager, playerCharacter);
                abilityList.Add(ability);
            }

            if (abilityList.Count == 0)
            {
                GameObject fallback = new GameObject("WalkAbility_Fallback");
                fallback.transform.SetParent(transform, false);
                WalkBossAbility walk = fallback.AddComponent<WalkBossAbility>();
                var walkTimeField = typeof(WalkBossAbility).GetField(
                    "walkTime",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (walkTimeField != null)
                    walkTimeField.SetValue(walk, 2f);

                walk.Init(this, entityManager, playerCharacter);
                abilityList.Add(walk);
            }

            abilities = abilityList.ToArray();
            act = StartCoroutine(Act());
        }

        protected override void Update()
        {
            base.Update();
            timeSinceLastMeleeAttack += Time.deltaTime;
            UpdateBossUi();
        }
        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            ApplyLeash();
            EnsureIceBossMovementFallback();
        }

        public void SetLeashRect(Rect rect)
        {
            leashRect = rect;
            leashEnabled = true;
            ApplyLeash();
        }

        public void SetChaseActivationRect(Rect rect)
        {
            chaseActivationRect = rect;
            chaseActivationEnabled = true;
        }

        public void Move(Vector2 direction, float deltaTime)
        {
            if (!IsPlayerInChaseZone())
            {
                Freeze();
                return;
            }
            rb.velocity += direction * monsterBlueprint.acceleration * deltaTime;
        }

        public void Freeze()
        {
            rb.velocity = Vector2.zero;
        }

        public override void FallIntoTrap(Vector2 trapCenter, float scatter = 0.65f)
        {
            // Boss is immune to trap instant-kill.
        }

        private bool IsPlayerInChaseZone()
        {
            if (!chaseActivationEnabled || playerCharacter == null)
                return true;

            Vector2 p = playerCharacter.transform.position;
            const float margin = 1.25f;
            return p.x >= chaseActivationRect.xMin - margin &&
                   p.x <= chaseActivationRect.xMax + margin &&
                   p.y >= chaseActivationRect.yMin - margin &&
                   p.y <= chaseActivationRect.yMax + margin;
        }

        private void ApplyLeash()
        {
            if (!leashEnabled || rb == null)
                return;

            Vector2 pos = rb.position;
            float clampedX = Mathf.Clamp(pos.x, leashRect.xMin, leashRect.xMax);
            float clampedY = Mathf.Clamp(pos.y, leashRect.yMin, leashRect.yMax);

            if (!Mathf.Approximately(clampedX, pos.x) || !Mathf.Approximately(clampedY, pos.y))
            {
                rb.position = new Vector2(clampedX, clampedY);
            }

            Vector2 vel = rb.velocity;
            const float eps = 0.001f;
            if (rb.position.x <= leashRect.xMin + eps && vel.x < 0f) vel.x = 0f;
            if (rb.position.x >= leashRect.xMax - eps && vel.x > 0f) vel.x = 0f;
            if (rb.position.y <= leashRect.yMin + eps && vel.y < 0f) vel.y = 0f;
            if (rb.position.y >= leashRect.yMax - eps && vel.y > 0f) vel.y = 0f;
            rb.velocity = vel;
        }

        private void EnsureIceBossMovementFallback()
        {
            if (monsterBlueprint == null || monsterBlueprint.homeWorld != MonsterWorldKind.Ice)
                return;
            if (rb == null || playerCharacter == null)
                return;
            if (!IsPlayerInChaseZone())
                return;

            // Keep the Ice King from idling forever if ability activation stalls.
            if (rb.velocity.sqrMagnitude > 0.02f)
                return;

            Vector2 moveDirection = ((Vector2)playerCharacter.transform.position - rb.position).normalized;
            if (moveDirection.sqrMagnitude < 0.0001f)
                return;

            float boostDelta = Mathf.Max(Time.fixedDeltaTime, 0.02f);
            Move(moveDirection, boostDelta);
        }

private IEnumerator Act()
        {
            while (true)
            {
                if (!IsPlayerInChaseZone())
                {
                    Freeze();
                    if (abilities != null)
                    {
                        foreach (BossAbility ability in abilities)
                        {
                            if (ability != null)
                                ability.Deactivate();
                        }
                    }
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }

                BossAbility[] usableAbilities = abilities != null ? abilities.Where(a => a != null).ToArray() : new BossAbility[0];
                if (usableAbilities.Length == 0)
                {
                    Freeze();
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }

                float[] abilityScores = usableAbilities.Select(a => a.Score()).ToArray();
                float totalScore = abilityScores.Sum();
                float rand = Random.Range(0f, totalScore);
                float cumulative = 0;
                int abilityIndex = -1;
                for (int i = 0; i < usableAbilities.Length; i++)
                {
                    usableAbilities[i].Deactivate();
                    cumulative += abilityScores[i];
                    if (abilityIndex == -1 && rand < cumulative)
                        abilityIndex = i;
                }
                if (abilityIndex == -1)
                {
                    yield return new WaitForSeconds(1);
                }
                else
                {
                    yield return usableAbilities[abilityIndex].Activate();
                }
            }
        }

        protected override void DropLoot()
        {
            base.DropLoot();
        }

public override IEnumerator Killed(bool killedByPlayer = true)
        {
            HideBossUi();
            if (abilities != null)
            {
                foreach (BossAbility ability in abilities)
                {
                    if (ability != null)
                        Destroy(ability.gameObject);
                }
            }
            if (act != null)
                StopCoroutine(act);
            yield return base.Killed(killedByPlayer);
        }

        void OnCollisionEnter2D(Collision2D col)
        {
            if (((monsterBlueprint.meleeLayer & (1 << col.collider.gameObject.layer)) != 0))
            {
                IDamageable damageable = col.collider.GetComponentInParent<IDamageable>();
                Vector2 knockbackDirection = (damageable.transform.position - transform.position).normalized;
                if (timeSinceLastMeleeAttack > monsterBlueprint.meleeAttackDelay)
                {
                    damageable.TakeDamage(WorldLevelRuntime.ScaleDamage(monsterBlueprint.meleeDamage), monsterBlueprint.meleeKnockback * knockbackDirection);
                    timeSinceLastMeleeAttack = 0;
                }
                else
                {
                    damageable.TakeDamage(0, monsterBlueprint.meleeKnockback * knockbackDirection);
                }
            }

            if (col.gameObject.TryGetComponent<Chest>(out Chest chest))
            {
                chest.OpenChest(false);
            }
        }

        private void OnDisable()
        {
            HideBossUi();
        }

        private void UpdateBossUi()
        {
            if (UIManager.instance == null)
                return;

            bool shouldShow = alive && IsBossUiAllowed();
            if (shouldShow)
            {
                string bossTitle = ResolveBossTitle();
                UIManager.instance.UpdateBossHp(bossTitle, currentHealth, maxHealth);
                UIManager.instance.SetBossHpVisible(true);
                bossUiVisible = true;
                return;
            }

            if (bossUiVisible)
                HideBossUi();
        }

        private bool IsBossUiAllowed()
        {
            if (!IsPlayerInChaseZone())
                return false;

            if (entityManager == null || playerCharacter == null)
                return false;

            return entityManager.IsInsideAnyKingCityInterior(playerCharacter.transform.position, 0f);
        }

        private void HideBossUi()
        {
            if (UIManager.instance != null)
                UIManager.instance.SetBossHpVisible(false);
            bossUiVisible = false;
        }

        private string ResolveBossTitle()
        {
            if (monsterBlueprint == null)
                return "BOSS";

            string nameText = monsterBlueprint.name;
            if (string.IsNullOrEmpty(nameText))
                nameText = "BOSS";

            return nameText.Replace("_Injected", string.Empty).Replace('_', ' ').Trim();
        }
    }
}
