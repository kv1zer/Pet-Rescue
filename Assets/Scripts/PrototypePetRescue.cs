using UnityEngine;
using TMPro;

public class PrototypePetRescue : MonoBehaviour
{
    private bool rescued = false;
    private TMP_Text rescueMessage;

    private void Start()
    {
        rescueMessage = FindFirstObjectByType<TMP_Text>(FindObjectsInactive.Include);

        if (rescueMessage != null)
            rescueMessage.gameObject.SetActive(false);
    }

    public void Rescue()
    {
        if (rescued)
            return;

        rescued = true;

        Debug.Log("Pet rescued!");

        transform.localScale *= 1.2f;

        if (rescueMessage != null)
            rescueMessage.gameObject.SetActive(true);
    }
}