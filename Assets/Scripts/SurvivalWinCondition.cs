using UnityEngine;

/// <summary>瓒呭钩鍧﹀叧鍗★細瀛樻椿鎸囧畾绉掓暟鍗宠儨鍒╋紙鍟嗗簵鏆傚仠鏃惰鏃朵細鍋滐級銆?/summary>
public class SurvivalWinCondition : MonoBehaviour
{
    [SerializeField] private float surviveSeconds = 60f;

    private float _elapsed;

    private void LateUpdate()
    {
        if (UIManager.instance == null)
            return;
        if (UIManager.instance.IsGameOver || UIManager.instance.IsVictory)
            return;

        _elapsed += Time.deltaTime;

        if (UIManager.instance.waveText != null)
        {
            float left = Mathf.Max(0f, surviveSeconds - _elapsed);
            UIManager.instance.waveText.text = $"Survive {Mathf.CeilToInt(left)}s / {Mathf.RoundToInt(surviveSeconds)}s";
        }

        if (_elapsed >= surviveSeconds)
            UIManager.instance.ShowVictory();
    }
}

