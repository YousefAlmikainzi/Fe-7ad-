using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteraction : MonoBehaviour
{
    [SerializeField] private Transform door;
    [SerializeField] private float openAngle = -90f;
    [SerializeField] private float openSpeed = 120f;

    [Tooltip("Leave empty for a regular door.")]
    [SerializeField] private string destinationScene;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.5f;

    readonly InteractionPrompt prompt = new InteractionPrompt();

    void OnDisable()
    {
        prompt.Clear();
        playerInside = false;
    }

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
            Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            isOpen = true;
            prompt.Hide();
            GetComponent<Renderer>().enabled = false;
            if (!string.IsNullOrWhiteSpace(destinationScene))
                StartCoroutine(FadeAndLoad());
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

    private IEnumerator FadeAndLoad()
    {
        var overlay = new GameObject("Door fade", typeof(Canvas));
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var black = new GameObject("Black", typeof(Image)).GetComponent<Image>();
        var rect = black.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            black.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, t / fadeDuration));
            yield return null;
        }

        black.color = Color.black;
        yield return new WaitForEndOfFrame();
        string target = gameObject.scene.name == "yourHouseNight" && destinationScene == "RiyadhStreetNight1"
            ? GameProgress.NightStreet
            : destinationScene;
        SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            if (!isOpen && isActiveAndEnabled)
                prompt.Show(string.IsNullOrWhiteSpace(destinationScene) ? "Open gate" : "Open door");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            prompt.Hide();
        }
    }
}
