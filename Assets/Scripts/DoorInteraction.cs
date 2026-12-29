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
            DemoAudio.OpenDoor();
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
        if (GameProgress.Ending && (gameObject.scene.name == "yourHouseGood1" || gameObject.scene.name == "yourHouseBad1"))
        {
            yield return ShowEnding(black.transform);
            yield break;
        }
        string target = gameObject.scene.name == "yourHouseNight" && destinationScene == "RiyadhStreetNight1"
            ? GameProgress.NightStreet
            : destinationScene;
        SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);
    }

    IEnumerator ShowEnding(Transform overlay)
    {
        var player = FindFirstObjectByType<PlayerMovement>();
        player.enabled = false;
        player.GetComponentInChildren<CameraLook>().enabled = false;
        player.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;

        var art = new GameObject("Final morning", typeof(RawImage)).GetComponent<RawImage>();
        art.transform.SetParent(overlay, false);
        art.texture = GameProgress.Ending;
        bool bothSaved = GameProgress.NightStreet != "RiyadhStreetNight2Bad"
            && gameObject.scene.name == "yourHouseGood1";
        DemoAudio.Ending(bothSaved);
        var fit = art.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = (float)art.texture.width / art.texture.height;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime)
        {
            art.color = new Color(1,1,1,t);
            yield return null;
        }
        art.color = Color.white;
        yield return new WaitForSecondsRealtime(2);
        var strip = new GameObject("Epilogue", typeof(Image)).GetComponent<Image>();
        strip.transform.SetParent(overlay, false);
        strip.color = new Color(.04f,.035f,.06f,.88f);
        strip.rectTransform.anchorMin = Vector2.zero;
        strip.rectTransform.anchorMax = new Vector2(1,.09f);
        strip.rectTransform.offsetMin = strip.rectTransform.offsetMax = Vector2.zero;
        var label = new GameObject("End", typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(strip.transform,false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = Mathf.Max(12, Screen.height / 37);
        label.alignment = TextAnchor.MiddleCenter;
        label.text = "END OF DEMO       /       [ SPACE ]   Return to title";
        while (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
            yield return null;
        SceneManager.LoadSceneAsync("RiyadhStreet");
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
