using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerVitals : MonoBehaviour, IDamageable
{
    [SerializeField, Min(1)] private int maxHealth = 100;
    [SerializeField, Min(0)] private int potionCount = 3;
    [SerializeField, Min(1)] private int potionHealAmount = 35;

    public int MaxHealth => maxHealth;
    public int CurrentHealth { get; private set; }
    public int PotionCount => potionCount;
    public int PotionHealAmount => potionHealAmount;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        PlayerHudController hud = GetComponent<PlayerHudController>();
        if (keyboard != null && !(hud != null && hud.BlocksGameplayInput) && keyboard.tKey.wasPressedThisFrame)
        {
            UsePotion();
        }
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || CurrentHealth <= 0)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.CeilToInt(amount));
    }

    public bool UsePotion()
    {
        if (potionCount <= 0 || CurrentHealth >= maxHealth)
        {
            return false;
        }

        potionCount--;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + potionHealAmount);
        return true;
    }

    public void AddPotions(int amount)
    {
        potionCount = Mathf.Max(0, potionCount + amount);
    }
}
