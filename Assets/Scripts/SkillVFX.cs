using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Các hiệu ứng 2D trực quan cho kỹ năng tự động.
/// </summary>
public class SkillProjectileVFX : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private float damage;
    private float explosionRadius;
    private bool pierce;
    private float lifetime;
    private Color explosionColor;
    private PlayerController owner;
    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    public void Init(
        PlayerController owner,
        Vector2 direction,
        float speed,
        float damage,
        float explosionRadius,
        bool pierce,
        float lifetime,
        Color color,
        Sprite sprite,
        float scale)
    {
        this.owner = owner;
        this.direction = direction.normalized;
        this.speed = speed;
        this.damage = damage;
        this.explosionRadius = explosionRadius;
        this.pierce = pierce;
        this.lifetime = lifetime;
        this.explosionColor = color;

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 15;
        transform.localScale = Vector3.one * scale;

        float angle = Mathf.Atan2(this.direction.y, this.direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 0.55f);
        for (int i = 0; i < hits.Length; i++)
        {
            Enemy enemy = hits[i].GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) continue;

            if (!hitEnemies.Add(enemy)) continue;

            if (explosionRadius > 0.1f)
            {
                Explode();
                Destroy(gameObject);
                return;
            }
            else
            {
                bool isCrit = RollSkillCrit(out float finalDmg);
                enemy.TakeDamage(finalDmg, direction, 3f, isCrit);
                if (!pierce)
                {
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }

    private void Explode()
    {
        Collider2D[] areaHits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        for (int i = 0; i < areaHits.Length; i++)
        {
            Enemy enemy = areaHits[i].GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) continue;
            bool isCrit = RollSkillCrit(out float finalDmg);
            Vector2 away = ((Vector2)(enemy.transform.position - transform.position)).normalized;
            enemy.TakeDamage(finalDmg, away, 4.5f, isCrit);
        }

        SkillPulseVFX.Spawn(transform.position, explosionRadius, 0.35f, explosionColor);
    }

    private bool RollSkillCrit(out float finalDamage)
    {
        bool isCrit = owner != null && Random.value < owner.critChance;
        finalDamage = isCrit ? damage * owner.critMultiplier : damage;
        return isCrit;
    }
}

public class SkillPulseVFX : MonoBehaviour
{
    private float maxScale;
    private float duration;
    private float elapsed;
    private Color baseColor;
    private SpriteRenderer sr;

    public static void Spawn(Vector3 pos, float radius, float duration, Color color)
    {
        GameObject go = new GameObject("SkillPulseVFX");
        go.transform.position = pos;
        SkillPulseVFX fx = go.AddComponent<SkillPulseVFX>();
        fx.sr = go.AddComponent<SpriteRenderer>();
        fx.sr.sprite = RuntimeSpriteFactory.GetRing();
        fx.sr.color = color;
        fx.sr.sortingOrder = 14;
        fx.maxScale = radius * 1.15f;
        fx.duration = duration;
        fx.baseColor = color;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
        float scale = Mathf.Lerp(0.25f, maxScale, t);
        transform.localScale = Vector3.one * scale;
        sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));

        if (elapsed >= duration)
        {
            Destroy(gameObject);
        }
    }
}

public class SkillLightningVFX : MonoBehaviour
{
    private float duration = 0.25f;
    private float elapsed;
    private LineRenderer lr;

    public static void Spawn(Vector3 startPos, Vector3 endPos)
    {
        GameObject go = new GameObject("SkillLightningVFX");
        SkillLightningVFX fx = go.AddComponent<SkillLightningVFX>();
        fx.lr = go.AddComponent<LineRenderer>();
        fx.lr.positionCount = 6;
        fx.lr.startWidth = 0.16f;
        fx.lr.endWidth = 0.08f;
        fx.lr.sortingOrder = 18;
        fx.lr.material = new Material(Shader.Find("Sprites/Default"));
        fx.lr.startColor = new Color(0.65f, 0.92f, 1f, 1f);
        fx.lr.endColor = new Color(0.35f, 0.65f, 1f, 1f);

        Vector3 topStart = endPos + new Vector3(Random.Range(-0.8f, 0.8f), 5.5f, 0f);
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            Vector3 p = Vector3.Lerp(topStart, endPos, t);
            if (i > 0 && i < 5)
            {
                p.x += Random.Range(-0.38f, 0.38f);
            }
            fx.lr.SetPosition(i, p);
        }

        SkillPulseVFX.Spawn(endPos, 1.15f, 0.28f, new Color(0.55f, 0.9f, 1f, 0.9f));
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Destroy(gameObject);
        }
    }
}

public class SkillFrostZoneVFX : MonoBehaviour
{
    private float radius;
    private float duration;
    private float tickInterval = 0.6f;
    private float tickTimer;
    private float tickDamage;
    private float slowPercent;
    private PlayerController owner;
    private SpriteRenderer sr;

    public static void Spawn(PlayerController owner, Vector3 center, float radius, float duration, float totalDamage, float slowPercent)
    {
        GameObject go = new GameObject("SkillFrostZoneVFX");
        go.transform.position = center;
        SkillFrostZoneVFX zone = go.AddComponent<SkillFrostZoneVFX>();
        zone.owner = owner;
        zone.radius = radius;
        zone.duration = duration;
        zone.tickDamage = totalDamage / Mathf.Max(1f, duration / zone.tickInterval);
        zone.slowPercent = slowPercent;

        zone.sr = go.AddComponent<SpriteRenderer>();
        zone.sr.sprite = RuntimeSpriteFactory.GetRing();
        zone.sr.color = new Color(0.45f, 0.88f, 1f, 0.55f);
        zone.sr.sortingOrder = 10;
        go.transform.localScale = Vector3.one * (radius * 1.1f);

        zone.ApplyTick();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        duration -= Time.deltaTime;
        tickTimer += Time.deltaTime;

        if (tickTimer >= tickInterval)
        {
            tickTimer = 0f;
            ApplyTick();
        }

        if (duration <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void ApplyTick()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        for (int i = 0; i < hits.Length; i++)
        {
            Enemy enemy = hits[i].GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) continue;
            bool isCrit = owner != null && Random.value < owner.critChance;
            float dmg = isCrit ? tickDamage * owner.critMultiplier : tickDamage;
            enemy.TakeDamage(dmg, Vector2.zero, 0f, isCrit);
            enemy.ApplySlow(slowPercent, 1.5f);
        }
    }
}

public class SkillOrbitBladesVFX : MonoBehaviour
{
    private Transform target;
    private float duration;
    private float radius;
    private float damage;
    private float rotateSpeed = 240f;
    private float currentAngle;
    private PlayerController owner;
    private readonly List<Transform> blades = new List<Transform>();
    private readonly Dictionary<Enemy, float> hitTimers = new Dictionary<Enemy, float>();

    public static void Spawn(PlayerController owner, int bladeCount, float radius, float duration, float damage)
    {
        GameObject go = new GameObject("SkillOrbitBladesVFX");
        SkillOrbitBladesVFX fx = go.AddComponent<SkillOrbitBladesVFX>();
        fx.owner = owner;
        fx.target = owner.transform;
        fx.radius = radius;
        fx.duration = duration;
        fx.damage = damage;

        Sprite bladeSprite = RuntimeSpriteFactory.GetBlade();
        for (int i = 0; i < bladeCount; i++)
        {
            GameObject b = new GameObject("Blade_" + i);
            b.transform.SetParent(go.transform);
            SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = bladeSprite;
            sr.color = new Color(0.8f, 0.95f, 1f, 0.95f);
            sr.sortingOrder = 16;
            b.transform.localScale = Vector3.one * 0.95f;
            fx.blades.Add(b.transform);
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;

        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = target.position;
        duration -= Time.deltaTime;
        if (duration <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        currentAngle += rotateSpeed * Time.deltaTime;

        List<Enemy> keys = new List<Enemy>(hitTimers.Keys);
        foreach (Enemy k in keys)
        {
            if (k == null)
            {
                hitTimers.Remove(k);
                continue;
            }
            hitTimers[k] -= Time.deltaTime;
            if (hitTimers[k] <= 0f) hitTimers.Remove(k);
        }

        int count = blades.Count;
        for (int i = 0; i < count; i++)
        {
            float angleDeg = currentAngle + (360f / count) * i;
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 localPos = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);
            blades[i].localPosition = localPos;
            blades[i].localRotation = Quaternion.Euler(0f, 0f, angleDeg - 90f);

            Collider2D[] hits = Physics2D.OverlapCircleAll(blades[i].position, 0.55f);
            for (int h = 0; h < hits.Length; h++)
            {
                Enemy enemy = hits[h].GetComponent<Enemy>();
                if (enemy == null || enemy.IsDead) continue;
                if (hitTimers.ContainsKey(enemy)) continue;

                hitTimers[enemy] = 0.45f;
                bool isCrit = owner != null && Random.value < owner.critChance;
                float dmg = isCrit ? damage * owner.critMultiplier : damage;
                Vector2 away = ((Vector2)(enemy.transform.position - target.position)).normalized;
                enemy.TakeDamage(dmg, away, 2.5f, isCrit);
            }
        }
    }
}
