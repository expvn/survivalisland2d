using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public Animator animator;
    PlayAudioForPlayerAnimation audioManager;
    Rigidbody2D rb;

    float inputX;
    float inputY;
    Vector2 direction;
    Vector2 lastFacingDir = Vector2.down;

    [Header("Core Stats")]
    public float health = 120f;
    public float maxHealth = 120f;
    public float atkDmg = 4f;
    public float speedMove = 3.2f;

    [Header("Bonus RPG & Survival Stats")]
    public float defense = 0f;
    public float critChance = 0.05f;
    public float critMultiplier = 1.6f;
    public float cooldownReduction = 0f;
    public float lifeSteal = 0f;
    public float hpRegenPerSec = 0f;
    public float survivalDrainMultiplier = 1f;

    public int totalAttacks { get; private set; }
    public int totalDashes { get; private set; }
    public int totalCrits { get; private set; }

    bool dead;
    bool wasNearDeath;
    float atkCooldown;
    float dashCooldown;
    float regenBuffer;

    public Vector2 LastFacingDir => lastFacingDir;
    public bool IsDead => dead;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        audioManager = GetComponentInChildren<PlayAudioForPlayerAnimation>();

        maxHealth = 120f;
        health = maxHealth;
        atkDmg = 4f;
        speedMove = 3.2f;
        defense = 0f;
        critChance = 0.05f;
        critMultiplier = 1.6f;
        cooldownReduction = 0f;
        lifeSteal = 0f;
        hpRegenPerSec = 0f;
        survivalDrainMultiplier = 1f;
        dead = false;
        wasNearDeath = false;

        if (GameManager.gm != null)
        {
            GameManager.gm.HienThiMau(health, maxHealth);
        }
    }

    void Update()
    {
        if (dead || Time.timeScale <= 0f) return;

        if (atkCooldown > 0f) atkCooldown -= Time.deltaTime;
        if (dashCooldown > 0f) dashCooldown -= Time.deltaTime;

        if (hpRegenPerSec > 0f && health < maxHealth)
        {
            regenBuffer += hpRegenPerSec * Time.deltaTime;
            if (regenBuffer >= 1f)
            {
                float healAmt = Mathf.Floor(regenBuffer);
                regenBuffer -= healAmt;
                Heal(healAmt);
            }
        }

        inputX = Input.GetAxisRaw("Horizontal");
        inputY = Input.GetAxisRaw("Vertical");
        direction = new Vector2(inputX, inputY);
        if (direction.sqrMagnitude > 0.001f)
        {
            direction.Normalize();
            lastFacingDir = direction;
        }

        if (animator != null)
        {
            animator.SetFloat("x", inputX);
            animator.SetFloat("y", inputY);
        }

        if (direction.magnitude > 0f)
        {
            transform.Translate(direction * speedMove * Time.deltaTime);

            if (animator != null)
            {
                animator.SetBool("run", true);
                if (inputX == 0 && inputY < 0) animator.SetFloat("direction", 1);
                if (inputX < 0 && inputY == 0) animator.SetFloat("direction", 2);
                if (inputX > 0 && inputY == 0) animator.SetFloat("direction", 3);
                if (inputX == 0 && inputY > 0) animator.SetFloat("direction", 4);
            }
        }
        else
        {
            if (animator != null) animator.SetBool("run", false);
        }

        if (Input.GetKeyDown(KeyCode.Return) && atkCooldown <= 0f)
        {
            atkCooldown = 0.25f;
            totalAttacks++;
            if (animator != null) animator.SetTrigger("atk");
            if (GameManager.gm != null)
            {
                GameManager.gm.TangDoi(0.5f * survivalDrainMultiplier);
                GameManager.gm.TangKhat(1f * survivalDrainMultiplier);
            }
            if (AchievementManager.instance != null)
            {
                AchievementManager.instance.RecordAttack();
            }
        }

        if (Input.GetKeyDown(KeyCode.Space) && dashCooldown <= 0f)
        {
            dashCooldown = 0.65f;
            totalDashes++;
            StartCoroutine(DashDelay());
            if (AchievementManager.instance != null)
            {
                AchievementManager.instance.RecordDash();
            }
        }
    }

    public float GetAtkDmg()
    {
        return atkDmg;
    }

    public float RollAttackDamage(out bool isCrit)
    {
        isCrit = Random.value < Mathf.Clamp(critChance, 0f, 0.85f);
        if (isCrit)
        {
            totalCrits++;
            return atkDmg * critMultiplier;
        }
        return atkDmg;
    }

    public void Heal(float amount)
    {
        if (dead || amount <= 0f) return;

        health = Mathf.Min(maxHealth, health + amount);

        if (wasNearDeath && maxHealth > 0f && (health / maxHealth) >= 0.5f)
        {
            wasNearDeath = false;
            if (AchievementManager.instance != null)
            {
                AchievementManager.instance.RecordNearDeathRecovery();
            }
        }

        if (GameManager.gm != null)
        {
            GameManager.gm.HienThiMau(health, maxHealth);
        }
    }

    public void AddMaxHealth(float extraHp, bool alsoHealAdded = true)
    {
        if (dead || extraHp <= 0f) return;
        maxHealth += extraHp;
        if (alsoHealAdded)
        {
            health = Mathf.Min(maxHealth, health + extraHp);
        }
        if (GameManager.gm != null)
        {
            GameManager.gm.HienThiMau(health, maxHealth);
        }
    }

    public void GetDmg(float dmg)
    {
        if (dead) return;

        float mitigation = 100f / (100f + Mathf.Max(0f, defense) * 8f);
        float finalDmg = Mathf.Max(0.5f, dmg * mitigation);

        health -= finalDmg;
        if (health < 0f) health = 0f;

        if (health > 0f && maxHealth > 0f && (health / maxHealth) <= 0.15f)
        {
            wasNearDeath = true;
        }

        if (GameManager.gm != null)
        {
            GameManager.gm.HienThiMau(health, maxHealth);
        }

        if (health <= 0f)
        {
            PlayerDead();
        }
    }

    public void PlayerDead()
    {
        if (!dead)
        {
            health = 0f;
            if (GameManager.gm != null)
            {
                GameManager.gm.HienThiMau(0f, maxHealth);
            }
            StartCoroutine(DeadDelay());
        }
    }

    IEnumerator DeadDelay()
    {
        dead = true;
        if (animator != null) animator.Play("Dead");
        if (audioManager != null) audioManager.PlayDeadSound();
        yield return new WaitForSeconds(3f);
        if (GameManager.gm != null) GameManager.gm.PlayerDead();
    }

    IEnumerator DashDelay()
    {
        Vector2 dashDir = direction.sqrMagnitude > 0.001f ? direction : lastFacingDir;
        if (rb != null) rb.linearVelocity = dashDir * 15f;
        if (GameManager.gm != null)
        {
            GameManager.gm.TangDoi(1f * survivalDrainMultiplier);
            GameManager.gm.TangKhat(2f * survivalDrainMultiplier);
        }
        yield return new WaitForSeconds(0.1f);
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (dead) return;

        if (collision.CompareTag("energy_item"))
        {
            Destroy(collision.gameObject);
            if (GameManager.gm != null) GameManager.gm.GiamDoi(90f);
            AchievementManager.instance?.RecordItemPickup("energy");
        }
        else if (collision.CompareTag("health_item"))
        {
            Destroy(collision.gameObject);
            Heal(15f + maxHealth * 0.12f);
            AchievementManager.instance?.RecordItemPickup("health");
        }
        else if (collision.CompareTag("water_item"))
        {
            Destroy(collision.gameObject);
            if (GameManager.gm != null) GameManager.gm.GiamKhat(100f);
            AchievementManager.instance?.RecordItemPickup("water");
        }
        else if (collision.CompareTag("sword_item"))
        {
            Destroy(collision.gameObject);
            atkDmg += 1.5f;
            AchievementManager.instance?.RecordItemPickup("sword");
        }
    }
}
