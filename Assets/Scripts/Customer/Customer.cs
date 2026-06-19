using UnityEngine;
using UnityEngine.AI;
using System;
using NUnit.Framework;
using System.Collections.Generic;

/// <summary>
/// Customer: spawn tại customerStart (do CustomerManager set), tự di chuyển bằng NavMesh
/// vào CounterSlot.standPoint, đứng chờ Worker giao hàng.
/// Khi đủ hàng yêu cầu hoặc hết kiên nhẫn -> di chuyển ra customerEnd rồi mới bị ẩn/trả pool.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Customer : MonoBehaviour
{
    //[Header("Customer Settings")]
    //[SerializeField] private int requiredAmount = 1;      // Số lượng quả cần để mua
    //[SerializeField] private float patienceTime = 30f;    // Thời gian tối đa chờ trước khi rời đi
    private float moveSpeed = 10f;
    [SerializeField] private List<Transform> fruitHoldPoints; // Các điểm trên người Customer để hiển thị quả (nếu có)

    [Header("Visual")]
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject receiptVFX;        // VFX khi nhận hàng thành công

    private NavMeshAgent agent;
    private CustomerState currentState = CustomerState.MovingToSlot;
    private float waitTimer = 0f;
    private CounterSlot assignedSlot;

    private static readonly int AnimIsMoving = Animator.StringToHash("IsCarryMove");
    private static readonly int AnimIsCarrying = Animator.StringToHash("IsCarrying");

    public event Action<Customer> OnCustomerLeft;          // Báo cho CustomerManager để trả về pool

    public List<Transform> FruitHoldPoints => fruitHoldPoints;

    public CustomerState State => currentState;
    //public int RequiredAmount => requiredAmount;
    //public bool IsAvailableForDelivery => currentState == CustomerState.Waiting;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = 0.15f;
    }

    private void Update()
    {
        UpdateAnimation();

        switch (currentState)
        {
            case CustomerState.MovingToSlot:
                if (HasArrived())
                {
                    currentState = CustomerState.Waiting;
                    waitTimer = 0f;
                }
                break;

            case CustomerState.Waiting:
                //waitTimer += Time.deltaTime;
                //if (waitTimer >= patienceTime)
                //{
                //    LeaveWithoutBuying();
                //}
                break;

            case CustomerState.MovingToEnd:
                if (HasArrived())
                    FinishLeave();
                break;
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null) return;

        bool isMoving = agent.velocity.magnitude > 0.1f;

        // Xác định trạng thái Carrying (Customer đang cầm quả)
        bool isCarrying = currentState == CustomerState.Waiting &&
                         // Bạn có thể thêm logic: khi đã nhận đủ quả thì isCarrying = true
                         (/* logic nhận quả */ false);

        animator.SetBool(AnimIsMoving, isMoving);
        //animator.SetBool(AnimIsCarrying, isCarrying);
    }

    private bool HasArrived()
    {
        if (!agent.isOnNavMesh) return false;
        if (agent.pathPending) return false;
        return agent.remainingDistance <= agent.stoppingDistance + 0.15f
               && agent.velocity.sqrMagnitude < 0.01f;
    }

    private void MoveTo(Vector3 destination)
    {
        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            else
                return;
        }
        agent.isStopped = false;
        agent.SetDestination(destination);
    }

    // ───────────────────────── Public API ─────────────────────────

    /// <summary>Gọi bởi CustomerManager ngay sau khi spawn tại customerStart</summary>
    public void MoveToSlot(CounterSlot slot)
    {
        assignedSlot = slot;
        currentState = CustomerState.MovingToSlot;
        MoveTo(slot.SlotPosition);
    }

    /// <summary>
    /// Worker gọi hàm này khi đã đến quầy giao hàng.
    /// Trả về true nếu Customer nhận đủ hàng và hoàn thành giao dịch.
    /// </summary>
    public bool ReceiveFruits(Worker worker, int amount)
    {
        if (currentState != CustomerState.Waiting) return false;
        //if (amount < requiredAmount) return false;

        if (receiptVFX != null)
            Instantiate(receiptVFX, transform.position + Vector3.up, Quaternion.identity);

        if (animator != null)
            animator.SetTrigger("Happy");

        // Tính tiền và cộng vào ví — số tiền thực tế do Worker mang theo (giá tại thời điểm thu hoạch)
        float earnedValue = worker.GetCarryingValue();
        //EconomyManager.Instance?.AddCoins(earnedValue);

        LeaveCounter();
        return true;
    }

    private void LeaveWithoutBuying() => LeaveCounter();

    /// <summary>Rời quầy: nhường standPoint trước, rồi di chuyển ra customerEnd</summary>
    private void LeaveCounter()
    {
        currentState = CustomerState.MovingToEnd;
        assignedSlot?.ReleaseCustomer(); // báo quầy trống ngay để Worker khác có thể tới giao tiếp / spawn khách mới
        assignedSlot = null;

        Vector3 endPos = CustomerManager.Instance != null
            ? CustomerManager.Instance.CustomerEndPosition
            : transform.position;
        MoveTo(endPos);
    }

    private void FinishLeave()
    {
        currentState = CustomerState.Gone;
        OnCustomerLeft?.Invoke(this); // CustomerManager sẽ SetActive(false) + trả về pool
    }
}

public enum CustomerState
{
    MovingToSlot,   // Vừa spawn, đang đi vào quầy
    Waiting,        // Đang đứng chờ tại quầy
    MovingToEnd,    // Đã xong việc (mua hàng hoặc hết kiên nhẫn), đang đi ra khỏi map
    Gone            // Đã rời khỏi map, sẵn sàng để pool tái sử dụng
}