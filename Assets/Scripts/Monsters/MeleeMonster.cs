using System.Collections;
using UnityEngine;

namespace Vampire
{
    public class MeleeMonster : Monster
    {
        protected new MeleeMonsterBlueprint monsterBlueprint;
        protected float timeSinceLastAttack;

        public override void Setup(int monsterIndex, Vector2 position, MonsterBlueprint monsterBlueprint, float hpBuff = 0)
        {
            base.Setup(monsterIndex, position, monsterBlueprint, hpBuff);
            this.monsterBlueprint = (MeleeMonsterBlueprint) monsterBlueprint;
        }

        protected override void Update()
        {
            base.Update();
            // Attack cooldown
            timeSinceLastAttack += Time.deltaTime;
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

            Vector2 moveDirection = (playerCharacter.transform.position - transform.position).normalized;
            rb.velocity += moveDirection * monsterBlueprint.acceleration * Time.fixedDeltaTime;
            entityManager.Grid.UpdateClient(this);

            // Vector2 f = Vector2.zero;
            // int count = 0;
            // foreach (ISpatialHashGridClient client in entityManager.Grid.FindNearbyInRadius(Position, 2))
            // {
            //     if (client != (ISpatialHashGridClient)this)
            //     {
            //         Vector2 diff = Position - client.Position;
            //         float dist = diff.magnitude;
            //         diff /= dist;
            //         f += diff / dist;
            //         count++;
            //     }
            // }
            // if (count > 0)
            //     f /= count;
            // rb.velocity += f * 0.1f * monsterBlueprint.acceleration * Time.fixedDeltaTime;
            // if (!knockedBack && rb.velocity.magnitude > monsterBlueprint.movespeed)
            //      rb.velocity = rb.velocity.normalized * monsterBlueprint.movespeed;
        }

        void OnCollisionStay2D(Collision2D col)
        {
            if (col == null || col.collider == null || playerCharacter == null || monsterBlueprint == null)
                return;

            if (kingCityCalmActive)
                return;

            bool hitsPlayer = col.collider.CompareTag("Player") || col.collider.GetComponentInParent<PlayerHealth>() != null;
            if (!hitsPlayer)
                return;

            bool layerAllows = (monsterBlueprint.meleeLayer & (1 << col.collider.gameObject.layer)) != 0;
            bool fallbackAllows = monsterBlueprint.meleeLayer.value == 0;
            float attackInterval = monsterBlueprint.atkspeed > 0.01f ? 1.0f / monsterBlueprint.atkspeed : 1.0f;

            if (alive && (layerAllows || fallbackAllows) && timeSinceLastAttack >= attackInterval)
            {
                playerCharacter.TakeDamage(WorldLevelRuntime.ScaleDamage(monsterBlueprint.atk));
                timeSinceLastAttack = Mathf.Repeat(timeSinceLastAttack, attackInterval);
                PlayAttackAnimationIfAvailable(0.12f);
            }
        }
    }
}
