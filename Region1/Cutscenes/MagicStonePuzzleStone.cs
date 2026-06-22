using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MagicStonePuzzleStone : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private MagicStonePuzzleController controller;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Image image;
    private Coroutine motionRoutine;
    private Vector2 pointerOffset;
    private Vector2 dragStartPosition;
    private Vector3 dragStartScale;
    private Color homeColor = Color.white;
    private bool homeCaptured;
    private bool interactable;
    private bool dragging;

    public RectTransform RectTransform => rectTransform;
    public Vector2 HomePosition { get; private set; }
    public Vector3 HomeScale { get; private set; }
    public int CurrentSlot { get; private set; } = -1;

    public void Initialize(MagicStonePuzzleController owner)
    {
        controller = owner;
        rectTransform = transform as RectTransform;
        image = GetComponent<Image>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    public void CaptureHome()
    {
        Initialize(controller);

        if (homeCaptured || rectTransform == null)
        {
            return;
        }

        HomePosition = rectTransform.anchoredPosition;
        HomeScale = rectTransform.localScale;
        homeColor = image != null ? image.color : Color.white;
        homeCaptured = true;
    }

    public void PrepareHidden(Vector2 offset, float startScale)
    {
        CaptureHome();
        StopMotion();

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = HomePosition + offset;
            rectTransform.localScale = HomeScale * Mathf.Max(0.01f, startScale);
        }

        SetAlpha(0f);
        SetInteractable(false);
        gameObject.SetActive(true);
    }

    public IEnumerator Reveal(float duration, Vector2 offset, float startScale)
    {
        CaptureHome();
        StopMotion();
        gameObject.SetActive(true);

        Vector2 fromPosition = HomePosition + offset;
        Vector3 fromScale = HomeScale * Mathf.Max(0.01f, startScale);
        float safeDuration = Mathf.Max(0.01f, duration);

        for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
        {
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float smooth = SmoothStep(t);
            float scaleT = EaseOutBack(t);

            rectTransform.anchoredPosition = Vector2.LerpUnclamped(fromPosition, HomePosition, smooth);
            rectTransform.localScale = Vector3.LerpUnclamped(fromScale, HomeScale, scaleT);
            SetAlpha(smooth);
            yield return null;
        }

        rectTransform.anchoredPosition = HomePosition;
        rectTransform.localScale = HomeScale;
        SetAlpha(1f);
    }

    public void SetInteractable(bool value)
    {
        interactable = value;

        if (image != null)
        {
            image.raycastTarget = value;
        }

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = value;
            canvasGroup.interactable = value;
        }
    }

    public void SetCurrentSlot(int slotIndex)
    {
        CurrentSlot = slotIndex;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!interactable || controller == null || !controller.CanDragStones || rectTransform == null)
        {
            return;
        }

        dragging = true;
        StopMotion();
        controller.HandleDragStarted(this);

        dragStartPosition = rectTransform.anchoredPosition;
        dragStartScale = rectTransform.localScale;
        transform.SetAsLastSibling();

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            controller.DragParent,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint);

        pointerOffset = rectTransform.anchoredPosition - localPoint;
        rectTransform.localScale = HomeScale;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || controller == null || rectTransform == null)
        {
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            controller.DragParent,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint);

        rectTransform.anchoredPosition = localPoint + pointerOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
        {
            return;
        }

        dragging = false;
        controller.HandleStoneReleased(this);
    }

    public void MoveTo(Vector2 targetPosition, Vector3 targetScale, float duration, bool bounce)
    {
        StopMotion();
        motionRoutine = StartCoroutine(MoveRoutine(targetPosition, targetScale, duration, bounce));
    }

    public void ReturnHome()
    {
        MoveTo(HomePosition, HomeScale, controller != null ? controller.ReturnDuration : 0.2f, false);
    }

    public void ReturnToDragStart()
    {
        MoveTo(dragStartPosition, dragStartScale, controller != null ? controller.ReturnDuration : 0.2f, false);
    }

    private IEnumerator MoveRoutine(Vector2 targetPosition, Vector3 targetScale, float duration, bool bounce)
    {
        Vector2 fromPosition = rectTransform.anchoredPosition;
        Vector3 fromScale = rectTransform.localScale;
        float safeDuration = Mathf.Max(0.01f, duration);

        for (float elapsed = 0f; elapsed < safeDuration; elapsed += Time.deltaTime)
        {
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float smooth = bounce ? EaseOutBack(t) : SmoothStep(t);
            rectTransform.anchoredPosition = Vector2.LerpUnclamped(fromPosition, targetPosition, smooth);
            rectTransform.localScale = Vector3.LerpUnclamped(fromScale, targetScale, smooth);
            yield return null;
        }

        rectTransform.anchoredPosition = targetPosition;
        rectTransform.localScale = targetScale;
        motionRoutine = null;
    }

    private void StopMotion()
    {
        if (motionRoutine != null)
        {
            StopCoroutine(motionRoutine);
            motionRoutine = null;
        }
    }

    private void SetAlpha(float alpha)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = Mathf.Clamp01(alpha);
            return;
        }

        if (image != null)
        {
            Color color = homeColor;
            color.a *= Mathf.Clamp01(alpha);
            image.color = color;
        }
    }

    private static float SmoothStep(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    private static float EaseOutBack(float value)
    {
        value = Mathf.Clamp01(value);
        const float overshoot = 1.15f;
        float shifted = value - 1f;
        return 1f + shifted * shifted * ((overshoot + 1f) * shifted + overshoot);
    }
}
