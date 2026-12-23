using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public sealed class SyncDrone : MonoBehaviour, IDamageable
{
    private const int FrameSize = 64;
    private const float PixelsPerUnit = 56f;
    private const int AttackHitFrame = 2;

    private enum Motion { Idle, Attack, Hurt, Shutdown }

    [SerializeField, Min(1)] private int maxHealth = 50;
    [SerializeField, Min(0)] private int attackDamage = 20;
    [SerializeField, Min(0f)] private float attackCooldown = 2f;
    [SerializeField, Min(0f)] private float attackRange = 1f;
    [SerializeField, Min(0f)] private float detectionRange = 4f;
    [SerializeField, Min(0f)] private float moveSpeed = 2f;
    [SerializeField] private GameObject player;
    [SerializeField] private Image healthFill;

    private readonly Sprite[][] frames = new Sprite[4][];
    private SpriteRenderer visual;
    private Rigidbody2D body;
    private Collider2D hitbox;
    private PlayerVitals target;
    private Motion motion;
    private int health;
    private float motionTime;
    private float nextAttackTime;
    private bool attackHit;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Collider2D>();
        health = maxHealth;
        LoadFrames(Motion.Idle, "idle");
        LoadFrames(Motion.Attack, "attack");
        LoadFrames(Motion.Hurt, "hurt");
        LoadFrames(Motion.Shutdown, "shutdown");
        ShowFrame(0);
        RefreshHealth();
    }

    private void Start()
    {
        if (player == null) player = GameObject.FindWithTag("Player");
        if (player != null) target = player.GetComponent<PlayerVitals>();
    }

    private void FixedUpdate()
    {
        if (motion != Motion.Idle || target == null || target.CurrentHealth <= 0) return;

        Vector2 offset = (Vector2)target.transform.position - body.position;
        float distance = offset.magnitude;
        if (distance > detectionRange) return;
        if (distance > attackRange)
        {
            float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, distance - attackRange * 0.9f);
            body.MovePosition(body.position + offset / distance * step);
        }
        else if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            attackHit = false;
            SetMotion(Motion.Attack);
        }
    }

    private void Update()
    {
        motionTime += Time.deltaTime;
        float fps = motion switch
        {
            Motion.Attack => 9f,
            Motion.Hurt => 12f,
            Motion.Shutdown => 7f,
            _ => 6f
        };
        int frame = Mathf.FloorToInt(motionTime * fps);
        if (motion == Motion.Attack && !attackHit && frame >= AttackHitFrame)
        {
            attackHit = true;
            if (target != null && Vector2.Distance(body.position, target.transform.position) <= attackRange)
                target.TakeDamage(attackDamage);
        }

        int frameCount = frames[(int)motion]?.Length ?? 4;
        if (motion == Motion.Idle)
            ShowFrame(frame % frameCount);
        else if (frame < frameCount)
            ShowFrame(frame);
        else if (motion == Motion.Shutdown)
            Destroy(gameObject);
        else
            SetMotion(Motion.Idle);
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || health <= 0) return;

        health = Mathf.Max(0, health - Mathf.CeilToInt(damage));
        RefreshHealth();
        if (health == 0)
        {
            hitbox.enabled = false;
            SetMotion(Motion.Shutdown);
        }
        else
        {
            SetMotion(Motion.Hurt);
        }
    }

    private void RefreshHealth()
    {
        if (healthFill == null) return;
        healthFill.fillAmount = (float)health / maxHealth;
        if (healthFill.canvas != null) healthFill.canvas.enabled = health > 0;
    }

    private void SetMotion(Motion next)
    {
        motion = next;
        motionTime = 0f;
        ShowFrame(0);
    }

    private void ShowFrame(int index)
    {
        Sprite[] animation = frames[(int)motion];
        if (animation != null) visual.sprite = animation[index];
    }

    private void LoadFrames(Motion state, string sheetName)
    {
        Texture2D sheet = Resources.Load<Texture2D>($"SyncDrone/{sheetName}");
        if (sheet == null || sheet.height != FrameSize || sheet.width % FrameSize != 0) return;

        Sprite[] animation = new Sprite[sheet.width / FrameSize];
        for (int i = 0; i < animation.Length; i++)
        {
            Rect rect = new Rect(i * FrameSize, 0f, FrameSize, FrameSize);
            animation[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0f), PixelsPerUnit);
        }
        frames[(int)state] = animation;
    }

    private void OnDestroy()
    {
        foreach (Sprite[] animation in frames)
        {
            if (animation == null) continue;
            foreach (Sprite frame in animation) Destroy(frame);
        }
    }
}
