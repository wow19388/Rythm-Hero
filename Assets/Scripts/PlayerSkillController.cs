using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerSkillController : MonoBehaviour
{
    private const int SkillSlotCount = 3;

    [SerializeField, Min(0f)] private float firstSkillCooldown = 8f;
    [SerializeField, Min(0f)] private float secondSkillCooldown = 10f;
    [SerializeField, Min(0f)] private float thirdSkillCooldown = 12f;

    private float[] cooldownRemaining;

    public event Action<int> SkillActivated;

    private void Awake()
    {
        cooldownRemaining = new float[SkillSlotCount];
    }

    private void Update()
    {
        for (int i = 0; i < cooldownRemaining.Length; i++)
        {
            cooldownRemaining[i] = Mathf.Max(0f, cooldownRemaining[i] - Time.deltaTime);
        }

        Keyboard keyboard = Keyboard.current;
        PlayerHudController hud = GetComponent<PlayerHudController>();
        if (keyboard == null || (hud != null && hud.BlocksGameplayInput))
        {
            return;
        }

        if (keyboard.zKey.wasPressedThisFrame) TryActivate(0);
        if (keyboard.xKey.wasPressedThisFrame) TryActivate(1);
        if (keyboard.cKey.wasPressedThisFrame) TryActivate(2);
    }

    public bool TryActivate(int slot)
    {
        if (slot < 0 || slot >= SkillSlotCount || cooldownRemaining[slot] > 0f)
        {
            return false;
        }

        cooldownRemaining[slot] = GetCooldownDuration(slot);
        SkillActivated?.Invoke(slot);
        return true;
    }

    public string GetSkillName(int slot)
    {
        return slot >= 0 && slot < SkillSlotCount ? $"스킬 {slot + 1}" : string.Empty;
    }

    public string GetKeyName(int slot)
    {
        return slot switch
        {
            0 => "Z",
            1 => "X",
            2 => "C",
            _ => string.Empty
        };
    }

    public float GetCooldownDuration(int slot)
    {
        return slot switch
        {
            0 => firstSkillCooldown,
            1 => secondSkillCooldown,
            2 => thirdSkillCooldown,
            _ => 0f
        };
    }

    public float GetCooldownRemaining(int slot)
    {
        return slot >= 0 && slot < SkillSlotCount ? cooldownRemaining[slot] : 0f;
    }
}
