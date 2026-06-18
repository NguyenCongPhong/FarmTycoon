using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ProgressBarUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Slider progressSlider;
    [SerializeField] private TextMeshProUGUI timeText;

    private float maxDuration;
    private float elapsedTime;
    private bool isRunning = false;

    private void Update()
    {
        if (!isRunning) return;

        elapsedTime += Time.deltaTime;

        // Cập nhật Slider (giảm dần từ 1 → 0)
        float progress = Mathf.Clamp01(elapsedTime / maxDuration);
        if (progressSlider != null)
        {
            progressSlider.value = 1f - progress;     // Giảm dần
        }

        // Cập nhật Text (tăng dần thời gian đã trôi qua)
        if (timeText != null)
        {
            timeText.text = $"{elapsedTime:F1}s";
        }

        // Hoàn thành countdown
        if (elapsedTime >= maxDuration)
        {
            CompleteProgress();
        }
    }

    /// <summary>
    /// Bắt đầu countdown
    /// </summary>
    public void StartProgress(float duration)
    {
        maxDuration = duration;
        elapsedTime = 0f;
        isRunning = true;
        gameObject.SetActive(true);

        // Reset giá trị ban đầu
        if (progressSlider != null)
        {
            progressSlider.value = 1f;           // Bắt đầu đầy
            progressSlider.maxValue = 1f;
            progressSlider.minValue = 0f;
        }

        if (timeText != null)
        {
            timeText.text = "0.0s";
        }
    }

    private void CompleteProgress()
    {
        isRunning = false;

        if (progressSlider != null)
            progressSlider.value = 0f;           // Hết thanh

        if (timeText != null)
            timeText.text = $"{maxDuration:F1}s";

        // Optional: Tắt sau khi hoàn thành
        // Invoke(nameof(ResetBar), 0.5f);
    }

    /// <summary>
    /// Dừng countdown
    /// </summary>
    public void StopProgress()
    {
        isRunning = false;
    }

    /// <summary>
    /// Reset hoàn toàn
    /// </summary>
    public void ResetBar()
    {
        isRunning = false;
        elapsedTime = 0f;

        if (progressSlider != null)
            progressSlider.value = 1f;

        if (timeText != null)
            timeText.text = "0.0s";

        gameObject.SetActive(false);
    }
}