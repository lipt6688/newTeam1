using UnityEngine;
using TMPro;
using UnityEngine.Localization;

namespace Vampire
{
    public class GameOverDialog : DialogBox
    {
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI clearTimeText;
        [SerializeField] private TextMeshProUGUI coinsGained;
        [SerializeField] private TextMeshProUGUI enemiesRouted;
        [SerializeField] private TextMeshProUGUI damageDealt;
        [SerializeField] private TextMeshProUGUI damageTaken;
        [SerializeField] private GameObject background;
        [SerializeField] private LocalizedString levelPassedLocalization, levelLostLocalization;

        private void Awake()
        {
            EnsureClearTimeText();

            if (background != null)
                background.SetActive(false);

            gameObject.SetActive(false);
        }

        public void Open(bool levelPassed, StatsManager statsManager, string clearTime = null)
        {
            EnsureClearTimeText();
            statusText.text = levelPassed ? "Win!" : "Game Over";
            coinsGained.text = "+" + statsManager.CoinsGained;
            enemiesRouted.text = statsManager.MonstersKilled.ToString();
            damageDealt.text = statsManager.DamageDealt.ToString();
            damageTaken.text = statsManager.DamageTaken.ToString();
            if (clearTimeText != null)
            {
                clearTimeText.gameObject.SetActive(levelPassed);
                clearTimeText.text = levelPassed ? (string.IsNullOrEmpty(clearTime) ? "通关用时：0:00" : clearTime) : string.Empty;
            }

            bool uiManagerAlreadyHandlesBlackout = UIManager.instance != null && UIManager.instance.IsGameOver;
            if (background != null)
                background.SetActive(!uiManagerAlreadyHandlesBlackout);

            base.Open();
        }

        public override void Close()
        {
            base.Close();
            if (clearTimeText != null)
                clearTimeText.gameObject.SetActive(false);
            background.SetActive(false);
        }

        private void EnsureClearTimeText()
        {
            if (clearTimeText != null)
                return;

            if (statusText == null)
                return;

            GameObject go = new GameObject("ClearTimeText", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(statusText.transform.parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            RectTransform statusRt = statusText.rectTransform;
            rt.anchorMin = statusRt.anchorMin;
            rt.anchorMax = statusRt.anchorMax;
            rt.pivot = statusRt.pivot;
            rt.sizeDelta = statusRt.sizeDelta;
            rt.anchoredPosition = statusRt.anchoredPosition + new Vector2(0f, -52f);

            clearTimeText = go.GetComponent<TextMeshProUGUI>();
            clearTimeText.alignment = TextAlignmentOptions.Center;
            clearTimeText.fontSize = Mathf.Max(24f, statusText.fontSize * 0.48f);
            clearTimeText.color = new Color(1f, 0.95f, 0.8f, 1f);
            clearTimeText.text = string.Empty;
            clearTimeText.gameObject.SetActive(false);
        }
    }
}
