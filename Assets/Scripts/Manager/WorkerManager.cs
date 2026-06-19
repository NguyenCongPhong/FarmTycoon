using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Quản lý pool Worker trong scene.
/// Cung cấp Worker rảnh cho PlantManager (thu hoạch) và xử lý
/// trường hợp Worker thu hoạch xong nhưng không có Customer để giao ngay.
/// </summary>
public class WorkerManager : Singleton<WorkerManager>
{
    [SerializeField] private GameObject workerPrefab;
    [SerializeField] private Transform workerStart;
    [SerializeField] private Transform workerEnd;


    private readonly Queue<Worker> waitingForCustomer = new Queue<Worker>();
    private List<Worker> allWorkers = new List<Worker>();
    public Vector3 WorkerStartPosition => workerStart != null ? workerStart.position : transform.position;
    public Vector3 WorkerEndPosition => workerEnd != null ? workerEnd.position : transform.position;

    private void Start()
    {
        // Spawn tất cả Worker từ điểm start, cho chạy vào vị trí gốc (origin) của riêng mỗi worker
        foreach (var worker in allWorkers)
        {
            if (worker == null) continue;
            worker.transform.position = WorkerStartPosition;
            worker.MoveToOrigin(); // Worker tự xử lý NavMesh di chuyển tới originPoint
        }
    }


    /// <returns>Worker đang Idle, null nếu tất cả đều đang bận</returns>
    public Worker GetIdleWorker()
    {
        foreach (var w in allWorkers)
        {
            if (w != null && w.IsIdle) return w;
        }
        return null;
    }

    /// <summary>
    /// Gọi bởi Worker khi quay về Idle (đã giao hàng xong hoặc không có việc).
    /// Ưu tiên xử lý: 1) Plant đang chờ thu hoạch, 2) không có gì thì đứng yên.
    /// </summary>
    public void NotifyWorkerIdle(Worker worker)
    {
        Plant pending = PlantManager.Instance?.DequeuePendingPlant();
        if (pending != null)
        {
            worker.AssignHarvestTask(pending);
        }
    }

    /// <summary>
    /// Gọi bởi Worker khi đã thu hoạch xong nhưng chưa có Customer nào trống.
    /// Worker sẽ đứng chờ tại vị trí hiện tại; khi có khách mới sẽ được CustomerManager kích hoạt lại.
    /// </summary>
    public void RequestDeliveryAssignment(Worker worker)
    {
        if (!waitingForCustomer.Contains(worker))
            waitingForCustomer.Enqueue(worker);
    }

    /// <summary>Gọi bởi CustomerManager khi có Customer mới sẵn sàng nhận hàng</summary>
    public void NotifyCustomerAvailable(Customer customer)
    {
        while (waitingForCustomer.Count > 0)
        {
            var worker = waitingForCustomer.Dequeue();
            if (worker != null && worker.IsCarrying)
            {
                worker.AssignDeliveryTask(customer);
                return;
            }
        }
    }

    public Worker GetWorker()
    {
        var go = Instantiate(workerPrefab, WorkerStartPosition, Quaternion.identity);
        var worker = go.GetComponent<Worker>();
        allWorkers.Add(worker);
        return worker;
    }
}