using UnityEngine;

public class Cannonball : MonoBehaviour
{
    [HideInInspector] public Vector3 targetPos;
    public float speed = 30f;
    public float aoeRadius = 6.5f;
    public int minDamage = 150;
    public int maxDamage = 300;

    public GameObject boomEffect;
    public GameObject damageCanvas;
    [SerializeField] private string weapon5LandSfxResourcePath = "music/weapon5";
    [SerializeField, Range(0f, 1f)] private float weapon5LandSfxVolume = 0.5f;

    private static AudioSource weapon5LandAudioSource;
    private static AudioClip weapon5LandClip;
    private static string loadedWeapon5Path;

    private void Start()
    {
        transform.position = targetPos + new Vector3(0, 20f, 0);
    }

    private void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetPos) <= 0.05f)
        {
            Explode();
        }
    }

    private void EnsureWeapon5LandAudioSystem()
    {
        if (weapon5LandAudioSource == null)
        {
            GameObject host = GameObject.Find("Weapon5LandAudioHost");
            if (host == null)
            {
                host = new GameObject("Weapon5LandAudioHost");
                DontDestroyOnLoad(host);
            }

            weapon5LandAudioSource = host.GetComponent<AudioSource>();
            if (weapon5LandAudioSource == null)
                weapon5LandAudioSource = host.AddComponent<AudioSource>();

            weapon5LandAudioSource.playOnAwake = false;
            weapon5LandAudioSource.loop = false;
            weapon5LandAudioSource.spatialBlend = 0f;
        }

        if (weapon5LandClip == null || loadedWeapon5Path != weapon5LandSfxResourcePath)
        {
            loadedWeapon5Path = weapon5LandSfxResourcePath;
            weapon5LandClip = Resources.Load<AudioClip>(weapon5LandSfxResourcePath);
            if (weapon5LandClip == null)
                weapon5LandClip = Resources.Load<AudioClip>("Music/weapon5");
        }
    }

    private void TryPlayWeapon5LandSfx()
    {
        EnsureWeapon5LandAudioSystem();
        if (weapon5LandAudioSource == null || weapon5LandClip == null)
            return;

        weapon5LandAudioSource.clip = weapon5LandClip;
        weapon5LandAudioSource.volume = Mathf.Clamp01(weapon5LandSfxVolume * 2f);
        weapon5LandAudioSource.Play();
    }

    private void Explode()
    {
        TryPlayWeapon5LandSfx();
        CameraController.ShakeGlobal(1.15f, 0.4f);

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag("Enemy"))
                continue;

            ITakenDamage enemy = hit.GetComponent<ITakenDamage>();
            if (enemy != null && !enemy.isAttack)
            {
                int hi = maxDamage <= minDamage ? minDamage + 1 : maxDamage;
                int dmg = Random.Range(minDamage, hi);
                enemy.TakenDamage(dmg);

                if (damageCanvas != null)
                {
                    DamageNum damagable = Instantiate(damageCanvas, hit.transform.position, Quaternion.identity).GetComponent<DamageNum>();
                    damagable.ShowDamage(dmg);
                }
            }
        }

        if (boomEffect != null)
        {
            Instantiate(boomEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, aoeRadius);
    }
}