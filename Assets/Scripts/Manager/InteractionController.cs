using UnityEngine;

public class InteractionController : MonoBehaviour
{
    [Header("Settings")]
    public LayerMask interactableLayer;
    public float rayDistance = 1000f;

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        HandleMouseClick();
    }

    private void HandleMouseClick()
    {
        if (Input.GetMouseButtonDown(0)) // Click trái
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit, rayDistance, interactableLayer))
            {
                IInteractable interactable = hit.collider.GetComponent<IInteractable>();

                if (interactable != null)
                {
                    interactable.OnInteract();
                    return;
                }

                // Nếu click vào Worker hoặc Customer sau này
                Worker worker = hit.collider.GetComponent<Worker>();
                if (worker != null)
                {
                    // Xử lý click Worker (ví dụ: chọn worker)
                    Debug.Log("Clicked on Worker: " + worker.name);
                }
            }
        }
    }
}