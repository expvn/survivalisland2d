using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AchievementManager : MonoBehaviour
{
    public static AchievementManager instance;

    public enum AchievementCategory
    {
        All = -1,
        Slayer = 0,
        Species = 1,
        Survival = 2,
        Level = 3,
        Score = 4,
        Scavenger = 5,
        Shop = 6,
        Mastery = 7
    }

    public class AchievementData
    {
        public string id;
        public string title;
        public string description;
        public AchievementCategory category;
        public int target;
        public int progress;
        public bool unlocked;
        public int rewardScore;
        public int rewardExp;
        public int iconIndex;
    }

    public class RowView
    {
        public GameObject root;
        public Image background;
        public Image icon;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI descText;
        public TextMeshProUGUI progressText;
        public Slider progressBar;
        public TextMeshProUGUI statusBadge;
    }

    [Header("UI References")]
    [SerializeField] private GameObject achievementPanel;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TextMeshProUGUI openButtonLabel;
    [SerializeField] private TextMeshProUGUI summaryText;
    [SerializeField] private Transform listContainer;
    [SerializeField] private GameObject rowTemplate;

    [Header("Filter Buttons")]
    [SerializeField] private Button filterAllButton;
    [SerializeField] private Button filterUnlockedButton;
    [SerializeField] private Button filterLockedButton;

    [Header("Toast Banner")]
    [SerializeField] private GameObject toastRoot;
    [SerializeField] private TextMeshProUGUI toastTitleText;
    [SerializeField] private TextMeshProUGUI toastDescText;

    [Header("Category Icons (8)")]
    [SerializeField] private Sprite[] categoryIcons = new Sprite[8];

    private readonly List<AchievementData> achievements = new List<AchievementData>();
    private readonly List<RowView> rowViews = new List<RowView>();
    private readonly Queue<AchievementData> toastQueue = new Queue<AchievementData>();

    private float toastTimer;
    private int filterMode = 0; // 0 = Tất cả, 1 = Đã mở, 2 = Chưa mở

    private int totalKillsSaved;
    private int slimeKillsSaved;
    private int skeletonKillsSaved;
    private int bloodKillsSaved;
    private int demonKillsSaved;
    private int waterPickupSaved;
    private int energyPickupSaved;
    private int healthPickupSaved;
    private int swordPickupSaved;
    private int shopBuysSaved;
    private int shopSpentSaved;
    private int skillCastsSaved;
    private int dashCountSaved;
    private int attackCountSaved;
    private int critCountSaved;

    public int TotalCount => achievements.Count;
    public int UnlockedCount
    {
        get
        {
            int c = 0;
            for (int i = 0; i < achievements.Count; i++)
            {
                if (achievements[i].unlocked) c++;
            }
            return c;
        }
    }

    public bool IsOpen => achievementPanel != null && achievementPanel.activeSelf;

    public void Configure(
        GameObject panel,
        Button openBtn,
        Button closeBtn,
        TextMeshProUGUI openLabel,
        TextMeshProUGUI summaryTxt,
        Transform container,
        GameObject template,
        Button allBtn,
        Button unlockedBtn,
        Button lockedBtn,
        GameObject toastObj,
        TextMeshProUGUI toastTitle,
        TextMeshProUGUI toastDesc,
        Sprite[] catIcons)
    {
        achievementPanel = panel;
        openButton = openBtn;
        closeButton = closeBtn;
        openButtonLabel = openLabel;
        summaryText = summaryTxt;
        listContainer = container;
        rowTemplate = template;
        filterAllButton = allBtn;
        filterUnlockedButton = unlockedBtn;
        filterLockedButton = lockedBtn;
        toastRoot = toastObj;
        toastTitleText = toastTitle;
        toastDescText = toastDesc;
        categoryIcons = catIcons;
        BindUI();
    }

    private void Awake()
    {
        instance = this;
        Build100Achievements();
        LoadSavedState();
    }

    private void Start()
    {
        BindUI();
        BuildRowsIfNeeded();

        if (achievementPanel != null) achievementPanel.SetActive(false);
        if (toastRoot != null) toastRoot.SetActive(false);

        UpdateOpenButtonLabel();
    }

    private void Update()
    {
        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f && toastRoot != null)
            {
                toastRoot.SetActive(false);
            }
        }

        if (toastTimer <= 0f && toastQueue.Count > 0)
        {
            AchievementData next = toastQueue.Dequeue();
            if (toastRoot != null)
            {
                toastRoot.SetActive(true);
                if (toastTitleText != null) toastTitleText.text = $"THÀNH TỰU MỞ KHÓA: {next.title}";
                if (toastDescText != null) toastDescText.text = $"{next.description}  (+{next.rewardScore} điểm, +{next.rewardExp} EXP)";
                toastTimer = 3.2f;
            }
        }
    }

    private void BindUI()
    {
        if (openButton != null)
        {
            openButton.onClick.RemoveAllListeners();
            openButton.onClick.AddListener(TogglePanel);
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePanel);
        }
        if (filterAllButton != null)
        {
            filterAllButton.onClick.RemoveAllListeners();
            filterAllButton.onClick.AddListener(() => SetFilter(0));
        }
        if (filterUnlockedButton != null)
        {
            filterUnlockedButton.onClick.RemoveAllListeners();
            filterUnlockedButton.onClick.AddListener(() => SetFilter(1));
        }
        if (filterLockedButton != null)
        {
            filterLockedButton.onClick.RemoveAllListeners();
            filterLockedButton.onClick.AddListener(() => SetFilter(2));
        }
    }

    public void TogglePanel()
    {
        if (achievementPanel == null) return;
        bool open = !achievementPanel.activeSelf;
        if (open)
        {
            GameManager.gm?.CloseSecondaryModals(exceptAchievements: true);
            achievementPanel.SetActive(true);
            BuildRowsIfNeeded();
            RefreshUI();
            GameManager.gm?.PlaySelectSound();
        }
        else
        {
            achievementPanel.SetActive(false);
        }
        GameManager.gm?.RefreshTimeScale();
    }

    public void ClosePanel()
    {
        if (achievementPanel == null) return;
        achievementPanel.SetActive(false);
        GameManager.gm?.RefreshTimeScale();
    }

    private void SetFilter(int mode)
    {
        filterMode = mode;
        GameManager.gm?.PlaySelectSound();
        RefreshUI();
    }

    /// <summary>
    /// Xây dựng đúng 100 thành tựu thuộc 8 nhóm để người chơi chinh phục suốt hành trình 45 phút+.
    /// </summary>
    private void Build100Achievements()
    {
        achievements.Clear();

        // 1. Diệt quái tổng (13 thành tựu)
        int[] killTargets = { 1, 5, 15, 30, 60, 100, 175, 250, 400, 650, 1000, 1600, 2500 };
        string[] killTitles =
        {
            "Chiến Binh Tập Sự", "Nhát Chém Đầu Tiên", "Dọn Dẹp Bãi Quái", "Thợ Săn Đảo Hoang",
            "Kẻ Truy Quét", "Bách Quái Trảm", "Chiến Tướng Sinh Tồn", "Cơn Ác Mộng Quái Vật",
            "Đao Kiếm Vô Tình", "Chiến Thần Sáu Trăm", "Nghìn Xác Dưới Chân", "Huyền Thoại Đảo Chết", "Bá Chủ Sinh Tồn"
        };
        for (int i = 0; i < killTargets.Length; i++)
        {
            Add("kill_" + killTargets[i], killTitles[i], $"Tiêu diệt tổng cộng {killTargets[i]:n0} quái vật.",
                AchievementCategory.Slayer, killTargets[i], 20 + i * 20, 25 + i * 25, 0);
        }

        // 2. Săn theo từng loài (16 thành tựu: 4 loài x 4 mốc)
        AddSpeciesSeries("slime", "Slime", new[] { 5, 25, 75, 200 }, new[] { "Dọn Nhầy", "Thợ Săn Slime", "Khắc Tinh Slime", "Đại Đế Diệt Slime" });
        AddSpeciesSeries("skeleton", "Skeleton", new[] { 5, 25, 75, 200 }, new[] { "Đập Xương", "Kẻ Phá Mộ", "Thợ Săn Bộ Xương", "Ác Mộng Cốt Binh" });
        AddSpeciesSeries("blood", "Blood Monster", new[] { 5, 25, 75, 175 }, new[] { "Chạm Trán Huyết Quái", "Thợ Săn Huyết Ma", "Kẻ Hủy Diệt Huyết Quái", "Đồ Tể Huyết Tộc" });
        AddSpeciesSeries("demon", "Demon_A", new[] { 3, 15, 50, 125 }, new[] { "Kẻ Thách Thức Ác Quỷ", "Thợ Săn Demon", "Diệt Quỷ Sư", "Sát Quỷ Tối Thượng" });

        // 3. Thời gian sinh tồn (12 thành tựu)
        int[] timeSeconds = { 30, 60, 180, 300, 600, 900, 1200, 1500, 1800, 2100, 2400, 2700 };
        string[] timeLabels = { "30 giây", "1 phút", "3 phút", "5 phút", "10 phút", "15 phút", "20 phút", "25 phút", "30 phút", "35 phút", "40 phút", "45 phút" };
        for (int i = 0; i < timeSeconds.Length; i++)
        {
            Add("time_" + timeSeconds[i], $"Sinh Tồn {timeLabels[i]}", $"Sống sót liên tục trong {timeLabels[i]}.",
                AchievementCategory.Survival, timeSeconds[i], 25 + i * 25, 30 + i * 35, 2);
        }

        // 4. Thăng cấp (12 thành tựu)
        int[] levelTargets = { 2, 5, 8, 10, 15, 20, 25, 30, 35, 40, 45, 50 };
        for (int i = 0; i < levelTargets.Length; i++)
        {
            Add("lv_" + levelTargets[i], $"Đạt Cấp {levelTargets[i]}", $"Đưa nhân vật lên cấp độ {levelTargets[i]}.",
                AchievementCategory.Level, levelTargets[i], 30 + i * 30, 40 + i * 40, 3);
        }

        // 5. Tích lũy điểm (10 thành tựu)
        int[] scoreTargets = { 100, 300, 750, 1500, 3000, 6000, 12000, 25000, 50000, 100000 };
        for (int i = 0; i < scoreTargets.Length; i++)
        {
            Add("score_" + scoreTargets[i], $"Kho Báu {scoreTargets[i]:n0}", $"Tích lũy tổng cộng {scoreTargets[i]:n0} điểm.",
                AchievementCategory.Score, scoreTargets[i], 20 + i * 25, 25 + i * 30, 4);
        }

        // 6. Thu thập vật phẩm rơi (12 thành tựu: 4 loại x 3 mốc)
        AddPickupSeries("water", "Bình Nước", new[] { 3, 15, 50 });
        AddPickupSeries("energy", "Thịt / Năng Lượng", new[] { 3, 15, 50 });
        AddPickupSeries("health", "Bình Máu", new[] { 3, 15, 50 });
        AddPickupSeries("sword", "Thanh Kiếm", new[] { 1, 5, 20 });

        // 7. Mua sắm ở Shop (8 thành tựu)
        int[] buyCounts = { 1, 5, 15, 30 };
        for (int i = 0; i < buyCounts.Length; i++)
        {
            Add("shop_buy_" + buyCounts[i], $"Khách Quen Cấp {i + 1}", $"Mua vật phẩm từ Shop {buyCounts[i]} lần.",
                AchievementCategory.Shop, buyCounts[i], 25 + i * 25, 30 + i * 25, 6);
        }
        int[] spentCounts = { 150, 600, 2000, 6000 };
        for (int i = 0; i < spentCounts.Length; i++)
        {
            Add("shop_spent_" + spentCounts[i], $"Đại Gia Đảo Hoang {i + 1}", $"Chi tiêu tổng cộng {spentCounts[i]:n0} điểm trong Shop.",
                AchievementCategory.Shop, spentCounts[i], 40 + i * 40, 50 + i * 40, 6);
        }

        // 8. Kỹ năng, Thẻ nâng cấp & Kỳ tích chiến đấu (17 thành tựu -> Tổng cộng đúng 100!)
        Add("skill_learn_1", "Khởi Nguyên Pháp Thuật", "Học kỹ năng tự động đầu tiên.", AchievementCategory.Mastery, 1, 40, 40, 7);
        Add("skill_learn_2", "Song Kỹ Năng", "Sở hữu đồng thời 2 kỹ năng tự động.", AchievementCategory.Mastery, 2, 60, 60, 7);
        Add("skill_learn_4", "Bậc Thầy Đa Chiêu", "Sở hữu đồng thời 4 kỹ năng tự động.", AchievementCategory.Mastery, 4, 120, 120, 7);
        Add("skill_learn_6", "Kho Tàng Bí Thuật", "Sở hữu đồng thời 6 kỹ năng tự động.", AchievementCategory.Mastery, 6, 220, 200, 7);

        Add("skill_max_3", "Kỹ Năng Tinh Thông", "Nâng 1 kỹ năng lên Lv.3.", AchievementCategory.Mastery, 3, 80, 80, 7);
        Add("skill_max_5", "Tuyệt Kỹ Đỉnh Phong", "Nâng 1 kỹ năng đạt cấp tối đa Lv.5.", AchievementCategory.Mastery, 5, 200, 200, 7);

        Add("card_1", "Lựa Chọn Định Mệnh", "Chọn thẻ nâng cấp mốc 5 level lần đầu.", AchievementCategory.Mastery, 1, 40, 40, 7);
        Add("card_3", "Chiến Thuật Gia", "Chọn thẻ nâng cấp 3 lần trong cùng 1 ván.", AchievementCategory.Mastery, 3, 90, 90, 7);
        Add("card_6", "Siêu Chiến Binh", "Chọn thẻ nâng cấp 6 lần trong cùng 1 ván.", AchievementCategory.Mastery, 6, 180, 180, 7);
        Add("card_9", "Huyền Thoại Thẻ Bài", "Chọn thẻ nâng cấp 9 lần trong cùng 1 ván.", AchievementCategory.Mastery, 9, 320, 300, 7);

        Add("cast_10", "Tự Động Kích Hoạt", "Kỹ năng tự động kích hoạt 10 lần.", AchievementCategory.Mastery, 10, 40, 40, 7);
        Add("cast_50", "Mưa Phép Thuật", "Kỹ năng tự động kích hoạt 50 lần.", AchievementCategory.Mastery, 50, 100, 100, 7);
        Add("cast_150", "Bão Tố Kỹ Năng", "Kỹ năng tự động kích hoạt 150 lần.", AchievementCategory.Mastery, 150, 220, 220, 7);

        Add("feat_dash_25", "Thân Pháp Nhanh Nhẹn", "Thực hiện Dash (Space) 25 lần.", AchievementCategory.Mastery, 25, 45, 45, 7);
        Add("feat_atk_200", "Kiếm Sĩ Bền Bỉ", "Vung kiếm tấn công 200 lần.", AchievementCategory.Mastery, 200, 70, 70, 7);
        Add("feat_crit_25", "Đòn Đánh Chí Tử", "Gây ra 25 đòn đánh chí mạng.", AchievementCategory.Mastery, 25, 90, 90, 7);
        Add("feat_neardeath", "Chết Hụt Thoát Hiểm", "Máu tụt dưới 15% rồi hồi phục lại trên 50%.", AchievementCategory.Mastery, 1, 150, 150, 7);
    }

    private void AddSpeciesSeries(string prefix, string speciesName, int[] targets, string[] titles)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            Add($"sp_{prefix}_{targets[i]}", titles[i], $"Tiêu diệt {targets[i]:n0} quái {speciesName}.",
                AchievementCategory.Species, targets[i], 25 + i * 35, 30 + i * 40, 1);
        }
    }

    private void AddPickupSeries(string key, string label, int[] targets)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            Add($"pick_{key}_{targets[i]}", $"Thu Thập {label} {i + 1}", $"Nhặt {targets[i]:n0} {label} rơi từ quái.",
                AchievementCategory.Scavenger, targets[i], 20 + i * 25, 25 + i * 30, 5);
        }
    }

    private void Add(string id, string title, string desc, AchievementCategory cat, int target, int rewardScore, int rewardExp, int iconIdx)
    {
        achievements.Add(new AchievementData
        {
            id = id,
            title = title,
            description = desc,
            category = cat,
            target = target,
            progress = 0,
            unlocked = false,
            rewardScore = rewardScore,
            rewardExp = rewardExp,
            iconIndex = iconIdx
        });
    }

    private void LoadSavedState()
    {
        totalKillsSaved = PlayerPrefs.GetInt("ACH_STAT_KILLS", 0);
        slimeKillsSaved = PlayerPrefs.GetInt("ACH_STAT_SLIME", 0);
        skeletonKillsSaved = PlayerPrefs.GetInt("ACH_STAT_SKELETON", 0);
        bloodKillsSaved = PlayerPrefs.GetInt("ACH_STAT_BLOOD", 0);
        demonKillsSaved = PlayerPrefs.GetInt("ACH_STAT_DEMON", 0);
        waterPickupSaved = PlayerPrefs.GetInt("ACH_STAT_WATER", 0);
        energyPickupSaved = PlayerPrefs.GetInt("ACH_STAT_ENERGY", 0);
        healthPickupSaved = PlayerPrefs.GetInt("ACH_STAT_HEALTH", 0);
        swordPickupSaved = PlayerPrefs.GetInt("ACH_STAT_SWORD", 0);
        shopBuysSaved = PlayerPrefs.GetInt("ACH_STAT_SHOP_BUY", 0);
        shopSpentSaved = PlayerPrefs.GetInt("ACH_STAT_SHOP_SPENT", 0);
        skillCastsSaved = PlayerPrefs.GetInt("ACH_STAT_CAST", 0);
        dashCountSaved = PlayerPrefs.GetInt("ACH_STAT_DASH", 0);
        attackCountSaved = PlayerPrefs.GetInt("ACH_STAT_ATK", 0);
        critCountSaved = PlayerPrefs.GetInt("ACH_STAT_CRIT", 0);

        for (int i = 0; i < achievements.Count; i++)
        {
            AchievementData a = achievements[i];
            a.unlocked = PlayerPrefs.GetInt("ACH_UNLOCK_" + a.id, 0) == 1;
            a.progress = PlayerPrefs.GetInt("ACH_PROG_" + a.id, 0);
            if (a.unlocked && a.progress < a.target) a.progress = a.target;
        }
    }

    private void UpdateProgressPrefix(string prefix, int value, bool accumulateAsMax = true)
    {
        bool dirty = false;
        for (int i = 0; i < achievements.Count; i++)
        {
            AchievementData a = achievements[i];
            if (!a.id.StartsWith(prefix)) continue;

            int newProg = accumulateAsMax ? Mathf.Max(a.progress, value) : value;
            if (newProg != a.progress)
            {
                a.progress = Mathf.Min(newProg, a.target);
                PlayerPrefs.SetInt("ACH_PROG_" + a.id, a.progress);
                dirty = true;
            }

            if (!a.unlocked && a.progress >= a.target)
            {
                Unlock(a);
                dirty = true;
            }
        }

        if (dirty)
        {
            UpdateOpenButtonLabel();
            if (IsOpen) RefreshUI();
        }
    }

    private void Unlock(AchievementData a)
    {
        a.unlocked = true;
        a.progress = a.target;
        PlayerPrefs.SetInt("ACH_UNLOCK_" + a.id, 1);
        PlayerPrefs.SetInt("ACH_PROG_" + a.id, a.target);

        toastQueue.Enqueue(a);
        GameManager.gm?.AddAchievementBonus(a.rewardScore, a.rewardExp);
        UpdateOpenButtonLabel();
    }

    public void RecordKill(Enemy.EnemyKind kind)
    {
        totalKillsSaved++;
        PlayerPrefs.SetInt("ACH_STAT_KILLS", totalKillsSaved);
        UpdateProgressPrefix("kill_", totalKillsSaved);

        switch (kind)
        {
            case Enemy.EnemyKind.Slime:
                slimeKillsSaved++;
                PlayerPrefs.SetInt("ACH_STAT_SLIME", slimeKillsSaved);
                UpdateProgressPrefix("sp_slime_", slimeKillsSaved);
                break;
            case Enemy.EnemyKind.Skeleton:
                skeletonKillsSaved++;
                PlayerPrefs.SetInt("ACH_STAT_SKELETON", skeletonKillsSaved);
                UpdateProgressPrefix("sp_skeleton_", skeletonKillsSaved);
                break;
            case Enemy.EnemyKind.BloodMonster:
                bloodKillsSaved++;
                PlayerPrefs.SetInt("ACH_STAT_BLOOD", bloodKillsSaved);
                UpdateProgressPrefix("sp_blood_", bloodKillsSaved);
                break;
            case Enemy.EnemyKind.DemonA:
                demonKillsSaved++;
                PlayerPrefs.SetInt("ACH_STAT_DEMON", demonKillsSaved);
                UpdateProgressPrefix("sp_demon_", demonKillsSaved);
                break;
        }
    }

    public void RecordSurvivalTime(int seconds)
    {
        UpdateProgressPrefix("time_", seconds);
    }

    public void RecordLevel(int level)
    {
        UpdateProgressPrefix("lv_", level);
    }

    public void RecordScore(int totalScoreEarned)
    {
        UpdateProgressPrefix("score_", totalScoreEarned);
    }

    public void RecordItemPickup(string key)
    {
        switch (key)
        {
            case "water":
                waterPickupSaved++;
                PlayerPrefs.SetInt("ACH_STAT_WATER", waterPickupSaved);
                UpdateProgressPrefix("pick_water_", waterPickupSaved);
                break;
            case "energy":
                energyPickupSaved++;
                PlayerPrefs.SetInt("ACH_STAT_ENERGY", energyPickupSaved);
                UpdateProgressPrefix("pick_energy_", energyPickupSaved);
                break;
            case "health":
                healthPickupSaved++;
                PlayerPrefs.SetInt("ACH_STAT_HEALTH", healthPickupSaved);
                UpdateProgressPrefix("pick_health_", healthPickupSaved);
                break;
            case "sword":
                swordPickupSaved++;
                PlayerPrefs.SetInt("ACH_STAT_SWORD", swordPickupSaved);
                UpdateProgressPrefix("pick_sword_", swordPickupSaved);
                break;
        }
    }

    public void RecordShopPurchase(int spentAmount)
    {
        shopBuysSaved++;
        shopSpentSaved += spentAmount;
        PlayerPrefs.SetInt("ACH_STAT_SHOP_BUY", shopBuysSaved);
        PlayerPrefs.SetInt("ACH_STAT_SHOP_SPENT", shopSpentSaved);
        UpdateProgressPrefix("shop_buy_", shopBuysSaved);
        UpdateProgressPrefix("shop_spent_", shopSpentSaved);
    }

    public void RecordSkillState(int learnedSkillCount, int maxSkillLevel, int totalCardsPicked)
    {
        UpdateProgressPrefix("skill_learn_", learnedSkillCount);
        UpdateProgressPrefix("skill_max_", maxSkillLevel);
        UpdateProgressPrefix("card_", totalCardsPicked);
    }

    public void RecordSkillCast(int _)
    {
        skillCastsSaved++;
        PlayerPrefs.SetInt("ACH_STAT_CAST", skillCastsSaved);
        UpdateProgressPrefix("cast_", skillCastsSaved);
    }

    public void RecordDash()
    {
        dashCountSaved++;
        PlayerPrefs.SetInt("ACH_STAT_DASH", dashCountSaved);
        UpdateProgressPrefix("feat_dash_", dashCountSaved);
    }

    public void RecordAttack()
    {
        attackCountSaved++;
        PlayerPrefs.SetInt("ACH_STAT_ATK", attackCountSaved);
        UpdateProgressPrefix("feat_atk_", attackCountSaved);
    }

    public void RecordCrit()
    {
        critCountSaved++;
        PlayerPrefs.SetInt("ACH_STAT_CRIT", critCountSaved);
        UpdateProgressPrefix("feat_crit_", critCountSaved);
    }

    public void RecordNearDeathRecovery()
    {
        UpdateProgressPrefix("feat_neardeath", 1);
    }

    private void UpdateOpenButtonLabel()
    {
        if (openButtonLabel != null)
        {
            openButtonLabel.text = $"Thành tựu ({UnlockedCount}/{TotalCount})";
        }
    }

    private void BuildRowsIfNeeded()
    {
        if (listContainer == null || rowTemplate == null || rowViews.Count > 0) return;

        rowTemplate.SetActive(false);

        for (int i = 0; i < achievements.Count; i++)
        {
            GameObject clone = Instantiate(rowTemplate, listContainer);
            clone.name = "AchRow_" + i;
            clone.SetActive(true);

            RowView rv = new RowView
            {
                root = clone,
                background = clone.GetComponent<Image>(),
                icon = clone.transform.Find("Icon")?.GetComponent<Image>(),
                titleText = clone.transform.Find("Title")?.GetComponent<TextMeshProUGUI>(),
                descText = clone.transform.Find("Desc")?.GetComponent<TextMeshProUGUI>(),
                progressText = clone.transform.Find("ProgressText")?.GetComponent<TextMeshProUGUI>(),
                progressBar = clone.transform.Find("ProgressBar")?.GetComponent<Slider>(),
                statusBadge = clone.transform.Find("StatusBadge")?.GetComponent<TextMeshProUGUI>()
            };
            rowViews.Add(rv);
        }
    }

    public void RefreshUI()
    {
        int unlockedCount = UnlockedCount;
        if (summaryText != null)
        {
            summaryText.text = $"BẢNG THÀNH TỰU SINH TỒN   —   Đã hoàn thành: {unlockedCount} / {achievements.Count}";
        }

        for (int i = 0; i < achievements.Count && i < rowViews.Count; i++)
        {
            AchievementData a = achievements[i];
            RowView rv = rowViews[i];

            bool visible = filterMode == 0 || (filterMode == 1 && a.unlocked) || (filterMode == 2 && !a.unlocked);
            rv.root.SetActive(visible);
            if (!visible) continue;

            if (rv.titleText != null) rv.titleText.text = $"{i + 1}. {a.title}";
            if (rv.descText != null) rv.descText.text = $"{a.description}  (+{a.rewardScore}đ, +{a.rewardExp} EXP)";
            if (rv.progressText != null) rv.progressText.text = $"{Mathf.Min(a.progress, a.target):n0} / {a.target:n0}";
            if (rv.progressBar != null)
            {
                rv.progressBar.maxValue = Mathf.Max(1, a.target);
                rv.progressBar.value = Mathf.Min(a.progress, a.target);
            }
            if (rv.icon != null && categoryIcons != null && a.iconIndex >= 0 && a.iconIndex < categoryIcons.Length && categoryIcons[a.iconIndex] != null)
            {
                rv.icon.sprite = categoryIcons[a.iconIndex];
                rv.icon.color = a.unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.85f);
            }
            if (rv.statusBadge != null)
            {
                rv.statusBadge.text = a.unlocked ? "HOÀN THÀNH" : "CHƯA XONG";
                rv.statusBadge.color = a.unlocked ? new Color(0.35f, 1f, 0.45f) : new Color(0.8f, 0.8f, 0.85f);
            }
            if (rv.background != null)
            {
                rv.background.color = a.unlocked
                    ? new Color(0.14f, 0.28f, 0.18f, 0.92f)
                    : new Color(0.12f, 0.14f, 0.20f, 0.88f);
            }
        }
    }
}
