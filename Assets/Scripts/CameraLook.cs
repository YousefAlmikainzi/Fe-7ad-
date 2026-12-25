using UnityEngine;
using UnityEngine.InputSystem;

public class CameraLook : MonoBehaviour
{
    [SerializeField] private InputActionReference lookAction;
    [SerializeField] private float sensitivity = 0.1f;

    private Rigidbody player;
    private float pitch;
    private float yaw;

    private void Awake()
    {
        player = GetComponentInParent<Rigidbody>();
        yaw = player.rotation.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnEnable()
    {
        lookAction.action.Enable();
    }

    private void OnDisable()
    {
        lookAction.action.Disable();
    }

    private void Update()
    {
        Vector2 input = lookAction.action.ReadValue<Vector2>();

        yaw += input.x * sensitivity;
        pitch -= input.y * sensitivity;
        pitch = Mathf.Clamp(pitch, -89f, 89f);

        transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void FixedUpdate()
    {
        player.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
    }
}