using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class CameraPosition : MonoBehaviour
{
    IEnumerator Start()
    {
        // Wait until the XR headset/phone sensor initializes
        yield return new WaitForSeconds(0.1f);

        List<XRInputSubsystem> subsystems = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(subsystems);

        foreach (var subsystem in subsystems)
        {
            if (subsystem.running)
            {
                // Resets the current physical phone orientation to (0, 0, 0)
                subsystem.TryRecenter();
            }
        }
    }
}
