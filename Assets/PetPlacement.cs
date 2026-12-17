using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PetPlacement : MonoBehaviour
{
    [SerializeField] private GameObject petPrefab;

    private ARRaycastManager raycastManager;
    private GameObject spawnedPet;

    private void Awake()
    {
        raycastManager = FindFirstObjectByType<ARRaycastManager>();
    }

    private void Update()
    {
        if (spawnedPet != null)
            return;

        if (Input.touchCount == 0)
            return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase != TouchPhase.Began)
            return;

        List<ARRaycastHit> hits = new List<ARRaycastHit>();

        if (raycastManager.Raycast(
            touch.position,
            hits,
            TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            spawnedPet = Instantiate(
                petPrefab,
                hitPose.position,
                hitPose.rotation
            );
        }
    }
}