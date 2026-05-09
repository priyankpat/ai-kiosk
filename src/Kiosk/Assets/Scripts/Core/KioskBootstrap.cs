using UnityEngine;

/// <summary>
/// Bootstraps the kiosk application by initializing and registering services.
/// Runs first (DefaultExecutionOrder = -200) to ensure services are available.
/// </summary>
[DefaultExecutionOrder(-200)]
public class KioskBootstrap : MonoBehaviour
{
    [SerializeField] private bool useMocks = true;

    private void Awake()
    {
        // Ensure this runs before other systems
        Debug.Log("KioskBootstrap: Starting service initialization");

        // Register inference service
        if (useMocks)
        {
            Debug.Log("KioskBootstrap: Using MockInferenceService");
            MockInferenceService mockInference = gameObject.GetComponent<MockInferenceService>();
            if (mockInference == null)
            {
                mockInference = gameObject.AddComponent<MockInferenceService>();
            }
            ServiceLocator.Register<IInferenceService>(mockInference);
        }
        else
        {
            Debug.Log("KioskBootstrap: Using real InferenceService");
            InferenceService realInference = InferenceService.Instance;
            if (realInference != null)
            {
                ServiceLocator.Register<IInferenceService>(realInference);
            }
            else
            {
                Debug.LogWarning("KioskBootstrap: InferenceService.Instance not found!");
            }
        }

        // Register landmark service (mock for now)
        Debug.Log("KioskBootstrap: Registering MockLandmarkService");
        MockLandmarkService mockLandmarks = new MockLandmarkService();
        ServiceLocator.Register<ILandmarkService>(mockLandmarks);

        Debug.Log("KioskBootstrap: Service initialization complete");
    }
}
