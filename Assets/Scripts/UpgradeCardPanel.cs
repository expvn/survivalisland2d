using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeCardPanel : MonoBehaviour
{
    [System.Serializable]
    public class CardSlot
    {
        public Button button;
        public Image iconImage;
        public Image borderImage;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI subtitleText;
        public TextMeshProUGUI descriptionText;
    }

    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI headerText;
    [SerializeField] private List<CardSlot> cards = new List<CardSlot>();

    private List<SkillManager.UpgradeOption> currentOptions = new List<SkillManager.UpgradeOption>();

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    public void Configure(GameObject root, TextMeshProUGUI header, List<CardSlot> cardSlots)
    {
        panelRoot = root;
        headerText = header;
        cards = cardSlots;
    }

    public void Show(int milestoneLevel, List<SkillManager.UpgradeOption> options)
    {
        if (panelRoot == null || options == null || options.Count == 0) return;

        currentOptions = options;
        if (headerText != null)
        {
            headerText.text = $"ĐẠT CẤP {milestoneLevel}! CHỌN 1 NÂNG CẤP";
        }

        for (int i = 0; i < cards.Count; i++)
        {
            CardSlot slot = cards[i];
            if (slot == null || slot.button == null) continue;

            if (i < options.Count)
            {
                SkillManager.UpgradeOption opt = options[i];
                slot.button.gameObject.SetActive(true);

                if (slot.titleText != null) slot.titleText.text = opt.title;
                if (slot.subtitleText != null)
                {
                    slot.subtitleText.text = opt.subtitle;
                    slot.subtitleText.color = opt.accentColor;
                }
                if (slot.descriptionText != null) slot.descriptionText.text = opt.description;
                if (slot.iconImage != null) slot.iconImage.sprite = opt.icon;
                if (slot.borderImage != null) slot.borderImage.color = opt.accentColor;

                int capturedIndex = i;
                slot.button.onClick.RemoveAllListeners();
                slot.button.onClick.AddListener(() => OnCardSelected(capturedIndex));
            }
            else
            {
                slot.button.gameObject.SetActive(false);
            }
        }

        panelRoot.SetActive(true);
        GameManager.gm?.RefreshTimeScale();
    }

    private void OnCardSelected(int index)
    {
        if (index < 0 || index >= currentOptions.Count) return;

        SkillManager.UpgradeOption chosen = currentOptions[index];
        panelRoot.SetActive(false);

        if (GameManager.gm != null)
        {
            GameManager.gm.PlaySelectSound();
            if (GameManager.gm.skillManager != null)
            {
                GameManager.gm.skillManager.ApplyUpgradeOption(chosen);
            }
            GameManager.gm.OnUpgradeCardClosed();
        }
    }
}
