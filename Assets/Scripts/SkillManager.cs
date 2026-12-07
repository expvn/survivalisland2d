using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillManager : MonoBehaviour
{
    public enum SkillId
    {
        LightningStrike,
        FireballVolley,
        OrbitingBlades,
        ShockwaveNova,
        FrostNova,
        HealingSanctuary,
        WhirlwindSlash
    }

    public enum StatUpgradeId
    {
        Vitality,
        Might,
        Swiftness,
        IronSkin,
        DeadlyCrit,
        ArcaneFocus,
        SurvivorInstinct
    }

    [System.Serializable]
    public class SkillRuntime
    {
        public SkillId id;
        public string displayName;
        public string description;
        public int level;
        public int maxLevel = 5;
        public float baseCooldown;
        public float cooldownTimer;
        public Sprite icon;
        public Color accentColor;
    }

    [System.Serializable]
    public class SkillSlotUI
    {
        public GameObject root;
        public Image iconImage;
        public Image cooldownOverlay;
        public TextMeshProUGUI cooldownText;
        public TextMeshProUGUI levelText;
    }

    public class UpgradeOption
    {
        public bool isSkill;
        public SkillId skillId;
        public StatUpgradeId statId;
        public string title;
        public string subtitle;
        public string description;
        public Sprite icon;
        public Color accentColor;
    }

    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip castMeleeClip;
    [SerializeField] private AudioClip castMagicClip;

    [Header("HUD Skill Slots")]
    [SerializeField] private List<SkillSlotUI> skillSlots = new List<SkillSlotUI>();

    [Header("Icons (Auto-assigned in Editor Setup)")]
    [SerializeField] private Sprite[] skillIcons = new Sprite[7];
    [SerializeField] private Sprite[] statIcons = new Sprite[7];

    private readonly List<SkillRuntime> allSkillDefinitions = new List<SkillRuntime>();
    private readonly List<SkillRuntime> learnedSkills = new List<SkillRuntime>();
    private readonly Dictionary<StatUpgradeId, int> statUpgradeCounts = new Dictionary<StatUpgradeId, int>();

    public IReadOnlyList<SkillRuntime> LearnedSkills => learnedSkills;
    public int TotalCasts { get; private set; }
    public int TotalCardsPicked { get; private set; }

    private void Awake()
    {
        InitializeDefinitions();
    }

    private void Start()
    {
        if (player == null && GameManager.gm != null)
        {
            player = GameManager.gm.player;
        }
        RefreshSkillHUD();
    }

    private void InitializeDefinitions()
    {
        allSkillDefinitions.Clear();
        learnedSkills.Clear();
        statUpgradeCounts.Clear();

        AddDef(SkillId.LightningStrike, "Sét Phán Quyết", "Giáng tia sét công phá quái gần nhất.", 10f, new Color(0.45f, 0.85f, 1f), 0);
        AddDef(SkillId.FireballVolley, "Cầu Lửa Hủy Diệt", "Phóng loạt cầu lửa phát nổ diện rộng.", 9f, new Color(1f, 0.45f, 0.18f), 1);
        AddDef(SkillId.OrbitingBlades, "Vòng Kiếm Hộ Thể", "Triệu hồi kiếm xoay quanh bản thân 5.5s.", 14f, new Color(0.65f, 0.92f, 1f), 2);
        AddDef(SkillId.ShockwaveNova, "Sóng Xung Kích", "Phóng vòng chấn động đẩy lùi toàn bộ quái.", 12f, new Color(1f, 0.82f, 0.25f), 3);
        AddDef(SkillId.FrostNova, "Mưa Băng Giá", "Đóng băng vùng quái đông, làm chậm 50%.", 15f, new Color(0.35f, 0.85f, 1f), 4);
        AddDef(SkillId.HealingSanctuary, "Hào Quang Sinh Mệnh", "Hồi máu, đỡ đói/khát và thiêu đốt quái gần.", 18f, new Color(0.35f, 0.95f, 0.48f), 5);
        AddDef(SkillId.WhirlwindSlash, "Cuồng Phong Trảm", "Tung sóng kiếm xuyên phá đa hướng.", 11f, new Color(1f, 0.28f, 0.35f), 6);
    }

    private void AddDef(SkillId id, string name, string desc, float cd, Color color, int iconIdx)
    {
        Sprite icon = (skillIcons != null && iconIdx < skillIcons.Length) ? skillIcons[iconIdx] : null;
        allSkillDefinitions.Add(new SkillRuntime
        {
            id = id,
            displayName = name,
            description = desc,
            level = 0,
            maxLevel = 5,
            baseCooldown = cd,
            cooldownTimer = 0f,
            icon = icon,
            accentColor = color
        });
    }

    public void ConfigureVisuals(
        List<SkillSlotUI> slots,
        Sprite[] newSkillIcons,
        Sprite[] newStatIcons,
        AudioClip meleeClip,
        AudioClip magicClip)
    {
        skillSlots = slots;
        skillIcons = newSkillIcons;
        statIcons = newStatIcons;
        castMeleeClip = meleeClip;
        castMagicClip = magicClip;
        InitializeDefinitions();
        RefreshSkillHUD();
    }

    private void Update()
    {
        if (player == null || player.IsDead || Time.timeScale <= 0f) return;

        for (int i = 0; i < learnedSkills.Count; i++)
        {
            SkillRuntime skill = learnedSkills[i];
            if (skill.cooldownTimer > 0f)
            {
                skill.cooldownTimer -= Time.deltaTime;
                if (skill.cooldownTimer < 0f) skill.cooldownTimer = 0f;
            }

            if (skill.cooldownTimer <= 0f)
            {
                if (TryExecuteSkill(skill))
                {
                    float effectiveCd = GetEffectiveCooldown(skill);
                    skill.cooldownTimer = effectiveCd;
                    TotalCasts++;
                    AchievementManager.instance?.RecordSkillCast(TotalCasts);
                }
            }
        }

        RefreshSkillHUD();
    }

    public float GetEffectiveCooldown(SkillRuntime skill)
    {
        float levelFactor = 1f - (skill.level - 1) * 0.06f; // Mỗi cấp giảm 6% cooldown
        float playerCdr = (player != null) ? Mathf.Clamp(player.cooldownReduction, 0f, 0.5f) : 0f;
        return Mathf.Max(3f, skill.baseCooldown * levelFactor * (1f - playerCdr));
    }

    private bool TryExecuteSkill(SkillRuntime skill)
    {
        Vector3 pPos = player.transform.position;

        switch (skill.id)
        {
            case SkillId.LightningStrike:
            {
                List<Enemy> targets = FindNearestEnemies(pPos, 9f, 1 + skill.level);
                if (targets.Count == 0) return false;

                float dmg = player.atkDmg * (2.6f + 0.7f * skill.level);
                foreach (Enemy e in targets)
                {
                    SkillLightningVFX.Spawn(pPos, e.transform.position);
                    bool crit = RollCrit(dmg, out float finalDmg);
                    Vector2 away = ((Vector2)(e.transform.position - pPos)).normalized;
                    e.TakeDamage(finalDmg, away, 2f, crit);
                }
                PlayCastSound(castMagicClip);
                return true;
            }

            case SkillId.FireballVolley:
            {
                List<Enemy> targets = FindNearestEnemies(pPos, 10f, 1 + skill.level);
                if (targets.Count == 0) return false;

                float dmg = player.atkDmg * (2.0f + 0.6f * skill.level);
                Sprite orb = RuntimeSpriteFactory.GetSoftOrb();
                for (int i = 0; i < targets.Count; i++)
                {
                    Vector2 dir = ((Vector2)(targets[i].transform.position - pPos)).normalized;
                    GameObject go = new GameObject("SkillFireball");
                    go.transform.position = pPos;
                    SkillProjectileVFX proj = go.AddComponent<SkillProjectileVFX>();
                    proj.Init(player, dir, 9.5f, dmg, 1.6f + skill.level * 0.15f, false, 1.5f, new Color(1f, 0.45f, 0.1f, 0.95f), orb, 0.75f);
                }
                PlayCastSound(castMagicClip);
                return true;
            }

            case SkillId.OrbitingBlades:
            {
                float dmg = player.atkDmg * (1.4f + 0.35f * skill.level);
                int count = 2 + (skill.level - 1);
                SkillOrbitBladesVFX.Spawn(player, count, 2.2f, 5.5f, dmg);
                PlayCastSound(castMeleeClip);
                return true;
            }

            case SkillId.ShockwaveNova:
            {
                float radius = 4.0f + 0.5f * skill.level;
                float dmg = player.atkDmg * (2.2f + 0.6f * skill.level);
                Collider2D[] hits = Physics2D.OverlapCircleAll(pPos, radius);
                for (int i = 0; i < hits.Length; i++)
                {
                    Enemy e = hits[i].GetComponent<Enemy>();
                    if (e == null || e.IsDead) continue;
                    bool crit = RollCrit(dmg, out float finalDmg);
                    Vector2 away = ((Vector2)(e.transform.position - pPos)).normalized;
                    e.TakeDamage(finalDmg, away, 9f, crit);
                }
                SkillPulseVFX.Spawn(pPos, radius, 0.45f, new Color(1f, 0.84f, 0.25f, 0.9f));
                PlayCastSound(castMeleeClip);
                return true;
            }

            case SkillId.FrostNova:
            {
                List<Enemy> targets = FindNearestEnemies(pPos, 8.5f, 1);
                Vector3 center = targets.Count > 0 ? targets[0].transform.position : pPos;
                float radius = 3.0f + 0.35f * skill.level;
                float totalDmg = player.atkDmg * (2.2f + 0.55f * skill.level);
                float slow = Mathf.Clamp(0.45f + 0.05f * skill.level, 0.45f, 0.7f);
                SkillFrostZoneVFX.Spawn(player, center, radius, 4.5f, totalDmg, slow);
                PlayCastSound(castMagicClip);
                return true;
            }

            case SkillId.HealingSanctuary:
            {
                float healAmt = player.maxHealth * (0.15f + 0.04f * skill.level);
                player.Heal(healAmt);
                if (GameManager.gm != null)
                {
                    GameManager.gm.GiamDoi(40f + 15f * skill.level);
                    GameManager.gm.GiamKhat(40f + 15f * skill.level);
                }

                float radius = 3.5f;
                float dmg = player.atkDmg * (1.2f + 0.4f * skill.level);
                Collider2D[] hits = Physics2D.OverlapCircleAll(pPos, radius);
                for (int i = 0; i < hits.Length; i++)
                {
                    Enemy e = hits[i].GetComponent<Enemy>();
                    if (e == null || e.IsDead) continue;
                    bool crit = RollCrit(dmg, out float finalDmg);
                    Vector2 away = ((Vector2)(e.transform.position - pPos)).normalized;
                    e.TakeDamage(finalDmg, away, 4f, crit);
                }

                SkillPulseVFX.Spawn(pPos, radius, 0.55f, new Color(0.35f, 0.95f, 0.5f, 0.85f));
                PlayCastSound(castMagicClip);
                return true;
            }

            case SkillId.WhirlwindSlash:
            {
                int waves = 4 + skill.level;
                float dmg = player.atkDmg * (1.8f + 0.5f * skill.level);
                Sprite crescent = RuntimeSpriteFactory.GetCrescent();
                for (int i = 0; i < waves; i++)
                {
                    float angleDeg = (360f / waves) * i;
                    float rad = angleDeg * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    GameObject go = new GameObject("SkillSlash");
                    go.transform.position = pPos;
                    SkillProjectileVFX proj = go.AddComponent<SkillProjectileVFX>();
                    proj.Init(player, dir, 10.5f, dmg, 0f, true, 0.75f, new Color(1f, 0.3f, 0.35f, 0.95f), crescent, 1.15f);
                }
                PlayCastSound(castMeleeClip);
                return true;
            }
        }

        return false;
    }

    private bool RollCrit(float baseDmg, out float finalDmg)
    {
        bool crit = player != null && Random.value < player.critChance;
        finalDmg = crit ? baseDmg * player.critMultiplier : baseDmg;
        return crit;
    }

    private void PlayCastSound(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip, 0.65f);
        }
    }

    private List<Enemy> FindNearestEnemies(Vector3 origin, float range, int maxCount)
    {
        Collider2D[] cols = Physics2D.OverlapCircleAll(origin, range);
        List<Enemy> found = new List<Enemy>();
        for (int i = 0; i < cols.Length; i++)
        {
            Enemy e = cols[i].GetComponent<Enemy>();
            if (e != null && !e.IsDead)
            {
                found.Add(e);
            }
        }

        found.Sort((a, b) =>
        {
            float da = (a.transform.position - origin).sqrMagnitude;
            float db = (b.transform.position - origin).sqrMagnitude;
            return da.CompareTo(db);
        });

        if (found.Count > maxCount)
        {
            found.RemoveRange(maxCount, found.Count - maxCount);
        }
        return found;
    }

    public List<UpgradeOption> DrawThreeUpgradeOptions()
    {
        List<UpgradeOption> pool = new List<UpgradeOption>();

        // Các kỹ năng chưa đạt cấp tối đa
        foreach (SkillRuntime def in allSkillDefinitions)
        {
            if (def.level < def.maxLevel)
            {
                int nextLv = def.level + 1;
                pool.Add(new UpgradeOption
                {
                    isSkill = true,
                    skillId = def.id,
                    title = def.displayName,
                    subtitle = def.level == 0 ? "KỸ NĂNG MỚI (Lv.1)" : $"NÂNG CẤP (Lv.{nextLv})",
                    description = def.description + $"\nHồi chiêu: {GetEffectiveCooldownPreview(def, nextLv):0.#}s",
                    icon = def.icon,
                    accentColor = def.accentColor
                });
            }
        }

        // Các thẻ nâng cấp thuộc tính
        AddStatOptionToPool(pool, StatUpgradeId.Vitality, "Thể Lực Bền Bỉ", "THUỘC TÍNH", "+35 Máu tối đa & hồi ngay 35% HP.", 0, new Color(0.95f, 0.35f, 0.4f));
        AddStatOptionToPool(pool, StatUpgradeId.Might, "Sức Mạnh Hoang Dã", "THUỘC TÍNH", "+2.5 Sát thương (hoặc +18%) cho đòn đánh & kỹ năng.", 1, new Color(1f, 0.6f, 0.25f));
        AddStatOptionToPool(pool, StatUpgradeId.Swiftness, "Bước Chân Thần Tốc", "THUỘC TÍNH", "+0.45 Tốc độ chạy để thả diều quái dễ hơn.", 2, new Color(0.45f, 0.9f, 1f));
        AddStatOptionToPool(pool, StatUpgradeId.IronSkin, "Giáp Sắt Kiên Cố", "THUỘC TÍNH", "+3 Giáp giảm sát thương nhận & +15 Máu tối đa.", 3, new Color(0.75f, 0.8f, 0.9f));
        AddStatOptionToPool(pool, StatUpgradeId.DeadlyCrit, "Nhát Chém Chí Mạng", "THUỘC TÍNH", "+8% Tỉ lệ chí mạng & +20% Sát thương chí mạng.", 4, new Color(1f, 0.85f, 0.25f));

        if (player == null || player.cooldownReduction < 0.45f)
        {
            AddStatOptionToPool(pool, StatUpgradeId.ArcaneFocus, "Tâm Pháp Tinh Thông", "THUỘC TÍNH", "-10% Thời gian hồi chiêu cho toàn bộ kỹ năng.", 5, new Color(0.7f, 0.45f, 1f));
        }

        if (player == null || player.survivalDrainMultiplier > 0.5f)
        {
            AddStatOptionToPool(pool, StatUpgradeId.SurvivorInstinct, "Bản Năng Sinh Tồn", "THUỘC TÍNH", "Giảm 15% tốc độ tụt Đói/Khát & hồi ngay 250 Đói/Khát.", 6, new Color(0.4f, 0.9f, 0.45f));
        }

        // Xáo trộn và rút 3 thẻ khác nhau
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            UpgradeOption tmp = pool[i];
            pool[i] = pool[j];
            pool[j] = tmp;
        }

        List<UpgradeOption> result = new List<UpgradeOption>();
        for (int i = 0; i < Mathf.Min(3, pool.Count); i++)
        {
            result.Add(pool[i]);
        }
        return result;
    }

    private float GetEffectiveCooldownPreview(SkillRuntime skill, int nextLv)
    {
        float levelFactor = 1f - (nextLv - 1) * 0.06f;
        float playerCdr = (player != null) ? Mathf.Clamp(player.cooldownReduction, 0f, 0.5f) : 0f;
        return Mathf.Max(3f, skill.baseCooldown * levelFactor * (1f - playerCdr));
    }

    private void AddStatOptionToPool(
        List<UpgradeOption> pool,
        StatUpgradeId id,
        string title,
        string subtitle,
        string desc,
        int iconIdx,
        Color color)
    {
        Sprite icon = (statIcons != null && iconIdx < statIcons.Length) ? statIcons[iconIdx] : null;
        pool.Add(new UpgradeOption
        {
            isSkill = false,
            statId = id,
            title = title,
            subtitle = subtitle,
            description = desc,
            icon = icon,
            accentColor = color
        });
    }

    public void ApplyUpgradeOption(UpgradeOption option)
    {
        if (option == null) return;

        TotalCardsPicked++;

        if (option.isSkill)
        {
            SkillRuntime def = allSkillDefinitions.Find(s => s.id == option.skillId);
            if (def != null && def.level < def.maxLevel)
            {
                def.level++;
                if (def.level == 1 && !learnedSkills.Contains(def))
                {
                    learnedSkills.Add(def);
                    def.cooldownTimer = 0.5f; // Kích hoạt lần đầu ngay sau khi học!
                }
            }
        }
        else if (player != null)
        {
            if (!statUpgradeCounts.ContainsKey(option.statId)) statUpgradeCounts[option.statId] = 0;
            statUpgradeCounts[option.statId]++;

            switch (option.statId)
            {
                case StatUpgradeId.Vitality:
                    player.AddMaxHealth(35f, false);
                    player.Heal(player.maxHealth * 0.35f);
                    break;
                case StatUpgradeId.Might:
                    player.atkDmg += Mathf.Max(2.5f, player.atkDmg * 0.18f);
                    break;
                case StatUpgradeId.Swiftness:
                    player.speedMove = Mathf.Min(6.5f, player.speedMove + 0.45f);
                    break;
                case StatUpgradeId.IronSkin:
                    player.defense += 3f;
                    player.AddMaxHealth(15f, true);
                    break;
                case StatUpgradeId.DeadlyCrit:
                    player.critChance = Mathf.Min(0.8f, player.critChance + 0.08f);
                    player.critMultiplier += 0.2f;
                    break;
                case StatUpgradeId.ArcaneFocus:
                    player.cooldownReduction = Mathf.Min(0.5f, player.cooldownReduction + 0.1f);
                    break;
                case StatUpgradeId.SurvivorInstinct:
                    player.survivalDrainMultiplier = Mathf.Max(0.4f, player.survivalDrainMultiplier * 0.85f);
                    if (GameManager.gm != null)
                    {
                        GameManager.gm.GiamDoi(250f);
                        GameManager.gm.GiamKhat(250f);
                    }
                    break;
            }
        }

        int maxSkillLv = 0;
        for (int i = 0; i < learnedSkills.Count; i++)
        {
            if (learnedSkills[i].level > maxSkillLv) maxSkillLv = learnedSkills[i].level;
        }

        AchievementManager.instance?.RecordSkillState(learnedSkills.Count, maxSkillLv, TotalCardsPicked);
        RefreshSkillHUD();
    }

    public void RefreshSkillHUD()
    {
        if (skillSlots == null) return;

        for (int i = 0; i < skillSlots.Count; i++)
        {
            SkillSlotUI slot = skillSlots[i];
            if (slot == null || slot.root == null) continue;

            if (i < learnedSkills.Count)
            {
                SkillRuntime s = learnedSkills[i];
                slot.root.SetActive(true);
                if (slot.iconImage != null)
                {
                    slot.iconImage.sprite = s.icon;
                    slot.iconImage.color = Color.white;
                }
                if (slot.levelText != null)
                {
                    slot.levelText.text = "Lv." + s.level;
                }

                float maxCd = GetEffectiveCooldown(s);
                float ratio = maxCd > 0f ? Mathf.Clamp01(s.cooldownTimer / maxCd) : 0f;

                if (slot.cooldownOverlay != null)
                {
                    slot.cooldownOverlay.fillAmount = ratio;
                    slot.cooldownOverlay.enabled = s.cooldownTimer > 0.05f;
                }

                if (slot.cooldownText != null)
                {
                    if (s.cooldownTimer > 0.05f)
                    {
                        slot.cooldownText.text = Mathf.CeilToInt(s.cooldownTimer) + "s";
                        slot.cooldownText.gameObject.SetActive(true);
                    }
                    else
                    {
                        slot.cooldownText.gameObject.SetActive(false);
                    }
                }
            }
            else
            {
                slot.root.SetActive(false);
            }
        }
    }
}
