using System.Collections;
using UnityEngine;

public class NightGateClose : MonoBehaviour
{
    public Transform gate;
    public GameObject exitPoint;
    public BoxCollider blocker;
    Quaternion closed;
    bool left;

    void Awake() => closed = gate.rotation;

    void OnTriggerEnter(Collider other)
    {
        if (left || !other.CompareTag("Player")) return;
        left = true;
        exitPoint.SetActive(false);
        blocker.enabled = true;
        StartCoroutine(CloseGate());
    }

    IEnumerator CloseGate()
    {
        while (Quaternion.Angle(gate.rotation, closed) > .01f)
        {
            gate.rotation = Quaternion.RotateTowards(gate.rotation, closed, 120f * Time.deltaTime);
            yield return null;
        }
        gate.rotation = closed;
        blocker.enabled = false;
    }
}
