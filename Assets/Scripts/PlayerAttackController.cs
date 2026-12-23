using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerAttackController : MonoBehaviour
{
    [Header("Unarmed Attack")]
    [SerializeField, Min(0f)] private float damage = 20f;
    [SerializeField, Min(0.1f)] private float attackRange = 1.1f;
    [SerializeField, Min(0f)] private float attackCooldown = 0.35f;
    [SerializeField] private LayerMask attackableLayers = ~0;

    [Header("Note Attack")]
    [SerializeField, Min(0f)] private float noteCooldown = 0.5f;

    [Header("Attack Feedback")]
    [SerializeField] private Transform attackVisual;
    [SerializeField, Min(0.01f)] private float feedbackDuration = 0.12f;
    [SerializeField] private Color attackFlashColor = new Color(1f, 0.65f, 0.15f, 1f);

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Vector3 originalVisualScale;
    private float cooldownRemaining;
    private float noteCooldownRemaining;
    private float feedbackRemaining;
    private Sprite noteSprite;
    private PlayerVitals vitals;

    public event System.Action<Vector2> AttackStarted;
    public event System.Action<Vector2> NoteFired;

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

    private void Start()
    {
        vitals = GetComponent<PlayerVitals>();
    }

    private void Update()
    {
        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
        noteCooldownRemaining = Mathf.Max(0f, noteCooldownRemaining - Time.deltaTime);
        UpdateAttackFeedback();

        PlayerHudController hud = GetComponent<PlayerHudController>();
        if ((hud != null && hud.BlocksGameplayInput) || (vitals != null && vitals.CurrentHealth <= 0))
        {
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
            TryAttack(GetAimDirection(mouse, transform.position));
        if (mouse.rightButton.wasPressedThisFrame)
            FireNote(mouse);
    }

    private void FireNote(Mouse mouse)
    {
        if (noteCooldownRemaining > 0f) return;

        if (noteSprite == null) noteSprite = Resources.Load<Sprite>("NoteProjectile");
        if (noteSprite == null) return;

        Vector3 origin = transform.position + Vector3.up * 0.28f;
        Vector2 direction = GetAimDirection(mouse, origin);
        if (direction.sqrMagnitude < 0.0001f) direction = transform.right;
        direction.Normalize();

        GameObject note = new GameObject("Note Projectile");
        note.transform.position = origin;
        SpriteRenderer renderer = note.AddComponent<SpriteRenderer>();
        renderer.sprite = noteSprite;
        renderer.sortingOrder = 10;
        note.AddComponent<NoteProjectile>().Launch(transform, direction, attackableLayers);
        noteCooldownRemaining = noteCooldown;
        NoteFired?.Invoke(direction);
    }

    private void OnDisable()
    {
        cooldownRemaining = 0f;
        noteCooldownRemaining = 0f;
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

    private Vector2 GetAimDirection(Mouse mouse, Vector3 origin)
    {
        Camera aimCamera = Camera.main;
        if (aimCamera == null)
        {
            return transform.right;
        }

        Ray ray = aimCamera.ScreenPointToRay(mouse.position.ReadValue());
        return new Plane(Vector3.forward, origin).Raycast(ray, out float distance)
            ? (Vector2)(ray.GetPoint(distance) - origin)
            : (Vector2)transform.right;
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
