using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum SkillRarity
{
    Common,
    Rare,
    SuperRare,
    Heroic,
    Legendary,
    Mythic
}

public sealed class PlayerSkillController : MonoBehaviour
{
    private const int SkillSlotCount = 3;
    public const float RhythmDuration = 3f;
    public const int MaxRhythmBeats = 8;
    private const string NoteSkillName = "음표 발사";
    private const float NoteSpeed = 8f;
    private const float NoteLifetime = 1.5f;

    [SerializeField, Min(0f)] private float firstSkillCooldown = 1f;
    [SerializeField, Min(0f)] private float secondSkillCooldown = 10f;
    [SerializeField, Min(0f)] private float thirdSkillCooldown = 12f;
    [SerializeField] private string[] equippedSkillNames = { NoteSkillName, "", "" };
    [SerializeField] private SkillRarity[] equippedSkillRarities = new SkillRarity[SkillSlotCount];

    private float[] cooldownRemaining;
    private Sprite noteSprite;
    private readonly int[] beatKeys = new int[MaxRhythmBeats];
    private int rhythmSlot = -1;
    private int beatCount;
    private int nextBeat;
    private float hitWindow;
    private double rhythmStart;

    public event Action<int> SkillActivated;
    public event Action<string> RhythmFailed;
    public bool IsRhythmActive => rhythmSlot >= 0;
    public Vector2 LastCastDirection { get; private set; }
    public int RhythmBeatCount => beatCount;
    public int NextRhythmBeat => nextBeat;
    public float RhythmElapsed => (float)(Time.unscaledTimeAsDouble - rhythmStart);
    public float RhythmHitWindow => hitWindow;
    public string RhythmSkillName => GetSkillName(rhythmSlot);
    public string RhythmRarityName => GetRarity(rhythmSlot) switch
    {
        SkillRarity.Rare => "희귀",
        SkillRarity.SuperRare => "초희귀",
        SkillRarity.Heroic => "영웅",
        SkillRarity.Legendary => "전설",
        SkillRarity.Mythic => "신화",
        _ => "일반"
    };

    public float GetBeatTime(int beat) => Mathf.Lerp(0.6f, 2.65f, (float)beat / (beatCount - 1));
    public char GetBeatKey(int beat) => "RFV"[beatKeys[beat]];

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
        Array.Resize(ref equippedSkillRarities, SkillSlotCount);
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
            rhythmSlot = -1;
            return;
        }

        if (IsRhythmActive)
        {
            UpdateRhythm(keyboard);
            return;
        }

        if (keyboard.zKey.wasPressedThisFrame) TryActivate(0);
        if (keyboard.xKey.wasPressedThisFrame) TryActivate(1);
        if (keyboard.cKey.wasPressedThisFrame) TryActivate(2);
    }

    public bool TryActivate(int slot)
    {
        PlayerHudController hud = GetComponent<PlayerHudController>();
        if (IsRhythmActive || !HasEquippedSkill(slot) || cooldownRemaining[slot] > 0f ||
            (hud != null && hud.BlocksGameplayInput))
        {
            return false;
        }

        int difficulty = (int)GetRarity(slot);
        beatCount = 3 + difficulty;
        hitWindow = Mathf.Lerp(0.25f, 0.085f, difficulty / 5f);
        for (int i = 0; i < beatCount; i++)
        {
            beatKeys[i] = difficulty == 0 ? i : UnityEngine.Random.Range(0, 3);
        }

        rhythmSlot = slot;
        nextBeat = 0;
        rhythmStart = Time.unscaledTimeAsDouble;
        return true;
    }

    private void UpdateRhythm(Keyboard keyboard)
    {
        float elapsed = RhythmElapsed;
        float offset = elapsed - GetBeatTime(nextBeat);
        if (elapsed >= RhythmDuration || offset > hitWindow)
        {
            FailRhythm("박자를 놓쳤어요");
            return;
        }

        bool rPressed = keyboard.rKey.wasPressedThisFrame;
        bool fPressed = keyboard.fKey.wasPressedThisFrame;
        bool vPressed = keyboard.vKey.wasPressedThisFrame;
        int pressCount = (rPressed ? 1 : 0) + (fPressed ? 1 : 0) + (vPressed ? 1 : 0);
        if (pressCount == 0)
        {
            return;
        }

        int key = rPressed ? 0 : fPressed ? 1 : 2;
        if (pressCount != 1 || key != beatKeys[nextBeat] || offset < -hitWindow)
        {
            FailRhythm("키와 박자를 맞춰 주세요");
            return;
        }

        nextBeat++;
        if (nextBeat == beatCount)
        {
            int slot = rhythmSlot;
            rhythmSlot = -1;
            ActivateSkill(slot);
        }
    }

    private void FailRhythm(string message)
    {
        rhythmSlot = -1;
        RhythmFailed?.Invoke(message);
    }

    private void ActivateSkill(int slot)
    {
        LastCastDirection = Vector2.zero;
        if (IsNoteSkill(slot) && !TryLaunchNote())
        {
            RhythmFailed?.Invoke("음표를 발사할 방향을 지정해 주세요");
            return;
        }

        cooldownRemaining[slot] = GetCooldownDuration(slot);
        SkillActivated?.Invoke(slot);
    }

    public bool IsNoteSkill(int slot) => GetSkillName(slot) == NoteSkillName;

    private void OnDisable()
    {
        rhythmSlot = -1;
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
        LastCastDirection = direction;
        Destroy(note, NoteLifetime);
        return true;
    }

    public bool HasEquippedSkill(int slot)
    {
        return slot >= 0 && slot < SkillSlotCount && !string.IsNullOrWhiteSpace(equippedSkillNames[slot]);
    }

    public bool EquipSkill(int slot, string skillName, SkillRarity rarity = SkillRarity.Common)
    {
        if (slot < 0 || slot >= SkillSlotCount || string.IsNullOrWhiteSpace(skillName) ||
            !Enum.IsDefined(typeof(SkillRarity), rarity))
        {
            return false;
        }

        equippedSkillNames[slot] = skillName.Trim();
        equippedSkillRarities[slot] = rarity;
        cooldownRemaining[slot] = 0f;
        if (rhythmSlot == slot) rhythmSlot = -1;
        return true;
    }

    public void UnequipSkill(int slot)
    {
        if (slot < 0 || slot >= SkillSlotCount)
        {
            return;
        }

        equippedSkillNames[slot] = string.Empty;
        equippedSkillRarities[slot] = SkillRarity.Common;
        cooldownRemaining[slot] = 0f;
        if (rhythmSlot == slot) rhythmSlot = -1;
    }

    private SkillRarity GetRarity(int slot) =>
        HasEquippedSkill(slot) && GetSkillName(slot) != NoteSkillName
            ? (SkillRarity)Mathf.Clamp((int)equippedSkillRarities[slot], 0, 5)
            : SkillRarity.Common;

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
