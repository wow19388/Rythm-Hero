using System.Collections.Generic;
using UnityEngine;

public sealed class NoteProjectile : MonoBehaviour
{
    private const float Damage = 15f;
    private const float Speed = 9f;
    private const float Lifetime = 12f / Speed;
    private const float HitRadius = 0.12f;

    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    private Transform owner;
    private Vector2 direction;
    private ContactFilter2D filter;
    private float remaining;

    public void Launch(Transform attacker, Vector2 aim, LayerMask targetLayers)
    {
        owner = attacker;
        direction = aim;
        filter.SetLayerMask(targetLayers);
        filter.useTriggers = true;
        remaining = Lifetime;
    }

    private void FixedUpdate()
    {
        float step = Mathf.Min(Time.fixedDeltaTime, remaining);
        float distance = Speed * step;
        Physics2D.CircleCast(transform.position, HitRadius, direction, filter, hits, distance);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.transform == owner || hit.collider.transform.IsChildOf(owner))
                continue;
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target == null)
                continue;

            target.TakeDamage(Damage);
            enabled = false;
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(direction * distance);
        remaining -= step;
        if (remaining <= 0f) Destroy(gameObject);
    }
}
