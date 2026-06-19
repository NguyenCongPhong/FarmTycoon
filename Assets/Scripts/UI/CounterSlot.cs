using UnityEngine;

/// <summary>
/// Một vị trí đứng tại quầy bán hàng.
/// Worker dùng SlotPosition để biết điểm đích khi giao hàng.
/// CustomerManager dùng để gán/giải phóng Customer.
/// </summary>
public class CounterSlot : MonoBehaviour
{
    [SerializeField] private Transform standPoint;   // vị trí khách đứng
    [SerializeField] private Transform workerPos;    //  worker giao hàng tới

    private Customer currentCustomer;

    public Vector3 SlotPosition => workerPos != null ? workerPos.position : transform.position;
    public bool HasCustomer => currentCustomer != null;
    public Customer CurrentCustomer => currentCustomer;

    /// <summary>Gọi bởi CustomerManager khi gán khách mới vào slot này</summary>
    public void AssignCustomer(Customer customer)
    {
        currentCustomer = customer;
        customer.transform.position = standPoint != null ? standPoint.position : transform.position;
        customer.transform.rotation = standPoint != null ? standPoint.rotation : transform.rotation;
        //customer.Setup(this);
    }

    /// <summary>Gọi bởi Customer khi rời quầy (đã mua hoặc bỏ đi)</summary>
    public void ReleaseCustomer()
    {
        currentCustomer = null;
        CustomerManager.Instance?.RequestNewCustomer(this);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = HasCustomer ? Color.green : Color.gray;
        Gizmos.DrawWireSphere(SlotPosition, 0.3f);
    }
#endif
}