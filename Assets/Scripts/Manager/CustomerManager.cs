using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quản lý Customer trong scene: spawn, gán vào CounterSlot, tái sử dụng (pool).
/// Ban đầu chỉ có 1 khách hàng (1 CounterSlot active); Manager Upgrade "+N khách hàng"
/// sẽ mở thêm slot bằng ActivateSlot().
/// </summary>
public class CustomerManager : Singleton<CustomerManager>
{

    [Header("Setup")]
    [SerializeField] private GameObject customerPrefab;
    [SerializeField] private List<CounterSlot> allSlots = new List<CounterSlot>();
    [SerializeField] private int initialActiveSlots = 1;
    [SerializeField] private Transform customerStart;
    [SerializeField] private Transform customerEnd;

    private readonly Queue<Customer> customerPool = new Queue<Customer>();
    private readonly List<CounterSlot> activeSlots = new List<CounterSlot>();

    public Vector3 CustomerStartPosition => customerStart != null ? customerStart.position : transform.position;
    public Vector3 CustomerEndPosition => customerEnd != null ? customerEnd.position : transform.position;


    private void Start()
    {
        for (int i = 0; i < initialActiveSlots && i < allSlots.Count; i++)
            ActivateSlot(allSlots[i]);
    }

    // ───────────────────────── Public API ─────────────────────────

    /// <summary>Trả về Customer đầu tiên đang chờ và có thể nhận hàng (FIFO theo vị trí slot)</summary>
    public Customer GetAvailableCustomer()
    {
        foreach (var slot in activeSlots)
        {
            if (slot.HasCustomer && slot.CurrentCustomer.IsAvailableForDelivery)
                return slot.CurrentCustomer;
        }
        return null;
    }

    /// <summary>Mở thêm 1 slot quầy (gọi khi mua Manager Upgrade "+N khách hàng")</summary>
    public bool ActivateNextSlot()
    {
        foreach (var slot in allSlots)
        {
            if (!activeSlots.Contains(slot))
            {
                ActivateSlot(slot);
                return true;
            }
        }
        return false; // hết slot khả dụng trong scene
    }

    public void ActivateMultipleSlots(int count)
    {
        for (int i = 0; i < count; i++)
            ActivateNextSlot();
    }

    /// <summary>Gọi bởi CounterSlot khi Customer rời đi -> cấp khách mới cho slot đó</summary>
    public void RequestNewCustomer(CounterSlot slot)
    {
        var customer = GetCustomerFromPool();
        slot.AssignCustomer(customer);
        WorkerManager.Instance?.NotifyCustomerAvailable(customer);
    }

    // ───────────────────────── Internal ─────────────────────────
    private void ActivateSlot(CounterSlot slot)
    {
        activeSlots.Add(slot);
        var customer = GetCustomerFromPool();
        //slot.AssignCustomer(customer);
        //WorkerManager.Instance?.NotifyCustomerAvailable(customer);

        SpawnCustomerToSlot(customer, slot);
    }

    private void SpawnCustomerToSlot(Customer customer, CounterSlot slot)
    {
        customer.transform.position = CustomerStartPosition;
        customer.gameObject.SetActive(true);
        customer.MoveToSlot(slot); // Customer tự xử lý NavMesh di chuyển tới standPoint
    }

    private Customer GetCustomerFromPool()
    {
        if (customerPool.Count > 0)
            return customerPool.Dequeue();

        var go = Instantiate(customerPrefab);
        var customer = go.GetComponent<Customer>();
        customer.OnCustomerLeft += ReturnToPool;
        return customer;
    }

    private void ReturnToPool(Customer customer)
    {
        customerPool.Enqueue(customer);
    }
}