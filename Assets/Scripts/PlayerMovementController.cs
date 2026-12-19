using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public sealed class PlayerMovementController : MonoBehaviour
{
    private const float TapMoveBufferSeconds = 0.15f;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 5f;

    [Header("Jump")]
    [SerializeField] private Transform visual;
    [SerializeField, Min(0.05f)] private float jumpDuration = 0.55f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.1f;

    private Rigidbody2D body;
    private Vector2 movementInput;
    private Vector2 tapMovement;
    private float tapMoveRemaining;
    private Vector3 visualStartPosition;
    private float jumpElapsed;
    private bool isJumping;

    public Vector2 CurrentMovementInput => movementInput;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (GetComponent<RioAnimationController>() == null)
        {
            gameObject.AddComponent<RioAnimationController>();
        }

        if (GetComponent<PlayerVitals>() == null)
        {
            gameObject.AddComponent<PlayerVitals>();
        }

        if (GetComponent<PlayerSkillController>() == null)
        {
            gameObject.AddComponent<PlayerSkillController>();
        }

        if (GetComponent<PlayerHudController>() == null)
        {
            gameObject.AddComponent<PlayerHudController>();
        }

        if (visual == null)
        {
            visual = transform.Find("Rio Visual");
        }

        if (visual == null)
        {
            Debug.LogError("PlayerMovementController could not find its Rio Visual child.", this);
            return;
        }

        visualStartPosition = visual.localPosition;

        CapsuleCollider2D capsule = GetComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Vertical;
    }

    private void Update()
    {
        PlayerHudController hud = GetComponent<PlayerHudController>();
        if (hud != null && hud.BlocksGameplayInput)
        {
            movementInput = Vector2.zero;
            tapMoveRemaining = 0f;
            UpdateJump();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            movementInput = Vector2.zero;
        }
        else
        {
            float horizontal = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float vertical = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            movementInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);

            if (movementInput.sqrMagnitude > 0f)
            {
                tapMovement = movementInput;
                tapMoveRemaining = TapMoveBufferSeconds;
            }

            if (keyboard.spaceKey.wasPressedThisFrame && !isJumping && visual != null)
            {
                isJumping = true;
                jumpElapsed = 0f;
            }
        }

        UpdateJump();
    }

    private void OnDisable()
    {
        movementInput = Vector2.zero;
        tapMovement = Vector2.zero;
        tapMoveRemaining = 0f;

        if (visual != null)
        {
            visual.localPosition = visualStartPosition;
        }

        isJumping = false;
    }

    private void UpdateJump()
    {
        if (!isJumping || visual == null)
        {
            return;
        }

        jumpElapsed = Mathf.Min(jumpElapsed + Time.deltaTime, jumpDuration);
        float progress = jumpElapsed / jumpDuration;
        float height = 4f * jumpHeight * progress * (1f - progress);
        visual.localPosition = visualStartPosition + Vector3.up * height;

        if (jumpElapsed >= jumpDuration)
        {
            isJumping = false;
            visual.localPosition = visualStartPosition;
        }
    }

    private void FixedUpdate()
    {
        Vector2 movement = movementInput;
        if (movement.sqrMagnitude > 0f)
        {
            tapMoveRemaining = 0f;
        }
        else if (tapMoveRemaining > 0f)
        {
            movement = tapMovement;
            tapMoveRemaining = Mathf.Max(0f, tapMoveRemaining - Time.fixedDeltaTime);
        }

        body.MovePosition(body.position + movement * moveSpeed * Time.fixedDeltaTime);
    }
}
