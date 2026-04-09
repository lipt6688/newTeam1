using System.Collections;
using UnityEngine;

namespace Vampire
{
    public class BoomerangMonster : Monster
    {
        [SerializeField] protected Transform boomerangSpawnPosition;
        protected new BoomerangMonsterBlueprint monsterBlueprint;
        protected float timeSinceLastBoomerangAttack;
        protected float timeSinceLastMeleeAttack;
        protected float outOfRangeTime;
        protected int boomerangIndex;
        protected LayerMask effectiveTargetLayer;
        protected float safeBoomerangInterval = 1f;
        protected float safeRange = 3.4f;
        protected bool skirmishArchetype;

        public override void Setup(int monsterIndex, Vector2 position, MonsterBlueprint monsterBlueprint, float hpBuff = 0)
        {
            base.Setup(monsterIndex, position, monsterBlueprint, hpBuff);
            this.monsterBlueprint = (BoomerangMonsterBlueprint) monsterBlueprint;
            this.monsterBlueprint.atk = Mathf.Min(this.monsterBlueprint.atk, 2f);
            skirmishArchetype = StableRangedSkirmishArchetype(monsterIndex, position);
            boomerangIndex = entityManager.AddPoolForBoomerang(this.monsterBlueprint.boomerangPrefab);
            effectiveTargetLayer = this.monsterBlueprint.targetLayer;
            if (playerCharacter != null)
                effectiveTargetLayer |= 1 << playerCharacter.gameObject.layer;
            outOfRangeTime = 0;
            boomerangSpawnPosition = boomerangSpawnPosition != null ? boomerangSpawnPosition : transform;
            safeBoomerangInterval = 1f / Mathf.Max(0.15f, this.monsterBlueprint.boomerangAttackSpeed);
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

            Vector2 toPlayer = (playerCharacter.transform.position - transform.position);
            float distance = toPlayer.magnitude;
            Vector2 dirToPlayer = distance > 0.0001f ? toPlayer / distance : Vector2.right;
            Vector2 perp = new Vector2(-dirToPlayer.y, dirToPlayer.x);
            bool behindCover = UseRangedGuerrillaCover(skirmishArchetype);
            float engageRange = behindCover ? Mathf.Max(safeRange * 1.65f, 7f) : safeRange;
            float strafePhase = Mathf.Sin(Time.time * 2f + monsterIndex * 0.29f);
            entityManager.Grid.UpdateClient(this);
            timeSinceLastBoomerangAttack += Time.fixedDeltaTime;
            if (distance <= engageRange)
            {
                Vector2 accel = behindCover
                    ? (dirToPlayer * 0.35f + perp * strafePhase * 0.7f).normalized
                    : (-dirToPlayer * 0.45f + perp * strafePhase * 0.65f).normalized;
                rb.velocity += accel * monsterBlueprint.acceleration * Time.fixedDeltaTime * 0.5f;
                if (timeSinceLastBoomerangAttack >= safeBoomerangInterval)
                {
                    ThrowBoomerang(playerCharacter.transform.position);
                    timeSinceLastBoomerangAttack = 0;
                }
            }
            else
            {
                Vector2 accel = behindCover
                    ? (dirToPlayer * 0.42f + perp * strafePhase * 0.72f).normalized
                    : (-dirToPlayer * 0.55f + perp * (strafePhase >= 0f ? 1f : -1f) * 0.75f).normalized;
                rb.velocity += accel * monsterBlueprint.acceleration * Time.fixedDeltaTime;
            }
        }

        protected void ThrowBoomerang(Vector2 targetPosition)
        {
            if (boomerangSpawnPosition == null)
                return;
            float mult = monsterBlueprint.boomerangDamageMultiplier > 0.01f ? monsterBlueprint.boomerangDamageMultiplier : 12f;
            float baseHit = monsterBlueprint.boomerangDamage > 0.05f ? monsterBlueprint.boomerangDamage : monsterBlueprint.atk;
            float dmg = baseHit * mult;
            Boomerang boomerang = entityManager.SpawnBoomerang(boomerangIndex, boomerangSpawnPosition.position, dmg, 0, monsterBlueprint.throwRange, monsterBlueprint.throwTime, effectiveTargetLayer);
            boomerang.Throw(boomerangSpawnPosition, targetPosition);
        }

        void OnCollisionStay2D(Collision2D col)
        {
            if (kingCityCalmActive)
                return;

            if (((effectiveTargetLayer & (1 << col.collider.gameObject.layer)) != 0) && timeSinceLastMeleeAttack >= 1.0f/monsterBlueprint.atkspeed)
            {
                playerCharacter.TakeDamage(WorldLevelRuntime.ScaleDamage(monsterBlueprint.atk));
                timeSinceLastMeleeAttack = 0;
            }
        }
    }
}
