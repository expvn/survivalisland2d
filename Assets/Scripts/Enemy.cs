using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{
    public enum EnemyKind
    {
        Slime,
        Skeleton,
        BloodMonster,
        DemonA
    }

    public AudioClip hitClip;
    PlayerController player;
    Animator animator;
    AudioSource audioSource;
    NavMeshAgent agent;
    SpriteRenderer spriteRenderer;

    [Header("Type & Drops")]
    [SerializeField] private EnemyKind enemyKind = EnemyKind.Skeleton;
    [SerializeField] private bool useFlipX = false;
    [SerializeField] List<GameObject> items;

    [Header("Stats")]
    [SerializeField] int level = 1;
    [SerializeField] float health = 3f;
    [SerializeField] float atkDmg = 2f;
    [SerializeField] float atkRange = 1.5f;
    [SerializeField] float atkInterval = 2f;
    [SerializeField] float speedMove = 1.5f;
    [SerializeField] int expReward = 15;
    [SerializeField] int scoreReward = 12;

    float timer;
    bool hit;
    bool dead;
    bool dmg;
    float knockbackTimer;
    Vector2 knockbackDirection;
    float knockbackSpeed;
    float swordHitCooldown;

    float slowMultiplier = 1f;
    float slowTimer = 0f;
    float flashTimer = 0f;

    public EnemyKind Kind => enemyKind;
    public bool IsDead => dead;
    public int Level => level;

    void Start()
    {
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        agent = GetComponent<NavMeshAgent>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        timer = 0.2f;

        if (agent != null)
        {
            agent.speed = speedMove;
            agent.stoppingDistance = Mathf.Max(0.8f, atkRange * 0.9f);
        }
    }

    void Update()
    {
        transform.rotation = Quaternion.identity;

        if (swordHitCooldown > 0f)
        {
            swordHitCooldown -= Time.deltaTime;
        }

        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
            {
                slowMultiplier = 1f;
                UpdateTint();
            }
        }

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                UpdateTint();
            }
        }

        if (agent != null)
        {
            agent.speed = Mathf.Max(0.2f, speedMove * slowMultiplier);
        }

        if (dead || player == null)
        {
            return;
        }

        if (hit)
        {
            knockbackTimer -= Time.deltaTime;
            transform.Translate(knockbackDirection * knockbackSpeed * Time.deltaTime);
            if (knockbackTimer <= 0f)
            {
                hit = false;
            }
            return;
        }

        float dist = Vector2.Distance(transform.position, player.transform.position);
        Vector2 direction = (player.transform.position - transform.position).normalized;

        if (useFlipX && spriteRenderer != null)
        {
            if (direction.x < -0.05f) spriteRenderer.flipX = true;
            else if (direction.x > 0.05f) spriteRenderer.flipX = false;
        }

        if (dist > atkRange)
        {
            if (animator != null)
            {
                animator.SetFloat("x", direction.x);
                animator.SetFloat("y", direction.y);
                animator.SetBool("run", true);
            }

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.SetDestination(player.transform.position);
            }
            else
            {
                transform.Translate(direction * (speedMove * slowMultiplier) * Time.deltaTime);
            }
        }
        else
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            if (animator != null)
            {
                animator.SetFloat("x", direction.x);
                animator.SetFloat("y", direction.y);
                animator.SetBool("run", false);
            }

            if (timer > 0f)
            {
                timer -= Time.deltaTime;
            }
            else if (!dmg)
            {
                StartCoroutine(AtkDelay());
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player_Sword") && !dead && swordHitCooldown <= 0f)
        {
            swordHitCooldown = 0.16f;
            if (player != null)
            {
                float dealt = player.RollAttackDamage(out bool isCrit);
                Vector2 away = ((Vector2)(transform.position - player.transform.position)).normalized;
                TakeDamage(dealt, away, 7.5f, isCrit, true);
            }
        }
    }

    public void TakeDamage(float rawDamage, Vector2 knockbackDir = default, float knockbackForce = 0f, bool isCrit = false, bool fromSword = false)
    {
        if (dead) return;

        if (audioSource != null && hitClip != null)
        {
            audioSource.PlayOneShot(hitClip);
        }

        health -= Mathf.Max(0.1f, rawDamage);

        if (isCrit && AchievementManager.instance != null)
        {
            AchievementManager.instance.RecordCrit();
        }

        if (player != null && player.lifeSteal > 0f)
        {
            player.Heal(rawDamage * player.lifeSteal);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = isCrit ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(1f, 0.45f, 0.45f, 1f);
            flashTimer = 0.1f;
        }

        if (knockbackForce > 0f && knockbackDir.sqrMagnitude > 0.001f)
        {
            hit = true;
            knockbackDirection = knockbackDir.normalized;
            knockbackSpeed = knockbackForce;
            knockbackTimer = 0.1f;
        }

        if (health <= 0f && !dead)
        {
            Die();
        }
    }

    public void ApplySlow(float slowPercent, float duration)
    {
        if (dead) return;
        float clamped = Mathf.Clamp(1f - slowPercent, 0.25f, 1f);
        if (clamped < slowMultiplier || slowTimer <= 0f)
        {
            slowMultiplier = clamped;
        }
        slowTimer = Mathf.Max(slowTimer, duration);
        UpdateTint();
    }

    private void UpdateTint()
    {
        if (spriteRenderer == null) return;
        if (flashTimer > 0f) return;

        spriteRenderer.color = (slowTimer > 0f)
            ? new Color(0.55f, 0.85f, 1f, 1f)
            : Color.white;
    }

    private void Die()
    {
        dead = true;
        hit = false;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (animator != null)
        {
            animator.SetBool("run", false);
            animator.Play("Dead");
        }

        StartCoroutine(DeadDelay());
    }

    IEnumerator AtkDelay()
    {
        dmg = true;
        timer = atkInterval;

        if (animator != null) animator.SetTrigger("atk");
        yield return new WaitForSeconds(0.22f);

        if (!dead && player != null && Vector2.Distance(transform.position, player.transform.position) <= atkRange + 0.7f)
        {
            player.GetDmg(atkDmg);
        }

        yield return new WaitForSeconds(0.28f);
        dmg = false;
    }

    IEnumerator DeadDelay()
    {
        yield return new WaitForSeconds(0.8f);

        TryDropItem();

        if (GameManager.gm != null)
        {
            GameManager.gm.AddKillRewards(expReward, scoreReward, enemyKind);
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// Rơi vật phẩm cân bằng cho ván chơi 45 phút:
    /// khoảng 20% quái rơi đồ (Nước 32%, Thịt/Năng lượng 28%, Máu 26%, Kiếm 14%) để người chơi vẫn cần dùng Shop.
    /// </summary>
    private void TryDropItem()
    {
        if (items == null || items.Count == 0) return;

        float dropRoll = Random.Range(0f, 100f);
        // Demon_A có tỷ lệ rơi đồ cao hơn nhẹ (28%), Slime/Skeleton/Blood Monster ~19%
        float dropThreshold = (enemyKind == EnemyKind.DemonA) ? 28f : 19f;
        if (dropRoll > dropThreshold) return;

        if (items.Count >= 4)
        {
            int pick = Random.Range(0, 100);
            GameObject prefabToSpawn;
            if (pick < 32) prefabToSpawn = items[0];      // water
            else if (pick < 60) prefabToSpawn = items[2]; // energy
            else if (pick < 86) prefabToSpawn = items[1]; // health
            else prefabToSpawn = items[3];                // sword

            if (prefabToSpawn != null)
            {
                Instantiate(prefabToSpawn, transform.position, Quaternion.identity);
            }
        }
        else
        {
            GameObject fallback = items[Random.Range(0, items.Count)];
            if (fallback != null) Instantiate(fallback, transform.position, Quaternion.identity);
        }
    }

    public void SetInfo(PlayerController player, int level, float health, float atkDmg, float speedMove, int expReward = 15, int scoreReward = 12)
    {
        this.player = player;
        this.level = level;
        this.health = health;
        this.atkDmg = atkDmg;
        this.speedMove = speedMove;
        this.expReward = expReward;
        this.scoreReward = scoreReward;

        if (agent != null)
        {
            agent.speed = speedMove;
        }
    }
}
