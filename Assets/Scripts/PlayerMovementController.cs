using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public sealed class PlayerMovementController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 5f;

    [Header("Jump")]
    [SerializeField] private Transform visual;
    [SerializeField, Min(0.05f)] private float jumpDuration = 0.55f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.1f;

    private Rigidbody2D body;
    private InputActionMap playerActions;
    private InputAction moveAction;
    private InputAction jumpAction;
    private Vector3 visualStartPosition;
    private float jumpElapsed;
    private bool isJumping;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (visual == null)
        {
            visual = transform.Find("Rio Visual");
        }

        if (visual != null)
        {
            visualStartPosition = visual.localPosition;
        }

        CapsuleCollider2D capsule = GetComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Vertical;
    }

    private void OnEnable()
    {
        if (inputActions == null)
        {
            Debug.LogError("PlayerMovementController needs an Input Actions asset.", this);
            return;
        }

        playerActions = inputActions.FindActionMap("Player", false);
        if (playerActions == null)
        {
            Debug.LogError("The Input Actions asset does not contain a Player map.", this);
            return;
        }

        moveAction = playerActions.FindAction("Move", false);
        jumpAction = playerActions.FindAction("Jump", false);
        playerActions.Enable();
    }

    private void OnDisable()
    {
        playerActions?.Disable();
    }

    private void Update()
    {
        if (jumpAction != null && jumpAction.WasPressedThisFrame() && !isJumping)
        {
            isJumping = true;
            jumpElapsed = 0f;
        }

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
        if (moveAction == null)
        {
            return;
        }

        Vector2 movement = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        body.MovePosition(body.position + movement * moveSpeed * Time.fixedDeltaTime);
    }
}
