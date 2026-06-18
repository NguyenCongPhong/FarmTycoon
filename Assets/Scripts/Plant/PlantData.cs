using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "FarmTycoon/Plant Data")]
public class PlantData : ScriptableObject
{
    [Header("Basic Info")]
    public string plantName = "Tomato Plant";
    public int baseBuildCost = 1000;
    public Sprite icon;
    public string unlockTitle = "Unlock Construction";

    [Header("Growth & Harvest")]
    public float buildCountdownTime = 5f;           // Thời gian đếm ngược khi build
    public float baseHarvestTime = 8f;              // Thời gian thu hoạch 1 lần
    public int baseProfit = 200;

    [Header("Visuals")]
    public GameObject boxPrefab;                    // Prefab hộp quà ban đầu
    public GameObject treePrefab;                   // Prefab cây sau khi mọc

    [Header("Fruit Settings")]
    public GameObject fruitPrefab;
    public int fruitsPerHarvest = 3;                // Số quả sinh ra mỗi lần thu hoạch

    [Header("Upgrade")]
    public List<PlantLevel> levels = new List<PlantLevel>();
}

[System.Serializable]
public class PlantLevel
{
    public int level = 1;
    public float profitMultiplier = 1f;
    public float harvestTimeReduction = 0f;         // Giảm % thời gian thu hoạch
    public float buildSpeedMultiplier = 1f;
    public GameObject treeVisualOverride;           // Nếu muốn thay model theo level
}