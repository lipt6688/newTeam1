using UnityEngine;

[DisallowMultipleComponent]
public class PressFHeal : MonoBehaviour
{
    [SerializeField] private KeyCode healKey = KeyCode.F;
    [SerializeField] private int healAmount = 25;
    [SerializeField] private int hardHpCap = 200;
    [SerializeField] private PlayerHealth playerHealth;

    private System.Reflection.FieldInfo hpField;
    private System.Reflection.FieldInfo maxHpField;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>() ?? FindObjectOfType<PlayerHealth>();

        System.Type t = typeof(PlayerHealth);
        hpField = t.GetField("hp", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        maxHpField = t.GetField("maxHp", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(healKey))
            return;

        if (playerHealth == null)
            playerHealth = FindObjectOfType<PlayerHealth>();
        if (playerHealth == null)
            return;

        playerHealth.Heal(Mathf.Max(1, healAmount));
        EnforceHardCap();
    }

    private void EnforceHardCap()
    {
        if (hpField == null || maxHpField == null)
            return;

        int maxHp = (int)maxHpField.GetValue(playerHealth);
        int hp = (int)hpField.GetValue(playerHealth);

        int allowedMax = Mathf.Min(hardHpCap, Mathf.Max(1, maxHp));
        if (maxHp > hardHpCap)
            maxHpField.SetValue(playerHealth, allowedMax);

        int clampedHp = Mathf.Clamp(hp, 0, allowedMax);
        if (clampedHp != hp)
            hpField.SetValue(playerHealth, clampedHp);

        if (UIManager.instance != null)
            UIManager.instance.UpdateHp(clampedHp, allowedMax);
    }
}
