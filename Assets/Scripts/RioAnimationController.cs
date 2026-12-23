using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class RioAnimationController : MonoBehaviour
{
    private const int FrameWidth = 128;
    private const int FrameHeight = 112;
    private const float PixelsPerUnit = 120f;
    private const int FrontDirection = 0;
    private const int LeftDirection = 2;
    private const int RightDirection = 3;
    private static readonly Vector2 FramePivot = new Vector2(0.5f, 3f / FrameHeight);
    private static readonly string[] Directions = { "front", "back", "left", "right" };

    private enum Motion
    {
        Idle, Walk, Vertical, Beat, Melee, Skill, Potion, Hurt, Death,
        Ranged, Down, Victory
    }

    [Header("Player References")]
    [SerializeField] private PlayerMovementController movementController;
    [SerializeField] private PlayerAttackController attackController;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Animation Speed")]
    [SerializeField, Min(1f)] private float idleFramesPerSecond = 5f;
    [SerializeField, Min(1f)] private float walkFramesPerSecond = 9f;
    [SerializeField, Min(1f)] private float attackFramesPerSecond = 12f;

    private readonly Sprite[][][] animations = new Sprite[(int)Motion.Victory + 1][][];
    private PlayerSkillController skills;
    private PlayerVitals vitals;
    private int lastHealth;
    private int lastPotionCount;
    private int facing;
    private int lastHorizontalDirection = RightDirection;
    private Motion motion;
    private int frameIndex;
    private float frameTimer;
    private bool playingAction;
    private bool started;

    private void Awake()
    {
        if (movementController == null) movementController = GetComponent<PlayerMovementController>();
        if (attackController == null) attackController = GetComponent<PlayerAttackController>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            enabled = false;
            return;
        }

        LoadAnimation(Motion.Idle, "idle");
        LoadAnimation(Motion.Walk, "walk");
        LoadAnimation(Motion.Vertical, "vertical");
        LoadAnimation(Motion.Beat, "beat");
        LoadAnimation(Motion.Melee, "attack");
        LoadAnimation(Motion.Skill, "skill");
        LoadAnimation(Motion.Potion, "potion");
        LoadAnimation(Motion.Hurt, "hurt");
        LoadAnimation(Motion.Death, "death");
        LoadAnimation(Motion.Ranged, "ranged");
        LoadAnimation(Motion.Down, "down");
        LoadAnimation(Motion.Victory, "victory");
        SetMotion(Motion.Idle, 0);
    }

    private void Start()
    {
        skills = GetComponent<PlayerSkillController>();
        vitals = GetComponent<PlayerVitals>();
        if (vitals != null)
        {
            lastHealth = vitals.CurrentHealth;
            lastPotionCount = vitals.PotionCount;
        }
        started = true;
        Subscribe();
    }

    private void OnEnable()
    {
        if (started) Subscribe();
    }

    private void OnDisable()
    {
        if (attackController != null)
        {
            attackController.AttackStarted -= PlayMelee;
            attackController.NoteFired -= PlayRanged;
        }
        if (skills != null) skills.SkillActivated -= PlaySkill;
        playingAction = false;
    }

    private void Subscribe()
    {
        if (attackController != null)
        {
            attackController.AttackStarted += PlayMelee;
            attackController.NoteFired += PlayRanged;
        }
        if (skills != null) skills.SkillActivated += PlaySkill;
    }

    private void LateUpdate()
    {
        Vector2 movement = movementController != null ? movementController.CurrentMovementInput : Vector2.zero;
        int previousHorizontalDirection = lastHorizontalDirection;
        if (Mathf.Abs(movement.x) > 0.001f)
            lastHorizontalDirection = movement.x < 0f ? LeftDirection : RightDirection;

        UpdateVitalsMotion();
        if (playingAction)
        {
            AdvanceAnimation(loop: false);
            return;
        }

        bool moving = movement.sqrMagnitude > 0.001f;
        int direction = moving ? GetFacing(movement) : facing;
        Motion nextMotion = Motion.Idle;

        if (movementController != null && movementController.IsJumping)
            nextMotion = Motion.Vertical;
        else if (skills != null && skills.IsRhythmActive)
            nextMotion = Motion.Beat;
        else if (moving)
            nextMotion = Motion.Walk;

        bool frontWalkChanged = nextMotion == Motion.Walk && direction == FrontDirection &&
                                previousHorizontalDirection != lastHorizontalDirection;
        if (nextMotion != motion || direction != facing || frontWalkChanged)
            SetMotion(nextMotion, direction);
        else
            AdvanceAnimation(loop: true);
    }

    private void UpdateVitalsMotion()
    {
        if (vitals == null) return;

        int health = vitals.CurrentHealth;
        int potions = vitals.PotionCount;
        if (health <= 0 && (motion != Motion.Death || !playingAction))
            PlayAction(Motion.Death, facing);
        else if (health < lastHealth && health > 0)
            PlayAction(Motion.Hurt, facing);
        else if (health > lastHealth && potions < lastPotionCount)
            PlayAction(Motion.Potion, facing);

        lastHealth = health;
        lastPotionCount = potions;
    }

    private void PlayMelee(Vector2 direction)
    {
        if (playingAction && (motion == Motion.Skill || motion == Motion.Ranged ||
                              motion == Motion.Hurt || motion == Motion.Down)) return;
        PlayAction(Motion.Melee, GetFacing(direction));
    }

    private void PlayRanged(Vector2 direction) => PlayAction(Motion.Ranged, GetFacing(direction));

    private void PlaySkill(int slot) => PlayAction(Motion.Skill, facing);

    public void PlayDown() => PlayAction(Motion.Down, facing);

    public void PlayVictory() => PlayAction(Motion.Victory, facing);

    private void PlayAction(Motion action, int direction)
    {
        if (vitals != null && vitals.CurrentHealth <= 0 && action != Motion.Death) return;
        playingAction = true;
        SetMotion(action, direction);
    }

    private void SetMotion(Motion nextMotion, int direction)
    {
        motion = nextMotion;
        facing = direction;
        frameIndex = 0;
        frameTimer = 0f;
        Sprite[] frames = GetCurrentFrames();
        if (frames != null) spriteRenderer.sprite = frames[0];
    }

    private void AdvanceAnimation(bool loop)
    {
        Sprite[] frames = GetCurrentFrames();
        if (frames == null)
        {
            playingAction = false;
            return;
        }

        float frameDuration = 1f / GetFrameRate();
        frameTimer += Time.deltaTime;
        if (frameTimer < frameDuration) return;

        int framesElapsed = Mathf.FloorToInt(frameTimer / frameDuration);
        frameTimer -= framesElapsed * frameDuration;
        int nextFrame = frameIndex + framesElapsed;
        if (loop)
            frameIndex = nextFrame % frames.Length;
        else if (nextFrame >= frames.Length)
        {
            frameIndex = frames.Length - 1;
            playingAction = motion == Motion.Death;
        }
        else
            frameIndex = nextFrame;

        spriteRenderer.sprite = frames[frameIndex];
    }

    private float GetFrameRate() => motion switch
    {
        Motion.Idle => idleFramesPerSecond,
        Motion.Walk or Motion.Vertical => walkFramesPerSecond,
        Motion.Melee => attackFramesPerSecond,
        Motion.Ranged => 9f,
        Motion.Beat => 8f,
        Motion.Skill => 10f,
        Motion.Potion or Motion.Down => 7f,
        Motion.Hurt => 9f,
        Motion.Death or Motion.Victory => 6f,
        _ => idleFramesPerSecond
    };

    private void LoadAnimation(Motion animation, string sheetName)
    {
        Sprite[][] directions = new Sprite[Directions.Length][];
        animations[(int)animation] = directions;

        for (int i = 0; i < Directions.Length; i++)
        {
            string resource = $"RioAnimations/{sheetName}-{Directions[i]}";
            Sprite sheet = Resources.Load<Sprite>(resource);
            if (sheet == null || sheet.texture.height != FrameHeight || sheet.texture.width % FrameWidth != 0)
            {
                Debug.LogError($"Missing or invalid {FrameWidth}x{FrameHeight} Rio sheet: {resource}", this);
                continue;
            }

            Sprite[] frames = new Sprite[sheet.texture.width / FrameWidth];
            for (int frame = 0; frame < frames.Length; frame++)
            {
                Rect rect = new Rect(frame * FrameWidth, 0, FrameWidth, FrameHeight);
                frames[frame] = Sprite.Create(sheet.texture, rect, FramePivot, PixelsPerUnit);
                frames[frame].name = $"{sheetName}-{Directions[i]}-{frame}";
            }
            directions[i] = frames;
        }
    }

    private Sprite[] GetCurrentFrames()
    {
        int frameDirection = motion == Motion.Walk && facing == FrontDirection
            ? lastHorizontalDirection
            : facing;
        return animations[(int)motion][frameDirection];
    }

    private static int GetFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            return direction.x < 0f ? LeftDirection : RightDirection;
        return direction.y >= 0f ? 1 : FrontDirection;
    }

    private void OnDestroy()
    {
        foreach (Sprite[][] animation in animations)
        {
            if (animation == null) continue;
            foreach (Sprite[] direction in animation)
            {
                if (direction == null) continue;
                foreach (Sprite frame in direction) Destroy(frame);
            }
        }
    }
}
