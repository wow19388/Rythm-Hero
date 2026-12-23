using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class EnemySpawnAnchor : MonoBehaviour
{
    private const int FrameSize = 64;

    [SerializeField] private SyncDrone enemyPrefab;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite activeSprite;
    [SerializeField] private Texture2D activationSheet;
    [SerializeField, Min(0.1f)] private float activationRadius = 4f;
    [SerializeField, Min(1f)] private float animationFps = 8f;
    [SerializeField, Min(0f)] private float respawnDelay = 6f;

    private enum State { Idle, Activating, Occupied, CoolingDown }

    private State state;
    private SpriteRenderer visual;
    private Sprite[] activationFrames;
    private PlayerVitals player;
    private SyncDrone enemy;
    private float elapsed;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        visual.sprite = idleSprite;
        if (idleSprite == null || activationSheet == null || activationSheet.height != FrameSize ||
            activationSheet.width % FrameSize != 0)
        {
            Debug.LogError("Spawn anchor needs a horizontal 64x64 activation sheet.", this);
            enabled = false;
            return;
        }

        activationFrames = new Sprite[activationSheet.width / FrameSize];
        for (int i = 0; i < activationFrames.Length; i++)
        {
            Rect rect = new Rect(i * FrameSize, 0, FrameSize, FrameSize);
            activationFrames[i] = Sprite.Create(activationSheet, rect, new Vector2(0.5f, 0.5f), idleSprite.pixelsPerUnit);
        }
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null) player = playerObject.GetComponent<PlayerVitals>();
    }

    private void Update()
    {
        switch (state)
        {
            case State.Idle:
                if (enemyPrefab != null && player != null && player.CurrentHealth > 0 &&
                    Vector2.Distance(transform.position, player.transform.position) <= activationRadius)
                {
                    elapsed = 0f;
                    visual.sprite = activationFrames[0];
                    state = State.Activating;
                }
                break;

            case State.Activating:
                elapsed += Time.deltaTime;
                int frame = Mathf.FloorToInt(elapsed * animationFps);
                if (frame < activationFrames.Length)
                {
                    visual.sprite = activationFrames[frame];
                }
                else
                {
                    enemy = Instantiate(enemyPrefab, transform.position, Quaternion.identity);
                    visual.sprite = activeSprite;
                    state = State.Occupied;
                }
                break;

            case State.Occupied:
                if (enemy == null)
                {
                    visual.sprite = idleSprite;
                    elapsed = 0f;
                    state = State.CoolingDown;
                }
                break;

            case State.CoolingDown:
                elapsed += Time.deltaTime;
                if (elapsed >= respawnDelay) state = State.Idle;
                break;
        }
    }

    private void OnDestroy()
    {
        if (activationFrames == null) return;
        foreach (Sprite frame in activationFrames) Destroy(frame);
    }
}
