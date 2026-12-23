using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerSkillController : MonoBehaviour
{
    private const int SkillSlotCount = 3;
    private const string NoteSkillName = "음표 발사";
    private const float NoteSpeed = 8f;
    private const float NoteLifetime = 1.5f;

    [SerializeField, Min(0f)] private float firstSkillCooldown = 1f;
    [SerializeField, Min(0f)] private float secondSkillCooldown = 10f;
    [SerializeField, Min(0f)] private float thirdSkillCooldown = 12f;
    [SerializeField] private string[] equippedSkillNames = { NoteSkillName, "", "" };

    private float[] cooldownRemaining;
    private Sprite noteSprite;

    public event Action<int> SkillActivated;

    private void Awake()
    {
        cooldownRemaining = new float[SkillSlotCount];
        if (equippedSkillNames == null || equippedSkillNames.Length != SkillSlotCount)
        {
            string[] resizedNames = new string[SkillSlotCount];
            if (equippedSkillNames != null)
            {
                Array.Copy(equippedSkillNames, resizedNames, Mathf.Min(equippedSkillNames.Length, SkillSlotCount));
            }
            equippedSkillNames = resizedNames;
        }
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
        if (!HasEquippedSkill(slot) || cooldownRemaining[slot] > 0f)
        {
            return false;
        }

        if (GetSkillName(slot) == NoteSkillName && !TryLaunchNote())
        {
            return false;
        }

        cooldownRemaining[slot] = GetCooldownDuration(slot);
        SkillActivated?.Invoke(slot);
        return true;
    }

    private bool TryLaunchNote()
    {
        Mouse mouse = Mouse.current;
        Camera aimCamera = Camera.main;
        if (mouse == null || aimCamera == null)
        {
            return false;
        }

        Vector3 origin = transform.position;
        Ray aimRay = aimCamera.ScreenPointToRay(mouse.position.ReadValue());
        Plane playPlane = new Plane(Vector3.forward, origin);
        if (!playPlane.Raycast(aimRay, out float distance))
        {
            return false;
        }

        Vector2 direction = aimRay.GetPoint(distance) - origin;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return false;
        }
        direction.Normalize();

        if (noteSprite == null)
        {
            noteSprite = Resources.Load<Sprite>("NoteProjectile");
            if (noteSprite == null)
            {
                return false;
            }
        }

        GameObject note = new GameObject("Note Projectile");
        note.transform.position = origin + (Vector3)(direction * 0.25f);
        SpriteRenderer renderer = note.AddComponent<SpriteRenderer>();
        renderer.sprite = noteSprite;
        renderer.sortingOrder = 10;

        Rigidbody2D body = note.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.linearVelocity = direction * NoteSpeed;
        Destroy(note, NoteLifetime);
        return true;
    }

    public bool HasEquippedSkill(int slot)
    {
        return slot >= 0 && slot < SkillSlotCount && !string.IsNullOrWhiteSpace(equippedSkillNames[slot]);
    }

    public bool EquipSkill(int slot, string skillName)
    {
        if (slot < 0 || slot >= SkillSlotCount || string.IsNullOrWhiteSpace(skillName))
        {
            return false;
        }

        equippedSkillNames[slot] = skillName.Trim();
        cooldownRemaining[slot] = 0f;
        return true;
    }

    public void UnequipSkill(int slot)
    {
        if (slot < 0 || slot >= SkillSlotCount)
        {
            return;
        }

        equippedSkillNames[slot] = string.Empty;
        cooldownRemaining[slot] = 0f;
    }

    public string GetSkillName(int slot)
    {
        return HasEquippedSkill(slot) ? equippedSkillNames[slot] : string.Empty;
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
