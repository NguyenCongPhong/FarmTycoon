using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public enum PlantState
{
    Box,        // Hộp quà chưa mở
    Unlocking,  // Đang countdown xây dựng
    Ready,      // Cây đã mọc
    Harvesting
}

[RequireComponent(typeof(Collider))]
public class Plant : MonoBehaviour, IInteractable
{
    [Header("Visual References")]
    [SerializeField] private GameObject boxVisual;
    [SerializeField] private GameObject treeVisual;
    [SerializeField] private Animation boxAnimation;

    [Header("Fruit Spawn Points")]
    [SerializeField] private Transform[] fruitSpawnPoints;

    [Header("Build Popup")]
    [SerializeField] private BuildPopupUI buildPopup;

    [Header("Countdown UI")]
    [SerializeField] private ProgressBarUI countdownBar;   // Thanh tiến trình trên hộp

    [Header("Worker Stand Point")]
    [Tooltip("Điểm Worker di chuyển tới để thu hoạch — đặt cách gốc cây 1 khoảng để né collider")]
    [SerializeField] private Transform harvestStandPoint;

    [Header("Data")]
    public PlantData data;

    [Header("Current Status")]
    public PlantState currentState = PlantState.Box;
    public int currentLevel = 1;
    public int currentStock = 0;

    private float timer = 0f;
    private List<GameObject> activeFruits = new List<GameObject>();

    private GameObject vfxUpgrade;

    public Vector3 HarvestStandPoint =>
       harvestStandPoint != null ? harvestStandPoint.position : transform.position;

    private void Awake()
    {
        InitializePlant();
    }

    private void InitializePlant()
    {
        if (boxVisual) boxVisual.SetActive(true);
        if (treeVisual) treeVisual.SetActive(false);
        if (countdownBar) countdownBar.gameObject.SetActive(false);
        if (buildPopup) buildPopup.gameObject.SetActive(false);

        currentState = PlantState.Box;
        boxAnimation.Play("BoxIdle");
    }

    public void OnInteract()
    {
        if (currentState == PlantState.Box)
        {
            // Hiển thị Popup Unlock
            //UIManager.Instance.ShowBuildPopup(this);
            buildPopup.Show(this);
        }
        else if (currentState == PlantState.Ready)
        {
            //PlantManager.Instance.SelectPlant(this);
        }
    }

    // Gọi từ UI Popup khi người chơi nhấn "Xây dựng"
    public bool TryStartBuilding()
    {
        if (currentState != PlantState.Box) return false;
        //if (!EconomyManager.Instance.HasEnoughCoins(data.baseBuildCost))
        //{
        //    UIManager.Instance.ShowNotification("Không đủ tiền!", Color.red);
        //    return false;
        //}

        //EconomyManager.Instance.SpendCoins(data.baseBuildCost);
        boxAnimation.Play("BoxOpen");
        StartUnlockCountdown();
        return true;
    }

    private void StartUnlockCountdown()
    {
        currentState = PlantState.Unlocking;
        if (boxVisual) boxVisual.SetActive(true);
        if (treeVisual) treeVisual.SetActive(false);

        timer = data.buildCountdownTime;

        if (countdownBar)
        {
            countdownBar.gameObject.SetActive(true);
            countdownBar.StartProgress(timer);
        }

        //UIManager.Instance?.ShowFloatingText(transform.position, "Đang trồng...", Color.cyan);
    }

    private void Update()
    {
        if (currentState == PlantState.Unlocking)
        {
            timer -= Time.deltaTime;

            //if (countdownBar)
            //    countdownBar.UpdateProgress(timer);

            if (timer <= 0f)
            {
                CompleteBuilding();
            }
        }
    }

    private void CompleteBuilding()
    {
        currentState = PlantState.Ready;

        if (countdownBar) countdownBar.gameObject.SetActive(false);

        PlantManager.Instance?.NotifyPlantReady(this);

        if (vfxUpgrade != null)
        {
            //liveStockHomeController.vfxPool.ReturnToPool(vfxUpgrade);
            //vfxUpgrade = null;
        }

        if (boxVisual) boxVisual.SetActive(false);
        if (treeVisual) treeVisual.SetActive(true);

        //FindFruitSpawnPoints();
        SpawnFruits();

        //UIManager.Instance?.ShowFloatingText(transform.position + Vector3.up, "Cây đã mọc!", Color.green);
    }

    private void FindFruitSpawnPoints()
    {
        if (treeVisual == null) return;

        var spawnTransforms = treeVisual.GetComponentsInChildren<Transform>(true);
        List<Transform> foundPoints = new List<Transform>();

        foreach (var t in spawnTransforms)
        {
            if (t.CompareTag("FruitSpawnPoint"))
                foundPoints.Add(t);
        }

        fruitSpawnPoints = foundPoints.ToArray();

        if (fruitSpawnPoints.Length == 0)
        {
            fruitSpawnPoints = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                fruitSpawnPoints[i] = treeVisual.transform.Find($"FruitSpawnPoint_{i}");
            }
        }
    }

    private void SpawnFruits()
    {
        if (fruitSpawnPoints == null || fruitSpawnPoints.Length == 0) return;

        currentStock = data.fruitsPerHarvest;
        activeFruits.Clear();

        for (int i = 0; i < fruitSpawnPoints.Length && i < currentStock; i++)
        {
            if (fruitSpawnPoints[i] != null && data.fruitPrefab != null)
            {
                GameObject fruit = Instantiate(data.fruitPrefab, fruitSpawnPoints[i].position, fruitSpawnPoints[i].rotation, fruitSpawnPoints[i]);
                activeFruits.Add(fruit);
            }
        }
    }

    public bool Harvest(Worker worker)
    {
        if (currentState != PlantState.Ready || currentStock <= 0) return false;

        currentState = PlantState.Harvesting;
        int harvested = currentStock;
        currentStock = 0;

        foreach (var fruit in activeFruits) if (fruit) Destroy(fruit);
        activeFruits.Clear();

        // Giá bán được "đóng băng" ngay tại thời điểm thu hoạch này,
        // không bị ảnh hưởng nếu cấp độ/buff thay đổi trong lúc Worker đang mang hàng đi giao.
        float profitPerFruit = data.baseProfit * GetProfitMultiplier();
        float totalValue = harvested * profitPerFruit;

        worker.SetCarriedGoods(harvested, totalValue);

        //UIManager.Instance?.ShowFloatingText(transform.position + Vector3.up * 2f, $"+{totalValue}", Color.yellow);

        Invoke(nameof(ResetToReady), 0.6f);
        return true;
    }

    private void ResetToReady()
    {
        currentState = PlantState.Ready;
        SpawnFruits();
    }

    private float GetProfitMultiplier()
    {
        float mul = 1f;
        if (currentLevel - 1 < data.levels.Count)
            mul *= data.levels[currentLevel - 1].profitMultiplier;

        //mul *= PlantManager.Instance.GetGlobalProfitMultiplier();
        return mul;
    }

    public bool IsReadyToHarvest() => currentState == PlantState.Ready && currentStock > 0;
}