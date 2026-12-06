using UnityEngine;
using UnityEngine.UI;

/// <summary>Відображає рівні, ціни та обробляє кнопки панелі покращень.</summary>
public class UpgradeUIController : MonoBehaviour
{
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private ProgressionManager progression;
    [SerializeField] private Text walletText;
    [SerializeField] private Text moveSpeedLabel;
    [SerializeField] private Text jumpForceLabel;
    [SerializeField] private Text maxHealthLabel;
    [SerializeField] private Text passiveIncomeLabel;
    [SerializeField] private Button moveSpeedButton;
    [SerializeField] private Button jumpForceButton;
    [SerializeField] private Button maxHealthButton;
    [SerializeField] private Button passiveIncomeButton;

    private void Start()
    {
        if (upgradePanel != null)
            upgradePanel.SetActive(false);

        if (progression != null)
            progression.OnProgressChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (progression != null)
            progression.OnProgressChanged -= Refresh;
    }

    public void OpenPanel()
    {
        if (upgradePanel != null)
            upgradePanel.SetActive(true);
        Refresh();
    }

    public void ClosePanel()
    {
        if (upgradePanel != null)
            upgradePanel.SetActive(false);
    }

    public void BuyMoveSpeed() => Buy(progression != null ? progression.MoveSpeedUpgrade : null);
    public void BuyJumpForce() => Buy(progression != null ? progression.JumpForceUpgrade : null);
    public void BuyMaxHealth() => Buy(progression != null ? progression.MaxHealthUpgrade : null);
    public void BuyPassiveIncome() => Buy(progression != null ? progression.PassiveIncomeUpgrade : null);

    private void Buy(PassiveUpgradeData upgrade)
    {
        if (progression != null && upgrade != null)
            progression.TryPurchase(upgrade);
        Refresh();
    }

    public void Refresh()
    {
        if (progression == null)
            return;

        if (walletText != null)
            walletText.text = "Монети: " + progression.Coins + "     Рівень: " + progression.PlayerLevel;

        RefreshUpgrade(moveSpeedLabel, moveSpeedButton, progression.MoveSpeedUpgrade, "Швидкість");
        RefreshUpgrade(jumpForceLabel, jumpForceButton, progression.JumpForceUpgrade, "Сила стрибка");
        RefreshUpgrade(maxHealthLabel, maxHealthButton, progression.MaxHealthUpgrade, "Максимальне здоров'я");
        RefreshUpgrade(passiveIncomeLabel, passiveIncomeButton, progression.PassiveIncomeUpgrade, "Пасивний дохід");
    }

    private void RefreshUpgrade(Text label, Button button, PassiveUpgradeData upgrade, string fallbackName)
    {
        if (upgrade == null)
            return;

        int level = progression.GetLevel(upgrade);
        bool maxed = level >= upgrade.maxLevel;
        int cost = progression.GetNextUpgradeCost(upgrade);
        string valueText = upgrade.upgradeType == PassiveUpgradeType.PassiveIncome
            ? "+" + Mathf.RoundToInt(upgrade.valuePerLevel) + " мон./хв за рівень"
            : "+" + upgrade.valuePerLevel.ToString("0.##") + " за рівень";

        if (label != null)
        {
            label.text = fallbackName + "  Lv. " + level + "/" + upgrade.maxLevel +
                         "\n" + valueText + (maxed ? "\nМАКСИМУМ" : "\nЦіна: " + cost + " монет");
        }

        if (button != null)
            button.interactable = !maxed && progression.Coins >= cost;
    }
}
