using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider))]
public class SleepInteraction : MonoBehaviour
{
    [SerializeField] string destinationScene = "yourHouseNight";
    [SerializeField, Min(.1f)] float lieDownDuration = 1.5f;
    [SerializeField, Range(45, 90)] float lookUpAngle = 80f;
    [SerializeField, Min(.1f)] float fadeDuration = .8f;
    [Tooltip("Eye position above the right pillow, relative to SleepPoint in metres. X mirrors for the other pillow.")]
    [SerializeField] Vector3 pillowOffset = new Vector3(.43f, .26f, -.58f);

    readonly InteractionPrompt prompt = new InteractionPrompt();

    void OnDisable()
    {
        prompt.Clear();
        if (!sleeping) player = null;
    }

        Rigidbody player;
    bool sleeping;

    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody && other.attachedRigidbody.CompareTag("Player"))
        {
            player = other.attachedRigidbody;
            if (!sleeping && isActiveAndEnabled) prompt.Show("Sleep");
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!sleeping && other.attachedRigidbody == player)
        {
            player = null;
            prompt.Hide();
        }
    }

    void Update()
    {
        if (sleeping || !player || Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame) return;
        if (!Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError("Missing sleep destination " + destinationScene, this);
            return;
        }
        StartCoroutine(Sleep());
    }

    IEnumerator Sleep()
    {
        sleeping = true;
        prompt.Hide();
        var view = player.GetComponentInChildren<Camera>().transform;
        player.GetComponent<PlayerMovement>().enabled = false;
        view.GetComponent<CameraLook>().enabled = false;
        player.linearVelocity = Vector3.zero;
        player.angularVelocity = Vector3.zero;
        player.isKinematic = true;
        GetComponent<Renderer>().enabled = false;

        var from = view.position;
        var offset = pillowOffset;
        float side = Vector3.Dot(from - transform.position, transform.right) < 0 ? -1 : 1;
        offset.x *= side;
        var pillow = transform.position + transform.rotation * offset;
        var start = view.eulerAngles;
        float pitch = Mathf.DeltaAngle(0, start.x);
        float yaw = transform.eulerAngles.y;

        // Ease onto the mattress first, then recline toward the nearest pillow.
        for (float t = 0; t < 1; t += Time.deltaTime / lieDownDuration)
        {
            float slide = Mathf.SmoothStep(0, 1, t);
            float recline = Mathf.SmoothStep(0, 1, (t - .13f) / .87f);
            var pos = Vector3.Lerp(from, pillow, slide);
            pos.y = Mathf.Lerp(from.y, pillow.y, recline);
            float turn = Mathf.SmoothStep(0, 1, t * t);
            view.SetPositionAndRotation(pos, Quaternion.Euler(
                Mathf.Lerp(pitch, -lookUpAngle, recline),
                Mathf.LerpAngle(start.y, yaw, turn),
                side * 3f * Mathf.Sin(Mathf.PI * slide)));
            yield return null;
        }
        view.SetPositionAndRotation(pillow, Quaternion.Euler(-lookUpAngle, yaw, 0));

        var canvas = new GameObject("Sleep fade", typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var image = new GameObject("Black", typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / fadeDuration)
        {
            image.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        image.color = Color.black;
        yield return new WaitForEndOfFrame();
        SceneManager.LoadSceneAsync(destinationScene);
    }
}
