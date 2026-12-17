using UnityEngine;

public class PetInteraction : MonoBehaviour
{
    [SerializeField] private Camera arCamera;

    private void Update()
    {
        if (Input.touchCount == 0)
            return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase != TouchPhase.Began)
            return;

        Ray ray = arCamera.ScreenPointToRay(touch.position);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            PrototypePetRescue pet = hit.collider.GetComponent<PrototypePetRescue>();

            if (pet != null)
            {
                pet.Rescue();
            }
        }
    }
}