using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Worker (dân làng):
///   0. Spawn tại WorkerManager.WorkerStartPosition -> di chuyển vào originPoint (vị trí Idle trên bục)
///   1. Idle tại điểm gốc (origin) trên bục
///   2. Nhận task từ PlantManager khi có Plant sẵn sàng thu hoạch
///   3. Di chuyển tới Plant bằng NavMesh -> Harvest (đứng yên animation)
///   4. Sau khi thu hoạch xong: tìm Customer đang chờ -> di chuyển tới quầy
///   5. Giao hàng cho Customer -> nhận tiền -> quay về vị trí gốc -> Idle
/// </summary>
public class Worker : Character
{
    [Header("Worker Specific")]
    public float harvestTime = 2f;
    public int carryCapacity = 10;

    [Header("Carry Visual")]
    //[SerializeField] private Transform carryVisualRoot;     // điểm gắn quả trên đầu worker
    //[SerializeField] private GameObject carryFruitPrefab;    // model quả hiện khi đang mang hàng
    [SerializeField] private List<Transform> carryFruitPositions; // các vị trí spawn quả trên worker (nếu muốn spawn nhiều quả)

    [Header("Origin")]
    [SerializeField] private Transform originPoint;          // vị trí gốc trên bục, quay về sau khi giao hàng

    private Plant currentPlantTarget;
    private Customer currentCustomerTarget;
    private int currentCarryingAmount = 0;
    private float currentCarryingValue = 0f;       // tổng giá trị (tiền) đang mang theo
    private float actionTimer = 0f;
    private GameObject carryVisualInstance;
    private bool isSpawning = false;
    private List<GameObject> carriedFruits = new List<GameObject>();// true trong lúc đang đi từ điểm spawn vào originPoint

    protected override void Awake()
    {
        base.Awake();
        if (originPoint == null)
        {
            // Nếu không gán, lấy vị trí spawn ban đầu làm gốc
            var go = new GameObject($"{name}_Origin");
            go.transform.position = transform.position;
            go.transform.rotation = transform.rotation;
            originPoint = go.transform;
        }
    }

    protected override void HandleState()
    {
        switch (currentState)
        {
            case CharacterState.Moving:
                if (HasArrived())
                {
                    OnArrivedAtDestination();
                }
                break;

            case CharacterState.Working:
                HandleHarvesting();
                break;

            case CharacterState.Delivering:
                //HandleDelivering();
                break;

            case CharacterState.Idle:
                // Chờ task mới từ PlantManager / WorkerManager
                break;
        }
    }

    private bool HasArrived()
    {
        if (!agent.isOnNavMesh) return false;
        if (agent.pathPending) return false;
        return agent.remainingDistance <= agent.stoppingDistance + 0.2f
               && agent.velocity.sqrMagnitude < 0.01f;
    }

    private void OnArrivedAtDestination()
    {
        if (isSpawning)
        {
            // Vừa đi từ điểm spawn vào tới originPoint -> sẵn sàng nhận task
            isSpawning = false;
            currentState = CharacterState.Idle;
            WorkerManager.Instance?.NotifyWorkerIdle(this);
            return;
        }

        if (currentPlantTarget != null)
        {
            currentState = CharacterState.Working;
            float harvestSpeedMul = GetStatMultiplier(StatType.HarvestSpeed);
            actionTimer = harvestTime / Mathf.Max(0.01f, harvestSpeedMul);

            //if (animator != null) animator.SetBool("IsHarvesting", true);
        }
        else if (currentCustomerTarget != null)
        {
            currentState = CharacterState.Delivering;
            StartCoroutine(TransferFruitsToCustomer());
        }
        else
        {
            // Đã về tới điểm gốc -> Idle, sẵn sàng nhận task mới
            currentState = CharacterState.Idle;
            WorkerManager.Instance?.NotifyWorkerIdle(this);
        }
    }

    // ───────────────────────── Harvesting ─────────────────────────
    private void HandleHarvesting()
    {
        actionTimer -= Time.deltaTime;
        if (actionTimer <= 0f)
        {
            if (currentPlantTarget != null)
            {
                List<GameObject> fruits = currentPlantTarget.Harvest(this);

                if (fruits.Count > 0)
                {
                    // Bắt đầu stack quả, và chờ stack xong mới đi giao
                    StartCoroutine(StackFruitsAndThenGoToCustomer(fruits));
                    currentPlantTarget = null;
                }
                else
                {
                    ReturnToOrigin();
                }
            }
        }
    }

    private IEnumerator StackFruitsAndThenGoToCustomer(List<GameObject> fruits)
    {
        carriedFruits.Clear();

        for (int i = 0; i < fruits.Count && i < carryFruitPositions.Count; i++)
        {
            GameObject fruit = fruits[i];
            if (fruit == null) continue;

            carriedFruits.Add(fruit);
            Transform targetSlot = carryFruitPositions[i];

            fruit.transform.SetParent(targetSlot);
            StartCoroutine(MoveFruitToPosition(fruit, targetSlot.position, 0.6f));

            yield return new WaitForSeconds(0.12f);
        }

        // === STACK XONG === → Mới tìm và đi đến Customer
        Customer customer = CustomerManager.Instance?.GetAvailableCustomer();
        if (customer != null)
        {
            AssignDeliveryTask(customer);
        }
        else
        {
            WorkerManager.Instance?.RequestDeliveryAssignment(this);
            ReturnToOrigin();
        }
    }

    private IEnumerator MoveFruitToPosition(GameObject fruit, Vector3 target, float duration)
    {
        Vector3 start = fruit.transform.position;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            fruit.transform.position = Vector3.Lerp(start, target, time / duration);
            yield return null;
        }
        fruit.transform.position = target;
    }

    // ───────────────────────── Delivering ─────────────────────────
    //private void HandleDelivering()
    //{
    //    if (currentCustomerTarget == null)
    //    {
    //        ReturnToOrigin();
    //        return;
    //    }

    //    bool success = currentCustomerTarget.ReceiveFruits(this, currentCarryingAmount);
    //    if (success)
    //    {
    //        currentCarryingAmount = 0;
    //        currentCarryingValue = 0f;
    //        currentCustomerTarget = null;
    //        ShowCarryVisual(false);

    //        ReturnToOrigin();
    //    }
    //    else
    //    {
    //        // Customer không còn nhận hàng (đã rời đi giữa đường) -> tìm khách khác
    //        Customer next = CustomerManager.Instance?.GetAvailableCustomer();
    //        if (next != null)
    //            AssignDeliveryTask(next);
    //        else
    //            WorkerManager.Instance?.RequestDeliveryAssignment(this);
    //    }
    //}

    private IEnumerator TransferFruitsToCustomer()
    {
        if (currentCustomerTarget == null) yield break;

        List<Transform> customerReceivePoint = currentCustomerTarget.FruitHoldPoints;

        for (int i = 0; i < carriedFruits.Count; i++)
        {
            GameObject fruit = carriedFruits[i];
            if (fruit == null) continue;

            fruit.transform.SetParent(customerReceivePoint[i]);

            Vector3 targetPos = customerReceivePoint[i].position + new Vector3(0, i * 0.4f, 0);
            StartCoroutine(MoveFruitToPosition(fruit, targetPos, 0.55f));

            yield return new WaitForSeconds(0.1f);
        }

        int amount = carriedFruits.Count;
        currentCustomerTarget.ReceiveFruits(this, amount);

        carriedFruits.Clear();
        currentCustomerTarget = null;

        ReturnToOrigin();
    }

    private void ReturnToOrigin()
    {
        currentPlantTarget = null;
        currentCustomerTarget = null;
        MoveTo(originPoint.position);
    }

    // ───────────────────────── Carry Visual ─────────────────────────
    private void ShowCarryVisual(bool show)
    {
        //if (carryFruitPrefab == null || carryVisualRoot == null) return;

        //if (show)
        //{
        //    for (int i = 0; i < 3; i++)
        //    {
        //        //if (carryVisualInstance == null)
        //        carryVisualInstance = Instantiate(carryFruitPrefab, carryFruitPositions[i]);
        //        carryVisualInstance.SetActive(true);
        //    }
        //}
        //else if (carryVisualInstance != null)
        //{
        //    carryVisualInstance.SetActive(false);
        //}
    }

    // ───────────────────────── Public API ─────────────────────────

    /// <summary>Gọi bởi WorkerManager ngay sau khi spawn tại WorkerStartPosition</summary>
    public void MoveToOrigin()
    {
        isSpawning = true;
        currentPlantTarget = null;
        currentCustomerTarget = null;
        MoveTo(originPoint.position);
    }

    /// <summary>Giao nhiệm vụ thu hoạch — gọi bởi PlantManager/WorkerManager khi Plant sẵn sàng</summary>
    public void AssignHarvestTask(Plant plant)
    {
        if (plant == null) return;

        currentPlantTarget = plant;
        currentCustomerTarget = null;
        MoveTo(plant.HarvestStandPoint);
    }

    /// <summary>Giao nhiệm vụ giao hàng — gọi nội bộ hoặc bởi WorkerManager</summary>
    public void AssignDeliveryTask(Customer customer)
    {
        if (customer == null) return;

        currentCustomerTarget = customer;
        currentPlantTarget = null;
        MoveTo(customer.transform.position);
    }

    /// <summary>Gọi bởi Plant.Harvest() để truyền số lượng & giá trị quả đã thu hoạch</summary>
    public void SetCarriedGoods(int amount, float totalValue)
    {
        currentCarryingAmount = Mathf.Min(carryCapacity, amount);
        currentCarryingValue = totalValue;
    }

    public int GetCarryingAmount() => currentCarryingAmount;
    public float GetCarryingValue() => currentCarryingValue;
    public bool IsCarrying => currentCarryingAmount > 0;
    public bool IsIdle => currentState == CharacterState.Idle;
}