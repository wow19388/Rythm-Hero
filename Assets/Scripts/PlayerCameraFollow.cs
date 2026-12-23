using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;

    private Vector2 offset;
    private Vector2 followVelocity;

    private void Awake()
    {
        if (target != null)
            offset = (Vector2)(transform.position - target.position);
    }

    private void LateUpdate()
    {
        if (target == null || Time.deltaTime <= 0f) return;

        Vector2 goal = (Vector2)target.position + offset;
        Vector2 position = Vector2.SmoothDamp(transform.position, goal, ref followVelocity, smoothTime);
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }
}
