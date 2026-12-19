using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class RioAnimationController : MonoBehaviour
{
    private const int FrameWidth = 40;
    private const int FrameHeight = 48;
    private const float PixelsPerUnit = 50f;

    private enum Facing
    {
        Front,
        Back,
        Left,
        Right
    }

    private enum Motion
    {
        Idle,
        Walk,
        Attack
    }

    [Header("Player References")]
    [SerializeField] private PlayerMovementController movementController;
    [SerializeField] private PlayerAttackController attackController;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Animation Speed")]
    [SerializeField, Min(1f)] private float idleFramesPerSecond = 5f;
    [SerializeField, Min(1f)] private float walkFramesPerSecond = 9f;
    [SerializeField, Min(1f)] private float attackFramesPerSecond = 12f;

    private Sprite[][] idleFrames;
    private Sprite[][] walkFrames;
    private Sprite[][] attackFrames;

    private Facing facing = Facing.Front;
    private Motion motion = Motion.Idle;
    private int frameIndex;
    private float frameTimer;
    private bool isAttacking;

    private void Awake()
    {
        idleFrames = new Sprite[4][];
        walkFrames = new Sprite[4][];
        attackFrames = new Sprite[4][];

        if (movementController == null)
        {
            movementController = GetComponent<PlayerMovementController>();
        }

        if (attackController == null)
        {
            attackController = GetComponent<PlayerAttackController>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        LoadAnimationSet(idleFrames, "idle", 4);
        LoadAnimationSet(walkFrames, "walk", 6);
        LoadAnimationSet(attackFrames, "attack", 6);

        if (spriteRenderer == null)
        {
            Debug.LogError("RioAnimationController could not find a SpriteRenderer.", this);
            enabled = false;
            return;
        }

        ApplyCurrentFrame();
    }

    private void OnEnable()
    {
        if (attackController != null)
        {
            attackController.AttackStarted += PlayAttack;
        }
    }

    private void OnDisable()
    {
        if (attackController != null)
        {
            attackController.AttackStarted -= PlayAttack;
        }

        isAttacking = false;
        motion = Motion.Idle;
        frameIndex = 0;
        frameTimer = 0f;
    }

    private void Update()
    {
        if (spriteRenderer == null || movementController == null)
        {
            return;
        }

        if (isAttacking)
        {
            AdvanceAttackAnimation();
            if (isAttacking)
            {
                return;
            }
        }

        Vector2 movement = movementController.CurrentMovementInput;
        if (movement.sqrMagnitude > 0.001f)
        {
            facing = GetFacing(movement);
        }

        Motion nextMotion = movement.sqrMagnitude > 0.001f ? Motion.Walk : Motion.Idle;
        if (nextMotion != motion)
        {
            motion = nextMotion;
            frameIndex = 0;
            frameTimer = 0f;
            ApplyCurrentFrame();
        }

        AdvanceLoopingAnimation();
    }

    private void PlayAttack(Vector2 direction)
    {
        facing = GetFacing(direction);
        motion = Motion.Attack;
        isAttacking = true;
        frameIndex = 0;
        frameTimer = 0f;
        ApplyCurrentFrame();
    }

    private void AdvanceAttackAnimation()
    {
        Sprite[] frames = attackFrames[(int)facing];
        if (frames == null || frames.Length == 0)
        {
            isAttacking = false;
            return;
        }

        frameTimer += Time.deltaTime;
        float frameDuration = 1f / attackFramesPerSecond;
        while (frameTimer >= frameDuration && isAttacking)
        {
            frameTimer -= frameDuration;
            frameIndex++;
            if (frameIndex >= frames.Length)
            {
                isAttacking = false;
                frameIndex = 0;
                motion = Motion.Walk;
            }
            else
            {
                ApplyCurrentFrame();
            }
        }
    }

    private void AdvanceLoopingAnimation()
    {
        Sprite[] frames = motion == Motion.Walk
            ? walkFrames[(int)facing]
            : idleFrames[(int)facing];
        if (frames == null || frames.Length == 0)
        {
            return;
        }

        float frameRate = motion == Motion.Walk ? walkFramesPerSecond : idleFramesPerSecond;
        frameTimer += Time.deltaTime;
        float frameDuration = 1f / frameRate;
        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex = (frameIndex + 1) % frames.Length;
            ApplyCurrentFrame();
        }
    }

    private void LoadAnimationSet(Sprite[][] destination, string animation, int frameCount)
    {
        for (int i = 0; i < destination.Length; i++)
        {
            Facing direction = (Facing)i;
            string directionName = GetDirectionName(direction);
            Sprite sheetSprite = Resources.Load<Sprite>($"RioAnimations/{animation}-{directionName}");
            if (sheetSprite == null)
            {
                Debug.LogError($"Missing Rio animation sheet: {animation}-{directionName}", this);
                continue;
            }

            Texture2D sheet = sheetSprite.texture;
            if (sheet.width < FrameWidth * frameCount || sheet.height < FrameHeight)
            {
                Debug.LogError($"Rio animation sheet has an unexpected size: {animation}-{directionName}", this);
                continue;
            }

            Sprite[] frames = new Sprite[frameCount];
            for (int frame = 0; frame < frameCount; frame++)
            {
                Rect frameRect = new Rect(frame * FrameWidth, 0, FrameWidth, FrameHeight);
                frames[frame] = Sprite.Create(sheet, frameRect, new Vector2(0.5f, 0f), PixelsPerUnit);
                frames[frame].name = $"Rio_{animation}_{directionName}_{frame}";
            }

            destination[i] = frames;
        }
    }

    private void ApplyCurrentFrame()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        Sprite[] frames = motion switch
        {
            Motion.Attack => attackFrames[(int)facing],
            Motion.Walk => walkFrames[(int)facing],
            _ => idleFrames[(int)facing]
        };

        if (frames != null && frames.Length > 0)
        {
            frameIndex = Mathf.Clamp(frameIndex, 0, frames.Length - 1);
            spriteRenderer.sprite = frames[frameIndex];
        }
    }

    private static Facing GetFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            return direction.x < 0f ? Facing.Left : Facing.Right;
        }

        return direction.y >= 0f ? Facing.Back : Facing.Front;
    }

    private static string GetDirectionName(Facing direction)
    {
        return direction switch
        {
            Facing.Back => "back",
            Facing.Left => "left",
            Facing.Right => "right",
            _ => "front"
        };
    }
}
