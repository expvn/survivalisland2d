using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager gm;
    public SpawnEnemy SpawnEnemy;
    public PlayerController player;

    float score;
    float totalScoreEarned;
    float highscore;
    float doi;
    float khat;
    int level;
    int currentExp;
    int expToNextLevel;

    public Slider slider_doi;
    public Slider slider_khat;
    public Slider slider_mau;
    public TextMeshProUGUI text_doi;
    public TextMeshProUGUI text_khat;
    public TextMeshProUGUI text_mau;
    public TextMeshProUGUI text_score;

    [Header("EXP Bottom Bar")]
    public Slider slider_exp;
    public TextMeshProUGUI text_exp;

    [Header("Gameplay Systems")]
    public SkillManager skillManager;
    public UpgradeCardPanel upgradeCardPanel;
    public ShopManager shopManager;
    public AchievementManager achievementManager;
    public AvatarStatsPopup statsPopup;

    [Header("UI Audio")]
    public AudioClip levelUpClip;
    public AudioClip selectClip;
    private AudioSource uiAudioSource;

    // DEAD
    public GameObject infoUI;
    public GameObject scoreUI;
    public GameObject deadBoard;
    public TextMeshProUGUI text_title_deadboard;
    public TextMeshProUGUI text_score_deadboard;

    // EXIT
    public GameObject exitUI;

    bool endGame;
    float secondTickTimer;
    readonly Queue<int> pendingUpgradeMilestones = new Queue<int>();

    public float survivalTime { get; private set; }
    public int totalKills { get; private set; }
    public int CurrentScore => Mathf.FloorToInt(score);
    public int CurrentExp => currentExp;
    public int ExpToNextLevel => expToNextLevel;
    public float CurrentHunger => doi;
    public float CurrentThirst => khat;

    private void Awake()
    {
        gm = this;
        uiAudioSource = gameObject.AddComponent<AudioSource>();
        uiAudioSource.playOnAwake = false;
        uiAudioSource.ignoreListenerPause = true;
    }

    void Start()
    {
        level = 1;
        currentExp = 0;
        expToNextLevel = GetExpRequiredForLevel(level);
        score = 0;
        totalScoreEarned = 0;
        doi = 1000f;
        khat = 1000f;
        survivalTime = 0f;
        totalKills = 0;

        if (slider_doi != null)
        {
            slider_doi.maxValue = 1000f;
            slider_doi.value = doi;
        }

        if (slider_khat != null)
        {
            slider_khat.maxValue = 1000f;
            slider_khat.value = khat;
        }

        if (text_doi != null) text_doi.text = doi.ToString("n0") + "/1,000";
        if (text_khat != null) text_khat.text = khat.ToString("n0") + "/1,000";
        if (text_score != null) text_score.text = score.ToString("n0");

        if (player != null)
        {
            HienThiMau(player.health, player.maxHealth);
        }

        RefreshExpUI();
        SpawnEnemy?.SyncWithLevel(level);
        highscore = PlayerPrefs.GetFloat("highscore", 0);
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (endGame) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscape();
        }

        if (Time.timeScale <= 0f) return;

        survivalTime += Time.deltaTime;
        secondTickTimer += Time.deltaTime;
        if (secondTickTimer >= 1f)
        {
            secondTickTimer -= 1f;
            achievementManager?.RecordSurvivalTime(Mathf.FloorToInt(survivalTime));
        }

        float drainMult = (player != null) ? player.survivalDrainMultiplier : 1f;
        doi -= Time.deltaTime * drainMult;
        khat -= 2f * Time.deltaTime * drainMult;

        if (doi <= 0f)
        {
            doi = 0f;
            TriggerSurvivalDeath();
        }

        if (khat <= 0f)
        {
            khat = 0f;
            TriggerSurvivalDeath();
        }

        if (slider_doi != null) slider_doi.value = doi;
        if (slider_khat != null) slider_khat.value = khat;
        if (text_doi != null) text_doi.text = doi.ToString("n0") + "/1,000";
        if (text_khat != null) text_khat.text = khat.ToString("n0") + "/1,000";

        if (player != null)
        {
            HienThiMau(player.health, player.maxHealth);
        }
    }

    private void TriggerSurvivalDeath()
    {
        if (endGame) return;
        endGame = true;
        if (player != null)
        {
            player.health = 0f;
            HienThiMau(0f, player.maxHealth);
            player.PlayerDead();
        }
    }

    private void HandleEscape()
    {
        if (upgradeCardPanel != null && upgradeCardPanel.IsOpen)
        {
            return;
        }
        if (shopManager != null && shopManager.IsOpen)
        {
            shopManager.CloseShop();
            return;
        }
        if (achievementManager != null && achievementManager.IsOpen)
        {
            achievementManager.ClosePanel();
            return;
        }
        if (statsPopup != null && statsPopup.IsOpen)
        {
            statsPopup.Close();
            return;
        }
        if (exitUI != null)
        {
            exitUI.SetActive(!exitUI.activeSelf);
            RefreshTimeScale();
        }
    }

    public void CloseSecondaryModals(bool exceptShop = false, bool exceptAchievements = false, bool exceptStats = false)
    {
        if (!exceptShop && shopManager != null && shopManager.IsOpen) shopManager.CloseShop();
        if (!exceptAchievements && achievementManager != null && achievementManager.IsOpen) achievementManager.ClosePanel();
        if (!exceptStats && statsPopup != null && statsPopup.IsOpen) statsPopup.Close();
    }

    public void RefreshTimeScale()
    {
        bool anyOpen =
            (exitUI != null && exitUI.activeSelf) ||
            (upgradeCardPanel != null && upgradeCardPanel.IsOpen) ||
            (shopManager != null && shopManager.IsOpen) ||
            (achievementManager != null && achievementManager.IsOpen) ||
            (statsPopup != null && statsPopup.IsOpen);

        Time.timeScale = (endGame || anyOpen) ? 0f : 1f;
    }

    public void HienThiMau(float health, float maxHealth)
    {
        float currentHealth = Mathf.Clamp(health, 0f, maxHealth);

        if (slider_mau != null)
        {
            slider_mau.maxValue = maxHealth;
            slider_mau.value = currentHealth;
        }

        if (text_mau != null)
        {
            text_mau.text = currentHealth.ToString("n0") + "/" + maxHealth.ToString("n0");
        }
    }

    public int GetExpRequiredForLevel(int lv)
    {
        return 80 + Mathf.Max(0, lv - 1) * 30;
    }

    public void AddKillRewards(int expGain, int scoreGain, Enemy.EnemyKind kind)
    {
        totalKills++;
        CongDiem(scoreGain);
        AddExp(expGain);
        achievementManager?.RecordKill(kind);
    }

    public void AddAchievementBonus(int bonusScore, int bonusExp)
    {
        if (bonusScore > 0) CongDiem(bonusScore);
        if (bonusExp > 0) AddExp(bonusExp);
    }

    public void CongDiem(int amount)
    {
        if (amount <= 0) return;
        score += amount;
        totalScoreEarned += amount;
        if (text_score != null) text_score.text = score.ToString("n0");
        achievementManager?.RecordScore(Mathf.FloorToInt(totalScoreEarned));

        if (shopManager != null && shopManager.IsOpen)
        {
            shopManager.RefreshUI();
        }
    }

    public bool SpendScore(int amount)
    {
        if (amount <= 0) return true;
        if (score < amount) return false;

        score -= amount;
        if (text_score != null) text_score.text = score.ToString("n0");
        achievementManager?.RecordShopPurchase(amount);
        return true;
    }

    public void AddExp(int amount)
    {
        if (amount <= 0 || endGame) return;

        currentExp += amount;
        bool leveledUp = false;

        while (currentExp >= expToNextLevel)
        {
            currentExp -= expToNextLevel;
            level++;
            expToNextLevel = GetExpRequiredForLevel(level);
            leveledUp = true;

            SpawnEnemy?.SyncWithLevel(level);
            achievementManager?.RecordLevel(level);

            if (level % 5 == 0)
            {
                pendingUpgradeMilestones.Enqueue(level);
            }
        }

        if (leveledUp)
        {
            PlayUISound(levelUpClip);
            TryOpenNextUpgradeCard();
        }

        RefreshExpUI();
    }

    private void TryOpenNextUpgradeCard()
    {
        if (pendingUpgradeMilestones.Count == 0 || upgradeCardPanel == null || upgradeCardPanel.IsOpen || skillManager == null)
        {
            return;
        }

        int milestone = pendingUpgradeMilestones.Dequeue();
        CloseSecondaryModals();
        List<SkillManager.UpgradeOption> options = skillManager.DrawThreeUpgradeOptions();
        if (options != null && options.Count > 0)
        {
            upgradeCardPanel.Show(milestone, options);
        }
    }

    public void OnUpgradeCardClosed()
    {
        if (pendingUpgradeMilestones.Count > 0)
        {
            TryOpenNextUpgradeCard();
        }
        else
        {
            RefreshTimeScale();
        }
    }

    public void RefreshExpUI()
    {
        if (slider_exp != null)
        {
            slider_exp.maxValue = Mathf.Max(1, expToNextLevel);
            slider_exp.value = Mathf.Clamp(currentExp, 0, expToNextLevel);
        }

        if (text_exp != null)
        {
            float pct = expToNextLevel > 0 ? (currentExp * 100f / expToNextLevel) : 0f;
            string waveMob = SpawnEnemy != null ? $"  |  Quái đợt: {SpawnEnemy.CurrentEnemyName}" : "";
            text_exp.text = $"CẤP {level}   •   EXP: {currentExp:n0} / {expToNextLevel:n0} ({pct:0.#}%){waveMob}";
        }
    }

    public void PlaySelectSound()
    {
        PlayUISound(selectClip);
    }

    public void PlayUISound(AudioClip clip)
    {
        if (uiAudioSource != null && clip != null)
        {
            uiAudioSource.PlayOneShot(clip, 0.8f);
        }
    }

    public int GetLevel()
    {
        return level;
    }

    public void TangDoi(float x)
    {
        doi -= x;
        if (doi < 0f) doi = 0f;
    }

    public void GiamDoi(float an)
    {
        doi += an;
        if (doi >= 1000f) doi = 1000f;
    }

    public void TangKhat(float x)
    {
        khat -= x;
        if (khat < 0f) khat = 0f;
    }

    public void GiamKhat(float uong)
    {
        khat += uong;
        if (khat >= 1000f) khat = 1000f;
    }

    public void HomeBtn()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene(0);
    }

    public void AgainBtn()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ResumeBtn()
    {
        if (exitUI != null) exitUI.SetActive(false);
        RefreshTimeScale();
    }

    public void ExitGame()
    {
        Time.timeScale = 1.0f;
        Application.Quit();
    }

    public void PlayerDead()
    {
        endGame = true;
        CloseSecondaryModals();

        if (totalScoreEarned > highscore)
        {
            highscore = totalScoreEarned;
            PlayerPrefs.SetFloat("highscore", highscore);
            if (text_title_deadboard != null) text_title_deadboard.text = "new highscore";
        }
        else
        {
            if (text_title_deadboard != null) text_title_deadboard.text = "your score";
        }

        if (text_score_deadboard != null) text_score_deadboard.text = totalScoreEarned.ToString("n0");
        if (deadBoard != null) deadBoard.SetActive(true);
        if (infoUI != null) infoUI.SetActive(false);
        if (scoreUI != null) scoreUI.SetActive(false);
    }
}
