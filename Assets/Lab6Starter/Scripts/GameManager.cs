using UnityEngine;
using UnityEngine.UI;

/// <summary>Відображає монети та рівень персонажа; валюта зберігається ProgressionManager.</summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private Text scoreText;
    [SerializeField] private Text levelText;
    [SerializeField] private ProgressionManager progression;

    private int fallbackScore;

    private void Start()
    {
        if (progression == null)
            progression = FindObjectOfType<ProgressionManager>();

        if (progression != null)
            progression.OnProgressChanged += UpdateScoreLabel;

        UpdateScoreLabel();
    }

    private void OnDestroy()
    {
        if (progression != null)
            progression.OnProgressChanged -= UpdateScoreLabel;
    }

    public void AddPoints(int amount)
    {
        if (progression != null)
            progression.AddCoins(amount);
        else
            fallbackScore += Mathf.Max(0, amount);

        UpdateScoreLabel();
    }

    public void RefreshScore()
    {
        UpdateScoreLabel();
    }

    private void UpdateScoreLabel()
    {
        int coins = progression != null ? progression.Coins : fallbackScore;
        if (scoreText != null)
            scoreText.text = "Монети: " + coins;

        if (levelText != null && progression != null)
            levelText.text = "Рівень: " + progression.PlayerLevel;
    }
}
