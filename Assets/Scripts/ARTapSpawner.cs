using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ARTapSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [Tooltip("The sphere prefab with BreathingSphere attached")]
    public GameObject objectToSpawn;

    [Tooltip("Distance above the cube where the sphere spawns")]
    public float spawnOffsetOffset = 0.2f;

    [Header("Spawner Events")]
    [Tooltip("Triggered when a new sphere is created")]
    public UnityEvent OnSphereCreated;

    [Tooltip("Triggered when the sphere is destroyed on second tap")]
    public UnityEvent OnSphereDestroyed;

    private GameObject spawnedSphere;

    private void Update()
    {
        if (IsTapped(out Vector2 touchPosition))
        {
            Ray ray = Camera.main.ScreenPointToRay(touchPosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                // Check if the user tapped THIS spawner object
                if (hit.transform == this.transform)
                {
                    HandleTap();
                }
            }
        }
    }

    private void HandleTap()
    {
        // Toggle Logic: Destroy if existing, otherwise Spawn
        if (spawnedSphere != null)
        {
            Destroy(spawnedSphere);
            spawnedSphere = null;
            OnSphereDestroyed?.Invoke();
        }
        else if (objectToSpawn != null)
        {
            Vector3 spawnPosition = transform.position + Vector3.up * spawnOffsetOffset;
            spawnedSphere = Instantiate(objectToSpawn, spawnPosition, Quaternion.identity, transform.parent);
            OnSphereCreated?.Invoke();
        }
    }

    private bool IsTapped(out Vector2 position)
    {
        position = Vector2.zero;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            position = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            position = Mouse.current.position.ReadValue();
            return true;
        }

        return false;
    }
}