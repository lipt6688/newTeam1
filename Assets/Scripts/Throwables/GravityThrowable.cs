using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Vampire
{
    public class GravityThrowable : Throwable
    {
        [SerializeField] protected GameObject gravityWell;
        [SerializeField] protected ParticleSystem wellParticles;
        [SerializeField] protected float gravityRadius = 1;
        [SerializeField] protected float gravityForce = 1;
        [SerializeField] protected float gravityDuration = 1;
        [SerializeField] protected float cutoffRadius = 0.2f;

        protected override void Explode()
        {
            StartCoroutine(Gravity());
        }

protected IEnumerator Gravity()
        {
            if (gravityWell != null)
                gravityWell.SetActive(true);
            if (throwableSpriteRenderer != null)
                throwableSpriteRenderer.enabled = false;

            if (wellParticles != null)
            {
                ParticleSystem.EmissionModule emission = wellParticles.emission;
                emission.enabled = true;
            }

            float currentRadius = 0;
            float t = 0;
            while (t < 1.0f)
            {
                currentRadius = gravityRadius * t;
                if (gravityWell != null)
                    gravityWell.transform.localScale = Vector2.one * currentRadius * 2;
                ApplyGravity(currentRadius);
                t += Time.deltaTime * 3;
                yield return null;
            }

            if (gravityWell != null)
                gravityWell.transform.localScale = Vector2.one * gravityRadius * 2;

            t = 0;
            while (t < gravityDuration)
            {
                ApplyGravity(gravityRadius);
                t += Time.deltaTime;
                yield return null;
            }

            t = 1.0f;
            while (t > 0)
            {
                currentRadius = gravityRadius * t;
                if (gravityWell != null)
                    gravityWell.transform.localScale = Vector2.one * currentRadius * 2;
                ApplyGravity(currentRadius);
                t -= Time.deltaTime * 3;
                yield return null;
            }

            if (gravityWell != null)
                gravityWell.transform.localScale = Vector2.zero;
            if (wellParticles != null)
            {
                ParticleSystem.EmissionModule emission = wellParticles.emission;
                emission.enabled = false;
            }
            if (gravityWell != null)
                gravityWell.SetActive(false);
            if (throwableSpriteRenderer != null)
                throwableSpriteRenderer.enabled = true;
            DestroyThrowable();
        }

protected void ApplyGravity(float radius)
        {
            Collider2D[] hitColliders = Physics2D.OverlapCircleAll(transform.position, radius, targetLayer);
            foreach (Collider2D collider in hitColliders)
            {
                if (collider == null)
                    continue;

                Vector2 dir = transform.position - collider.transform.position;
                float r2 = dir.magnitude;
                if (r2 <= cutoffRadius)
                    continue;

                IDamageable damageable = collider.GetComponentInParent<IDamageable>();
                if (damageable == null)
                    continue;

                damageable.Knockback(Time.deltaTime * gravityForce / r2 * dir.normalized);
            }
        }
    }
}
