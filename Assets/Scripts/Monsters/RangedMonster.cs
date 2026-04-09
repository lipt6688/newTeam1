using System.Collections;
using UnityEngine;

namespace Vampire
{
    public class RangedMonster : Monster
    {
        public enum State
        {
            Walking,
            Shooting
        }

        [SerializeField] protected Transform projectileSpawnPosition;
        protected new RangedMonsterBlueprint monsterBlueprint;
        protected float timeSinceLastAttack;
        protected State state;
        protected float outOfRangeTime;
        protected int projectileIndex;
        protected LayerMask effectiveTargetLayer;
        protected float safeAttackInterval = 0.8f;
        protected float safeRange = 3.5f;
        protected bool skirmishArchetype;

        public override void Setup(int monsterIndex, Vector2 position, MonsterBlueprint monsterBlueprint, float hpBuff = 0)
        {
            base.Setup(monsterIndex, position, monsterBlueprint, hpBuff);
            this.monsterBlueprint = (RangedMonsterBlueprint) monsterBlueprint;
            this.monsterBlueprint.atk = Mathf.Min(this.monsterBlueprint.atk, 2f);
            skirmishArchetype = StableRangedSkirmishArchetype(monsterIndex, position);
            projectileIndex = entityManager.AddPoolForProjectile(this.monsterBlueprint.projectilePrefab);
            effectiveTargetLayer = this.monsterBlueprint.targetLayer;
            if (playerCharacter != null)
                effectiveTargetLayer |= 1 << playerCharacter.gameObject.layer;
            outOfRangeTime = 0;
            projectileSpawnPosition = projectileSpawnPosition != null ? projectileSpawnPosition : transform;
            safeAttackInterval = 1f / Mathf.Max(0.15f, this.monsterBlueprint.atkspeed);
            safeRange = Mathf.Max(0.8f, this.monsterBlueprint.range);
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!alive || playerCharacter == null || monsterBlueprint == null || rb == null || entityManager == null || entityManager.Grid == null)
                return;

            if (BlockedByStealthAmbush())
                return;

            if (HandleKingCityCalmBehavior())
            {
                entityManager.Grid.UpdateClient(this);
                return;
            }

            if (alive)
            {
                Vector2 toPlayer = (playerCharacter.transform.position - transform.position);
                float distance = toPlayer.magnitude;
                Vector2 dirToPlayer = distance > 0.0001f ? toPlayer / distance : Vector2.right;
                Vector2 perp = new Vector2(-dirToPlayer.y, dirToPlayer.x);
                bool behindCover = UseRangedGuerrillaCover(skirmishArchetype);
                float engageRange = behindCover ? Mathf.Max(safeRange * 1.65f, 7f) : safeRange;
                float strafePhase = Mathf.Sin(Time.time * 2.05f + monsterIndex * 0.31f);
                switch (state)
                {
                    case State.Walking:
                    {
                        Vector2 accelDir;
                        if (behindCover)
                            accelDir = (dirToPlayer * 0.42f + perp * strafePhase * 0.78f).normalized;
                        else
                            accelDir = (-dirToPlayer * 0.62f + perp * (strafePhase >= 0f ? 1f : -1f) * 0.82f).normalized;

                        rb.velocity += accelDir * monsterBlueprint.acceleration * Time.fixedDeltaTime;
                        entityManager.Grid.UpdateClient(this);
                        if (distance <= engageRange)
                        {
                            state = State.Shooting;
                            monsterSpriteAnimator.StopAnimating();
                        }
                        break;
                    }

                    case State.Shooting:
                        timeSinceLastAttack += Time.fixedDeltaTime;
                        if (!behindCover && distance > engageRange * 0.55f)
                        {
                            rb.velocity += (-dirToPlayer * 0.55f + perp * strafePhase * 0.65f).normalized * monsterBlueprint.acceleration * Time.fixedDeltaTime * 0.65f;
                        }
                        else if (behindCover)
                        {
                            rb.velocity += perp * strafePhase * monsterBlueprint.acceleration * Time.fixedDeltaTime * 0.35f;
                        }

                        if (timeSinceLastAttack >= safeAttackInterval)
                        {
                            LaunchProjectile(dirToPlayer);
                            timeSinceLastAttack = 0;
                        }
                        if (distance <= engageRange)
                            outOfRangeTime = 0;
                        else
                            outOfRangeTime += Time.deltaTime;
                        if (outOfRangeTime > monsterBlueprint.timeAllowedOutsideRange)
                        {
                            state = State.Walking;
                            monsterSpriteAnimator.StartAnimating();
                        }
                        break;
                }
                // if (!knockedBack && rb.velocity.magnitude > monsterBlueprint.movespeed)
                //      rb.velocity = rb.velocity.normalized * monsterBlueprint.movespeed;
            }
        }

        protected void LaunchProjectile(Vector2 direction)
        {
            if (projectileSpawnPosition == null)
                return;
            float mult = monsterBlueprint.projectileDamageMultiplier > 0.01f ? monsterBlueprint.projectileDamageMultiplier : 12f;
            float dmg = monsterBlueprint.atk * mult;
            Projectile projectile = entityManager.SpawnProjectile(projectileIndex, projectileSpawnPosition.position, dmg, 0, monsterBlueprint.projectileSpeed, effectiveTargetLayer);
            projectile.Launch(direction);
        }
    }
}
