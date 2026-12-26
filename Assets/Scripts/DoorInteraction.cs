using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteraction : MonoBehaviour
{
    [SerializeField] private Transform door;
    [SerializeField] private float openAngle = -90f;
    [SerializeField] private float openSpeed = 120f;

    private bool playerInside;
    private bool isOpen;
    private Quaternion targetRotation;

    private void Start()
    {
        targetRotation = Quaternion.AngleAxis(openAngle, Vector3.up)
                         * door.rotation;
    }

    private void Update()
    {
        if (playerInside && !isOpen &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            isOpen = true;
            GetComponent<Renderer>().enabled = false;
        }

        if (isOpen)
        {
            door.rotation = Quaternion.RotateTowards(
                door.rotation,
                targetRotation,
                openSpeed * Time.deltaTime
            );
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = false;
    }
}