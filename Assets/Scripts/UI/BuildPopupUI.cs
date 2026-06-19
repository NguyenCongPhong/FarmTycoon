using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BuildPopupUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button buildButton;
    [SerializeField] private Button closeButton;

    [Header("Animation Show")]
    [SerializeField] private RectTransform popup;
    [SerializeField] private CanvasGroup canvasGroup;

    private Plant currentPlant;

    private void Awake()
    {
        buildButton.onClick.AddListener(OnBuildClicked);
        closeButton.onClick.AddListener(Close);
    }

    public void Show(Plant plant)
    {
        currentPlant = plant;
        gameObject.SetActive(true);

        titleText.text = plant.data.plantName;
        costText.text = $"{plant.data.baseBuildCost:N0}";
        iconImage.sprite = plant.data.icon;

        closeButton.gameObject.SetActive(false);

        StopAllCoroutines();
        StartCoroutine(ShowRoutine());
        // Kiểm tra đủ tiền
        //buildButton.interactable = EconomyManager.Instance.HasEnoughCoins(plant.data.baseBuildCost);
    }

    private void OnBuildClicked()
    {
        if (currentPlant.TryStartBuilding())
        {
            Close();
        }
    }

    public void Close()
    {
        gameObject.SetActive(false);
        currentPlant = null;
    }

    IEnumerator ShowRoutine()
    {
        float duration = 0.25f;
        float t = 0;

        popup.localScale = Vector3.one * 0.1f;
        canvasGroup.alpha = 0;

        while (t < duration)
        {
            t += Time.deltaTime;

            float p = t / duration;

            popup.localScale = Vector3.Lerp(
                Vector3.one * 0.1f,
                Vector3.one,
                p
            );

            canvasGroup.alpha = p;

            yield return null;
        }

        popup.localScale = Vector3.one;
        canvasGroup.alpha = 1;
    }
}