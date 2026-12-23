using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;

    private Vector2 offset;

    private void Awake()
    {
        if (target != null)
            offset = (Vector2)(transform.position - target.position);
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector2 position = (Vector2)target.position + offset;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }
}
