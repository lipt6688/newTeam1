using System.Collections.Generic;
using UnityEngine;
using Vampire;

public class PlayerStealthController : MonoBehaviour
{
    private const float StealthDurationSeconds = 5f;

    [SerializeField] private KeyCode toggleKey = KeyCode.E;
    [SerializeField, Range(0.05f, 0.9f)] private float stealthAlpha = 0.22f;

    private EntityManager entityManager;
    private bool isStealthed;
    private float stealthEndsAt;
    private float nextStealthAllowedAt;
    private SpriteRenderer[] targetRenderers;
    private readonly Dictionary<SpriteRenderer, Color> originalRendererColors = new Dictionary<SpriteRenderer, Color>();

    public float GetCooldownRemaining()
    {
        return Mathf.Max(0f, nextStealthAllowedAt - Time.time);
    }

    public void Init(EntityManager manager)
    {
        entityManager = manager;
        RefreshTargetRenderers();
    }

    private void Update()
    {
        if (!isStealthed && Input.GetKeyDown(toggleKey) && Time.time >= nextStealthAllowedAt)
        {
            EnterStealth();
            return;
        }

        if (!isStealthed)
            return;

        if (Time.time >= stealthEndsAt)
            ExitStealth();
    }

    private void LateUpdate()
    {
        // Some animator clips rewrite SpriteRenderer color every frame.
        if (isStealthed)
            ApplyStealthVisuals();
    }

    private void EnterStealth()
    {
        if (isStealthed)
            return;

        isStealthed = true;
        stealthEndsAt = Time.time + StealthDurationSeconds;
        nextStealthAllowedAt = Time.time + PlayerSkillCooldownTuning.CurrentCooldownSeconds;
        ApplyStealthVisuals();
        if (entityManager != null)
            entityManager.SetPlayerStealthActive(true);
    }

    public void ApplyCooldownReductionImmediately(float oldCooldownSeconds, float newCooldownSeconds)
    {
        float reduction = Mathf.Max(0f, oldCooldownSeconds - newCooldownSeconds);
        if (reduction <= 0f)
            return;
        if (Time.time >= nextStealthAllowedAt)
            return;

        nextStealthAllowedAt = Mathf.Max(Time.time, nextStealthAllowedAt - reduction);
    }

    private void ExitStealth()
    {
        if (!isStealthed)
            return;

        isStealthed = false;
        RestoreVisuals();
        if (entityManager != null)
            entityManager.SetPlayerStealthActive(false);
    }

    private void ApplyStealthVisuals()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
            RefreshTargetRenderers();

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            SpriteRenderer renderer = targetRenderers[i];
            if (renderer == null)
                continue;

            if (!originalRendererColors.ContainsKey(renderer))
                originalRendererColors.Add(renderer, renderer.color);

            Color c = originalRendererColors[renderer];
            renderer.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(stealthAlpha));
        }
    }

    private void RefreshTargetRenderers()
    {
        // Prefer body renderers directly on the player object so weapon visuals are excluded.
        SpriteRenderer[] local = GetComponents<SpriteRenderer>();
        if (local != null && local.Length > 0)
        {
            targetRenderers = local;
            return;
        }

        List<SpriteRenderer> filtered = new List<SpriteRenderer>();
        SpriteRenderer[] all = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < all.Length; i++)
        {
            SpriteRenderer sr = all[i];
            if (sr == null)
                continue;

            string n = sr.gameObject.name;
            if (n.Contains("Visual") || n.Contains("Weapon") || n.Contains("Saber") || n.Contains("Rifle") || n.Contains("Cannon") || n.Contains("Gatling") || n.Contains("Shotgun"))
                continue;

            filtered.Add(sr);
        }

        targetRenderers = filtered.ToArray();
    }

    private void RestoreVisuals()
    {
        var deadKeys = new List<SpriteRenderer>();
        foreach (var pair in originalRendererColors)
        {
            if (pair.Key == null)
            {
                deadKeys.Add(pair.Key);
                continue;
            }

            pair.Key.color = pair.Value;
        }

        for (int i = 0; i < deadKeys.Count; i++)
            originalRendererColors.Remove(deadKeys[i]);
    }

    private void OnDisable()
    {
        if (!isStealthed)
            return;

        ExitStealth();
    }

    private void OnDestroy()
    {
        if (isStealthed)
            ExitStealth();
    }
}
