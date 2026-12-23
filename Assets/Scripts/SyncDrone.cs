using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public sealed class SyncDrone : MonoBehaviour, IDamageable
{
    private const int FrameSize = 64;
    private const float PixelsPerUnit = 56f;
    private const int AttackHitFrame = 2;
    private const float LaserParticleSpacing = 0.025f;
    private const int MaxLaserSegments = 400;

    private enum Motion { Idle, Attack, Hurt, Shutdown }

    [SerializeField, Min(1)] private int maxHealth = 50;
    [SerializeField, Min(0)] private int attackDamage = 20;
    [SerializeField, Min(0f)] private float attackCooldown = 2f;
    [SerializeField, Min(0f)] private float attackRange = 3.5f;
    [SerializeField, Min(0f)] private float detectionRange = 5.5f;
    [SerializeField, Min(0f)] private float moveSpeed = 2f;
    [SerializeField, Min(0.1f)] private float laserLength = 10f;
    [SerializeField] private GameObject player;
    [SerializeField] private Image healthFill;
    [SerializeField] private Transform laserMuzzle;

    private readonly Sprite[][] frames = new Sprite[4][];
    private SpriteRenderer visual;
    private Rigidbody2D body;
    private Collider2D hitbox;
    private PlayerVitals target;
    private ParticleSystem laserParticles;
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
        ConfigureLaserParticles();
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
            FireLaser();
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

    private void ConfigureLaserParticles()
    {
        if (laserMuzzle == null) return;

        laserParticles = laserMuzzle.gameObject.AddComponent<ParticleSystem>();
        laserParticles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = laserParticles.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.gravityModifier = 0f;
        main.maxParticles = 2 * (MaxLaserSegments + 1) + 1;

        var emission = laserParticles.emission;
        emission.enabled = false;
        var shape = laserParticles.shape;
        shape.enabled = false;

        ParticleSystemRenderer renderer = laserMuzzle.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = visual.sharedMaterial;
        renderer.sortingLayerID = visual.sortingLayerID;
        renderer.sortingOrder = visual.sortingOrder + 1;
        laserParticles.Play();
    }

    private void FireLaser()
    {
        if (target == null || target.CurrentHealth <= 0) return;

        Vector3 playerPosition = target.transform.position;
        bool inRange = Vector2.Distance(body.position, playerPosition) <= attackRange;
        if (laserParticles != null)
        {
            Vector3 origin = laserMuzzle.position;
            Vector3 targetCenter = playerPosition + Vector3.up * 0.4f;
            Vector3 direction = (targetCenter - origin).normalized;
            if (direction == Vector3.zero) direction = Vector3.right;
            Vector3 beam = direction * laserLength;

            int segments = Mathf.Clamp(Mathf.CeilToInt(laserLength / LaserParticleSpacing), 1, MaxLaserSegments);
            for (int i = 0; i <= segments; i++)
            {
                Vector3 point = origin + beam * (i / (float)segments);
                EmitLaserParticle(point, 0.12f, new Color32(255, 25, 50, 95), 0.26f);
                EmitLaserParticle(point, 0.048f, new Color32(255, 215, 225, 255), 0.18f);
            }
            EmitLaserParticle(origin, 0.18f, new Color32(255, 45, 70, 220), 0.22f);
        }

        if (inRange) target.TakeDamage(attackDamage);
    }

    private void EmitLaserParticle(Vector3 position, float size, Color32 color, float lifetime)
    {
        var particle = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = Vector3.zero,
            startSize = size,
            startColor = color,
            startLifetime = lifetime
        };
        laserParticles.Emit(particle, 1);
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
