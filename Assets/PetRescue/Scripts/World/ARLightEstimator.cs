using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace PetRescue
{
    /// <summary>Matches the virtual light to the room, so pets don't glow in a dark room.</summary>
    [RequireComponent(typeof(Light))]
    public class ARLightEstimator : MonoBehaviour
    {
        ARCameraManager cameraManager;
        Light sun;
        float baseIntensity;

        void Awake()
        {
            sun = GetComponent<Light>();
            baseIntensity = sun.intensity;
        }

        void OnEnable()
        {
            cameraManager = FindFirstObjectByType<ARCameraManager>();
            if (cameraManager == null)
                return;
            cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor;
            cameraManager.frameReceived += OnFrame;
        }

        void OnDisable()
        {
            if (cameraManager != null)
                cameraManager.frameReceived -= OnFrame;
        }

        void OnFrame(ARCameraFrameEventArgs args)
        {
            var estimate = args.lightEstimation;
            if (estimate.averageBrightness.HasValue)
            {
                float brightness = estimate.averageBrightness.Value;
                sun.intensity = baseIntensity * Mathf.Lerp(0.5f, 1.4f, brightness);
                RenderSettings.ambientIntensity = Mathf.Lerp(0.6f, 1.2f, brightness);
            }
            if (estimate.colorCorrection.HasValue)
                sun.color = Color.Lerp(Color.white, estimate.colorCorrection.Value, 0.5f);
        }
    }
}
