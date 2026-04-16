using UnityEngine;
using System.Collections.Generic;
using TrackpadDll; 
using RawInput.Touchpad;

public class TrackpadVisualizer : MonoBehaviour
{
    [Header("Settings")]
    public GameObject fingerPrefab; // Assign a Sphere or Sprite in Inspector
    public float maxRangeX = 4095f; // The max value you saw in console
    public float maxRangeY = 4095f;
    public float fingerTimeout = 0.1f; // Seconds of silence before "lifting" finger

    // Tracking data
    private Dictionary<int, GameObject> activeFingers = new Dictionary<int, GameObject>();
    private Dictionary<int, float> lastUpdateTime = new Dictionary<int, float>();

    void Start()
    {
        TrackpadInterface.Start();
    }

    void Update()
    {
        // 1. Process all new data from the DLL
        while (TrackpadInterface.EventQueue.TryDequeue(out TouchpadContact contact))
        {
            ProcessTouch(contact);
        }

        // 2. Detect Finger Lifts (Timeouts)
        CleanupLiftedFingers();
    }

    private void ProcessTouch(TouchpadContact contact)
    {
        // Normalize coordinates (0.0 to 1.0)
        float normX = contact.X / maxRangeX;
        float normY = 1f - (contact.Y / maxRangeY); // Invert Y for Unity Screen Space

        // If it's a new finger, spawn a visual
        if (!activeFingers.ContainsKey(contact.ContactId))
        {
            GameObject newFinger = Instantiate(fingerPrefab);
            activeFingers.Add(contact.ContactId, newFinger);
        }

        // Update the position
        Vector3 screenPos = new Vector3(normX * Screen.width, normY * Screen.height, 10f);
        activeFingers[contact.ContactId].transform.position = Camera.main.ScreenToWorldPoint(screenPos);

        // Update the timestamp so we know it's still "down"
        lastUpdateTime[contact.ContactId] = Time.time;
    }

    private void CleanupLiftedFingers()
    {
        List<int> idsToRemove = new List<int>();

        foreach (var kvp in lastUpdateTime)
        {
            // If we haven't heard from this ID in a while, it's a "Lift" event
            if (Time.time - kvp.Value > fingerTimeout)
            {
                idsToRemove.Add(kvp.Key);
            }
        }

        foreach (int id in idsToRemove)
        {
            Debug.Log($"Finger {id} Lifted.");
            Destroy(activeFingers[id]);
            activeFingers.Remove(id);
            lastUpdateTime.Remove(id);
        }
    }

    void OnApplicationQuit()
    {
        TrackpadInterface.Stop();
    }
}
