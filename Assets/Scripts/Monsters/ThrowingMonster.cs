using System.Collections;
using UnityEngine;

namespace Vampire
{
    public class ThrowingMonster : Monster
    {
        public enum State
        {
            Walking,
            Shooting
        }

        [SerializeField] protected Transform throwableSpawnPosition;
        protected new ThrowingMonsterBlueprint monsterBlueprint;
        protected float timeSinceLastAttack;
        protected State state;
        protected float outOfRangeTime;
        protected int throwableIndex;
        protected LayerMask effectiveTargetLayer;
        protected float safeAttackInterval = 0.95f;
        protected float safeRange = 3.2f;
        protected bool skirmishArchetype;

        public override void Setup(int monsterIndex, Vector2 position, MonsterBlueprint monsterBlueprint, float hpBuff = 0)
        {
            base.Setup(monsterIndex, position, monsterBlueprint, hpBuff);
            this.monsterBlueprint = (ThrowingMonsterBlueprint) monsterBlueprint;
            this.monsterBlueprint.atk = Mathf.Min(this.monsterBlueprint.atk, 2f);
            skirmishArchetype = StableRangedSkirmishArchetype(monsterIndex, position);
            throwableIndex = entityManager.AddPoolForThrowable(this.monsterBlueprint.throwablePrefab);
            effectiveTargetLayer = this.monsterBlueprint.targetLayer;
            if (playerCharacter != null)
                effectiveTargetLayer |= 1 << playerCharacter.gameObject.layer;
            outOfRangeTime = 0;
            throwableSpawnPosition = throwableSpawnPosition != null ? throwableSpawnPosition : transform;
            safeAttackInterval = 1f / Mathf.Max(0.15f, this.monsterBlueprint.atkspeed);
            safeRange = Mathf.Max(0.8f, this.monsterBlueprint.range);
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!alive || playerCharacter == null || monsterBlueprint == null || rb == null)
                return;

            if (BlockedByStealthAmbush())
                return;

            if (HandleKingCityCalmBehavior())
                return;

            if (alive)
            {
                Vector2 toPlayer = (playerCharacter.transform.position - transform.position);
                float distance = toPlayer.magnitude;
                Vector2 dirToPlayer = distance > 0.0001f ? toPlayer / distance : Vector2.right;
                Vector2 perp = new Vector2(-dirToPlayer.y, dirToPlayer.x);
                bool behindCover = UseRangedGuerrillaCover(skirmishArchetype);
                float engageRange = behindCover ? Mathf.Max(safeRange * 1.65f, 7f) : safeRange;
                float strafePhase = Mathf.Sin(Time.time * 1.95f + monsterIndex * 0.27f);
                switch (state)
                {
                    case State.Walking:
                    {
                        Vector2 accelDir = behindCover
                            ? (dirToPlayer * 0.4f + perp * strafePhase * 0.75f).normalized
                            : (-dirToPlayer * 0.58f + perp * (strafePhase >= 0f ? 1f : -1f) * 0.8f).normalized;
                        rb.velocity += accelDir * monsterBlueprint.acceleration * Time.fixedDeltaTime;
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
                            rb.velocity += (-dirToPlayer * 0.5f + perp * strafePhase * 0.6f).normalized * monsterBlueprint.acceleration * Time.fixedDeltaTime * 0.6f;
                        else if (behindCover)
                            rb.velocity += perp * strafePhase * monsterBlueprint.acceleration * Time.fixedDeltaTime * 0.32f;

                        if (timeSinceLastAttack >= safeAttackInterval)
                        {
                            LaunchThrowable(playerCharacter.transform.position);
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

        protected void LaunchThrowable(Vector2 targetPosition)
        {
            if (throwableSpawnPosition == null)
                return;
            float mult = monsterBlueprint.throwableDamageMultiplier > 0.01f ? monsterBlueprint.throwableDamageMultiplier : 12f;
            float dmg = monsterBlueprint.atk * mult;
            Throwable throwable = entityManager.SpawnThrowable(throwableIndex, throwableSpawnPosition.position, dmg, 0, -909, effectiveTargetLayer);
            targetPosition += playerCharacter.Velocity * throwable.ThrowTime;
            throwable.Throw(targetPosition);
        }

        public override IEnumerator Killed(bool killedByPlayer = true)
        {
            LaunchThrowable(transform.position);
            yield return base.Killed(killedByPlayer);
        }
    }
}
