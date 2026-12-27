using System.Collections;
using UnityEngine;

public class MorningGate : MonoBehaviour
{
    [SerializeField, Min(0)] float returnDelay = 12f;
    public Transform gate;
    public GameObject exitPoint, gateEntry, houseEntry;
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
        StartCoroutine(CloseAndWait());
    }

    IEnumerator CloseAndWait()
    {
        float unlock = Time.time + returnDelay;
        while (Quaternion.Angle(gate.rotation, closed) > .01f)
        {
            gate.rotation = Quaternion.RotateTowards(gate.rotation, closed, 120f * Time.deltaTime);
            yield return null;
        }
        gate.rotation = closed;
        blocker.enabled = false;
        while (Time.time < unlock) yield return null;
        gateEntry.SetActive(true);
        houseEntry.SetActive(true);
    }
}
