using System.Collections.Generic;
using UnityEngine;

public class PlantManager : Singleton<PlantManager>
{
    [Header("Plot Settings")]
    [SerializeField] private Transform[] plotPositions;     // Các vị trí plot trong scene

    [Header("Plant Settings")]
    [SerializeField] private Plant plantPrefab;             // Prefab của Plant (đã có Box + Tree + Animator)
    [SerializeField] private PlantData[] plantDatas;        // Danh sách data cây có thể trồng

    private List<Plant> allPlants = new List<Plant>();
    private float globalProfitMultiplier = 1f;

    // source -> multiplier bonus (cộng dồn dạng % hoặc tuyệt đối, tuỳ thiết kế)
    private readonly Dictionary<string, float> globalProfitModifiers = new Dictionary<string, float>();
    // riêng cho từng Plant cụ thể: plantIndex -> (source -> bonus)
    private readonly Dictionary<int, Dictionary<string, float>> perPlantModifiers = new Dictionary<int, Dictionary<string, float>>();

    private readonly Queue<Plant> pendingPlants = new Queue<Plant>(); // chờ worker rảnh

    private void Start()
    {
        InitializePlots();
    }

    private void InitializePlots()
    {
        for (int i = 0; i < plotPositions.Length; i++)
        {
            Transform plotPos = plotPositions[i];

            // Nếu plot chưa có Plant con
            if (plotPos.childCount == 0)
            {
                // Instantiate Plant Prefab
                Plant newPlant = Instantiate(plantPrefab, plotPos.position, plotPos.rotation, plotPos);

                // Gán PlantData (có thể gán theo thứ tự hoặc random)
                if (plantDatas != null && plantDatas.Length > 0)
                {
                    int dataIndex = i % plantDatas.Length; // Lặp lại data nếu nhiều plot
                    newPlant.data = plantDatas[dataIndex];
                }
                else
                {
                    Debug.LogWarning("Chưa gán PlantData nào cho PlantManager!");
                }

                allPlants.Add(newPlant);
                RegisterPlant(newPlant);
            }
        }
    }

    public void RegisterPlant(Plant plant)
    {
        if (!allPlants.Contains(plant))
            allPlants.Add(plant);
    }

    public void SelectPlant(Plant plant)
    {
        // TODO: Mở UI Upgrade / Info
        // UIManager.Instance.ShowUpgradePanel(plant);
        Debug.Log($"Selected Plant: {plant.name}");
    }

    public float GetGlobalProfitMultiplier() => globalProfitMultiplier;

    public void AddGlobalMultiplier(float value)
    {
        globalProfitMultiplier *= value;
        Debug.Log($"Global Profit Multiplier increased to: x{globalProfitMultiplier}");
    }

    // Gọi khi cây hoàn thành mọc (được gọi từ Plant.cs)
    public void OnPlantReady(Plant plant)
    {
        //WorkerManager.Instance.SpawnWorkerForPlant(plant);
    }

    // Helper methods
    public List<Plant> GetAllPlants() => allPlants;

    public Plant GetPlantAtIndex(int index)
    {
        if (index >= 0 && index < allPlants.Count)
            return allPlants[index];
        return null;
    }

    public void NotifyPlantReady(Plant plant)
    {
        Worker idleWorker = WorkerManager.Instance?.GetWorker();
        if (idleWorker != null)
        {
            idleWorker.AssignHarvestTask(plant);
        }
        else
        {
            pendingPlants.Enqueue(plant);
        }
    }

    public Plant DequeuePendingPlant()
    {
        while (pendingPlants.Count > 0)
        {
            var plant = pendingPlants.Dequeue();
            if (plant != null && plant.IsReadyToHarvest())
                return plant;
        }
        return null;
    }

    public void AddGlobalProfitModifier(string source, float bonusMultiplier)
    {
        globalProfitModifiers[source] = bonusMultiplier;
    }

    public void RemoveGlobalProfitModifier(string source)
    {
        globalProfitModifiers.Remove(source);
    }

    /// <summary>Buff lợi nhuận cho 1 cây cụ thể theo index trong allPlants (ví dụ: x2 lợi nhuận Cây số 1)</summary>
    public void AddPlantProfitModifier(int plantIndex, string source, float bonusMultiplier)
    {
        if (!perPlantModifiers.TryGetValue(plantIndex, out var dict))
        {
            dict = new Dictionary<string, float>();
            perPlantModifiers[plantIndex] = dict;
        }
        dict[source] = bonusMultiplier;
    }

    /// <summary>Trả về hệ số lợi nhuận tổng hợp (global + riêng) áp dụng cho 1 Plant</summary>
    public float GetGlobalProfitMultiplier(Plant plant)
    {
        float mul = 1f;
        foreach (var bonus in globalProfitModifiers.Values)
            mul *= (1f + bonus);

        int index = allPlants.IndexOf(plant);
        if (index >= 0 && perPlantModifiers.TryGetValue(index, out var dict))
        {
            foreach (var bonus in dict.Values)
                mul *= (1f + bonus);
        }
        return mul;
    }

    public IReadOnlyList<Plant> AllPlants => allPlants;
}