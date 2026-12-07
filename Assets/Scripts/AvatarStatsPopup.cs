using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AvatarStatsPopup : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private GameObject statsPanel;
    [SerializeField] private TextMeshProUGUI statsBodyText;
    [SerializeField] private TextMeshProUGUI skillsBodyText;
    [SerializeField] private Button closeButton;

    public bool IsOpen => statsPanel != null && statsPanel.activeSelf;

    public void Configure(GameObject panel, TextMeshProUGUI bodyText, TextMeshProUGUI skillsText, Button closeBtn)
    {
        statsPanel = panel;
        statsBodyText = bodyText;
        skillsBodyText = skillsText;
        closeButton = closeBtn;

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Close);
        }
    }

    private void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Close);
        }

        if (statsPanel != null)
        {
            statsPanel.SetActive(false);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            Toggle();
        }
    }

    public void Toggle()
    {
        if (statsPanel == null) return;

        bool nextState = !statsPanel.activeSelf;
        statsPanel.SetActive(nextState);

        if (nextState)
        {
            RefreshStatsText();
            GameManager.gm?.PlaySelectSound();
        }

        GameManager.gm?.RefreshTimeScale();
    }

    public void Close()
    {
        if (statsPanel == null) return;
        statsPanel.SetActive(false);
        GameManager.gm?.RefreshTimeScale();
    }

    private void Update()
    {
        if (IsOpen)
        {
            RefreshStatsText();
        }
    }

    public void RefreshStatsText()
    {
        if (GameManager.gm == null || GameManager.gm.player == null) return;

        GameManager gm = GameManager.gm;
        PlayerController p = gm.player;

        if (statsBodyText != null)
        {
            int mins = Mathf.FloorToInt(gm.survivalTime / 60f);
            int secs = Mathf.FloorToInt(gm.survivalTime % 60f);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"<b>Cấp độ:</b> {gm.GetLevel()}   (EXP: {gm.CurrentExp}/{gm.ExpToNextLevel})");
            sb.AppendLine($"<b>Máu:</b> {p.health:0}/{p.maxHealth:0}");
            sb.AppendLine($"<b>Đói / Khát:</b> {gm.CurrentHunger:0}/1,000  |  {gm.CurrentThirst:0}/1,000");
            sb.AppendLine($"<b>Sát thương:</b> {p.atkDmg:0.#}");
            sb.AppendLine($"<b>Giáp:</b> {p.defense:0.#}  (Giảm {(1f - 100f / (100f + p.defense * 8f)) * 100f:0.#}% sát thương)");
            sb.AppendLine($"<b>Tốc độ chạy:</b> {p.speedMove:0.##}");
            sb.AppendLine($"<b>Chí mạng:</b> {p.critChance * 100f:0.#}%  (x{p.critMultiplier:0.#})");
            sb.AppendLine($"<b>Giảm hồi chiêu:</b> {p.cooldownReduction * 100f:0.#}%");
            sb.AppendLine($"<b>Tiêu hao sinh tồn:</b> {p.survivalDrainMultiplier * 100f:0.#}%");
            sb.AppendLine($"<b>Điểm hiện có:</b> {gm.CurrentScore:n0}");
            sb.AppendLine($"<b>Quái đã diệt:</b> {gm.totalKills:n0}   |   <b>Thời gian:</b> {mins:00}:{secs:00}");
            statsBodyText.text = sb.ToString();
        }

        if (skillsBodyText != null)
        {
            SkillManager sm = gm.skillManager;
            if (sm == null || sm.LearnedSkills.Count == 0)
            {
                skillsBodyText.text = "Chưa học kỹ năng nào.\n(Đạt mốc cấp 5, 10, 15... để chọn thẻ kỹ năng!)";
            }
            else
            {
                StringBuilder sb = new StringBuilder();
                foreach (SkillManager.SkillRuntime s in sm.LearnedSkills)
                {
                    float cd = sm.GetEffectiveCooldown(s);
                    sb.AppendLine($"• <b>{s.displayName}</b> (Lv.{s.level}/{s.maxLevel}) - Hồi: {cd:0.#}s");
                }
                skillsBodyText.text = sb.ToString();
            }
        }
    }
}
