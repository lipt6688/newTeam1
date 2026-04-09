using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WizardBullet : MonoBehaviour
{
    [HideInInspector] public int id;
    [SerializeField] private float bulletSpeed = 3;
    [SerializeField] private float hitCheckRadius = 0.18f;

    public GameObject BulletEffect;

    public void Update()
    {
        if (id == 0)
            transform.Translate(-bulletSpeed * Time.deltaTime, bulletSpeed * Time.deltaTime, 0);
        if (id == 1)
            transform.Translate(bulletSpeed * Time.deltaTime, bulletSpeed * Time.deltaTime, 0);
        //if (id == 2)
            //transform.Translate(0, bulletSpeed * Time.deltaTime, 0);
        if (id == 3)
            transform.Translate(-bulletSpeed * Time.deltaTime, -bulletSpeed * Time.deltaTime, 0);
        if (id == 4)
            transform.Translate(bulletSpeed * Time.deltaTime, -bulletSpeed * Time.deltaTime, 0);

        TryManualHitPlayer();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null)
            return;

        HandleHit(collision.collider);
    }

    private void HandleHit(Collider2D other)
    {
        if (other == null)
            return;

        if (other.CompareTag("Wall"))
        {
            SpawnImpactAndDestroy();
            return;
        }

        ITakenDamage damageable = ResolveDamageTarget(other);
        if (damageable == null)
            return;

        damageable.TakenDamage(1);
        CameraController.ShakeGlobal(0.5f);
        SpawnImpactAndDestroy();
    }

    private void TryManualHitPlayer()
    {
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(transform.position, Mathf.Max(0.02f, hitCheckRadius));
        for (int i = 0; i < overlaps.Length; i++)
        {
            Collider2D overlap = overlaps[i];
            if (overlap == null)
                continue;

            ITakenDamage damageable = ResolveDamageTarget(overlap);
            if (damageable == null)
                continue;

            damageable.TakenDamage(1);
            CameraController.ShakeGlobal(0.5f);
            SpawnImpactAndDestroy();
            return;
        }
    }

    private static ITakenDamage ResolveDamageTarget(Collider2D other)
    {
        if (other == null)
            return null;

        ITakenDamage damageable = other.GetComponentInParent<ITakenDamage>();
        if (damageable != null)
            return damageable;

        Transform t = other.transform;
        while (t != null)
        {
            if (t.CompareTag("Player"))
                return t.GetComponent<ITakenDamage>() ?? Object.FindObjectOfType<PlayerHealth>();

            t = t.parent;
        }

        return null;
    }

    private void SpawnImpactAndDestroy()
    {
        if (BulletEffect != null)
            Instantiate(BulletEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
