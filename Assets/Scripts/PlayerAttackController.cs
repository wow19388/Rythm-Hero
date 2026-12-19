using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerAttackController : MonoBehaviour
{
    [Header("Unarmed Attack")]
    [SerializeField, Min(0f)] private float damage = 1f;
    [SerializeField, Min(0.1f)] private float attackRange = 1.1f;
    [SerializeField, Min(0f)] private float attackCooldown = 0.35f;
    [SerializeField] private LayerMask attackableLayers = ~0;

    [Header("Attack Feedback")]
    [SerializeField] private Transform attackVisual;
    [SerializeField, Min(0.01f)] private float feedbackDuration = 0.12f;
    [SerializeField] private Color attackFlashColor = new Color(1f, 0.65f, 0.15f, 1f);

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Vector3 originalVisualScale;
    private float cooldownRemaining;
    private float feedbackRemaining;

    public event System.Action<Vector2> AttackStarted;

    private void Awake()
    {
        if (attackVisual == null)
        {
            attackVisual = transform.Find("Rio Visual");
        }

        if (attackVisual != null)
        {
            spriteRenderer = attackVisual.GetComponent<SpriteRenderer>();
            originalVisualScale = attackVisual.localScale;
        }

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void Update()
    {
        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
        UpdateAttackFeedback();

        PlayerHudController hud = GetComponent<PlayerHudController>();
        if (hud != null && hud.BlocksGameplayInput)
        {
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
        {
            return;
        }

        TryAttack(GetAimDirection(mouse));
    }

    private void OnDisable()
    {
        cooldownRemaining = 0f;
        feedbackRemaining = 0f;
        RestoreAttackFeedback();
    }

    public bool TryAttack(Vector2 direction)
    {
        if (cooldownRemaining > 0f)
        {
            return false;
        }

        cooldownRemaining = attackCooldown;
        ShowAttackFeedback();

        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = transform.right;
        }

        direction.Normalize();
        AttackStarted?.Invoke(direction);
        Vector2 attackCenter = (Vector2)transform.position + direction * (attackRange * 0.55f);
        float hitRadius = attackRange * 0.5f;
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(attackCenter, hitRadius, attackableLayers);
        HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

        foreach (Collider2D hitCollider in hitColliders)
        {
            if (hitCollider.transform == transform || hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }

            IDamageable target = hitCollider.GetComponent(typeof(IDamageable)) as IDamageable;
            if (target == null)
            {
                target = hitCollider.GetComponentInParent(typeof(IDamageable)) as IDamageable;
            }

            if (target != null && hitTargets.Add(target))
            {
                target.TakeDamage(damage);
            }
        }

        return true;
    }

    private Vector2 GetAimDirection(Mouse mouse)
    {
        Camera aimCamera = Camera.main;
        if (aimCamera == null)
        {
            return transform.right;
        }

        Vector2 screenPosition = mouse.position.ReadValue();
        float cameraDepth = Mathf.Abs(aimCamera.transform.position.z - transform.position.z);
        Vector3 mouseWorldPosition = aimCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, cameraDepth));
        return (Vector2)(mouseWorldPosition - transform.position);
    }

    private void ShowAttackFeedback()
    {
        feedbackRemaining = feedbackDuration;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = attackFlashColor;
        }

        if (attackVisual != null)
        {
            attackVisual.localScale = Vector3.Scale(originalVisualScale, new Vector3(1.18f, 0.88f, 1f));
        }
    }

    private void UpdateAttackFeedback()
    {
        if (feedbackRemaining <= 0f)
        {
            return;
        }

        feedbackRemaining -= Time.deltaTime;
        if (feedbackRemaining <= 0f)
        {
            RestoreAttackFeedback();
        }
    }

    private void RestoreAttackFeedback()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }

        if (attackVisual != null)
        {
            attackVisual.localScale = originalVisualScale;
        }
    }
}
