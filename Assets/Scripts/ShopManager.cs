using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    public enum ShopItemId
    {
        SmallHealth,
        FullHealth,
        Water,
        Meat,
        SurvivalCombo,
        WeaponUpgrade,
        ArmorUpgrade,
        SpeedUpgrade
    }

    [System.Serializable]
    public class ShopRowUI
    {
        public ShopItemId id;
        public Button buyButton;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI descText;
        public TextMeshProUGUI priceText;
        public Image iconImage;
    }

    [SerializeField] private GameObject shopPanel;
    [SerializeField] private Button openShopButton;
    [SerializeField] private Button closeShopButton;
    [SerializeField] private TextMeshProUGUI scoreValueText;
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private List<ShopRowUI> rows = new List<ShopRowUI>();

    private int weaponBuyCount;
    private int armorBuyCount;
    private int speedBuyCount;

    public bool IsOpen => shopPanel != null && shopPanel.activeSelf;

    public void Configure(
        GameObject panel,
        Button openBtn,
        Button closeBtn,
        TextMeshProUGUI scoreTxt,
        TextMeshProUGUI feedbackTxt,
        List<ShopRowUI> shopRows)
    {
        shopPanel = panel;
        openShopButton = openBtn;
        closeShopButton = closeBtn;
        scoreValueText = scoreTxt;
        feedbackText = feedbackTxt;
        rows = shopRows;
        BindButtons();
    }

    private void Start()
    {
        BindButtons();
        if (shopPanel != null) shopPanel.SetActive(false);
        if (feedbackText != null) feedbackText.text = "";
    }

    private void BindButtons()
    {
        if (openShopButton != null)
        {
            openShopButton.onClick.RemoveAllListeners();
            openShopButton.onClick.AddListener(ToggleShop);
        }

        if (closeShopButton != null)
        {
            closeShopButton.onClick.RemoveAllListeners();
            closeShopButton.onClick.AddListener(CloseShop);
        }

        if (rows != null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                ShopRowUI row = rows[i];
                if (row == null || row.buyButton == null) continue;
                ShopItemId capturedId = row.id;
                row.buyButton.onClick.RemoveAllListeners();
                row.buyButton.onClick.AddListener(() => BuyItem(capturedId));
            }
        }
    }

    public void ToggleShop()
    {
        if (shopPanel == null) return;
        bool open = !shopPanel.activeSelf;
        if (open)
        {
            GameManager.gm?.CloseSecondaryModals(exceptShop: true);
            shopPanel.SetActive(true);
            if (feedbackText != null) feedbackText.text = "";
            RefreshUI();
            GameManager.gm?.PlaySelectSound();
        }
        else
        {
            shopPanel.SetActive(false);
        }
        GameManager.gm?.RefreshTimeScale();
    }

    public void CloseShop()
    {
        if (shopPanel == null) return;
        shopPanel.SetActive(false);
        GameManager.gm?.RefreshTimeScale();
    }

    public int GetPrice(ShopItemId id)
    {
        switch (id)
        {
            case ShopItemId.SmallHealth: return 50;
            case ShopItemId.FullHealth: return 140;
            case ShopItemId.Water: return 40;
            case ShopItemId.Meat: return 45;
            case ShopItemId.SurvivalCombo: return 110;
            case ShopItemId.WeaponUpgrade: return 160 + weaponBuyCount * 45;
            case ShopItemId.ArmorUpgrade: return 150 + armorBuyCount * 45;
            case ShopItemId.SpeedUpgrade: return 180 + speedBuyCount * 60;
            default: return 100;
        }
    }

    public void BuyItem(ShopItemId id)
    {
        if (GameManager.gm == null || GameManager.gm.player == null) return;

        GameManager gm = GameManager.gm;
        PlayerController p = gm.player;

        if (id == ShopItemId.SpeedUpgrade && p.speedMove >= 6.5f)
        {
            SetFeedback("Tốc độ đã đạt tối đa!", new Color(1f, 0.7f, 0.3f));
            return;
        }

        int price = GetPrice(id);
        if (!gm.SpendScore(price))
        {
            SetFeedback($"Không đủ điểm! Cần {price:n0} điểm.", new Color(1f, 0.45f, 0.45f));
            return;
        }

        string purchasedLabel = "";
        switch (id)
        {
            case ShopItemId.SmallHealth:
                float smallHeal = Mathf.Max(45f, p.maxHealth * 0.30f);
                p.Heal(smallHeal);
                purchasedLabel = $"Đã mua Bình Máu (+{smallHeal:0} HP)!";
                break;

            case ShopItemId.FullHealth:
                p.Heal(p.maxHealth);
                purchasedLabel = "Đã mua Đại Dược Hoàn (Hồi đầy HP)!";
                break;

            case ShopItemId.Water:
                gm.GiamKhat(260f);
                purchasedLabel = "Đã mua Nước Tinh Khiết (+260 Khát)!";
                break;

            case ShopItemId.Meat:
                gm.GiamDoi(260f);
                purchasedLabel = "Đã mua Thịt Nướng (+260 Đói)!";
                break;

            case ShopItemId.SurvivalCombo:
                gm.GiamDoi(350f);
                gm.GiamKhat(350f);
                p.Heal(p.maxHealth * 0.30f);
                purchasedLabel = "Đã mua Combo Sinh Tồn!";
                break;

            case ShopItemId.WeaponUpgrade:
                weaponBuyCount++;
                p.atkDmg += 2f;
                purchasedLabel = $"Đã mua Đá Mài Kiếm (Sát thương: {p.atkDmg:0.#})!";
                break;

            case ShopItemId.ArmorUpgrade:
                armorBuyCount++;
                p.defense += 1.5f;
                p.AddMaxHealth(25f, true);
                purchasedLabel = $"Đã mua Giáp Da (MaxHP: {p.maxHealth:0}, Giáp: {p.defense:0.#})!";
                break;

            case ShopItemId.SpeedUpgrade:
                speedBuyCount++;
                p.speedMove = Mathf.Min(6.5f, p.speedMove + 0.25f);
                purchasedLabel = $"Đã mua Giày Gió (Tốc độ: {p.speedMove:0.##})!";
                break;
        }

        gm.PlaySelectSound();
        SetFeedback(purchasedLabel, new Color(0.45f, 1f, 0.55f));
        RefreshUI();
    }

    private void SetFeedback(string msg, Color color)
    {
        if (feedbackText == null) return;
        feedbackText.text = msg;
        feedbackText.color = color;
    }

    public void RefreshUI()
    {
        if (GameManager.gm == null) return;
        int currentScore = GameManager.gm.CurrentScore;

        if (scoreValueText != null)
        {
            scoreValueText.text = $"Điểm hiện có: {currentScore:n0}";
        }

        if (rows == null) return;
        for (int i = 0; i < rows.Count; i++)
        {
            ShopRowUI row = rows[i];
            if (row == null) continue;

            int price = GetPrice(row.id);
            bool maxed = row.id == ShopItemId.SpeedUpgrade && GameManager.gm.player != null && GameManager.gm.player.speedMove >= 6.5f;
            if (row.priceText != null)
            {
                row.priceText.text = maxed ? "TỐI ĐA" : $"{price:n0} đ";
                row.priceText.color = (!maxed && currentScore >= price)
                    ? new Color(1f, 0.9f, 0.35f)
                    : new Color(1f, 0.45f, 0.45f);
            }
            if (row.buyButton != null)
            {
                row.buyButton.interactable = !maxed && currentScore >= price;
            }
        }
    }
}
