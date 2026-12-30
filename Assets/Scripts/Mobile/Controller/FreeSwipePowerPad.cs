using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class FreeSwipePowerPad : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    private const float MinimumPowerGestureDistance = 0.02f;
    private const float PowerHoldDuration = 0.45f;
    private const float PowerDecayRate = 2.5f;

    private RectTransform touchArea;
    private RectTransform swipeIndicator;
    private Text powerReadout;
    private float minimumSwipeSpeed;
    private float maximumSwipeSpeed;
    private float verticalTravel;
    private float movementDuration;
    private float powerHoldUntil;
    private Vector2 lastLocalPosition;
    private bool isTracking;

    public float Power { get; private set; }
    public float Depth { get; private set; }

    public void Initialize(
        RectTransform indicator,
        Text readout,
        float minimumSpeed,
        float maximumSpeed,
        float initialDepth)
    {
        touchArea = (RectTransform)transform;
        swipeIndicator = indicator;
        powerReadout = readout;
        minimumSwipeSpeed = Mathf.Max(0f, minimumSpeed);
        maximumSwipeSpeed = Mathf.Max(minimumSwipeSpeed + 0.01f, maximumSpeed);
        Depth = Mathf.Clamp(initialDepth, -1f, 1f);
        UpdateReadout();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!TryGetLocalPosition(eventData, out Vector2 localPosition))
            return;

        isTracking = true;
        verticalTravel = 0f;
        movementDuration = 0f;
        lastLocalPosition = localPosition;
        UpdateDepth(localPosition);
        UpdateIndicator(localPosition);
        swipeIndicator.gameObject.SetActive(true);
        UpdateReadout();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isTracking ||
            !TryGetLocalPosition(eventData, out Vector2 localPosition))
            return;

        TrackSample(localPosition);
        UpdateDepth(localPosition);
        UpdateIndicator(localPosition);
        UpdateReadout();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isTracking)
            return;

        if (TryGetLocalPosition(eventData, out Vector2 localPosition))
        {
            TrackSample(localPosition);
            UpdateDepth(localPosition);
        }

        isTracking = false;
        swipeIndicator.gameObject.SetActive(false);

        if (verticalTravel >= MinimumPowerGestureDistance)
        {
            Power = Mathf.InverseLerp(
                minimumSwipeSpeed,
                maximumSwipeSpeed,
                AverageSwipeSpeed
            );
            powerHoldUntil = Time.unscaledTime + PowerHoldDuration;
        }

        UpdateReadout();
    }

    private void Update()
    {
        if (isTracking || Power <= 0f || Time.unscaledTime < powerHoldUntil)
            return;

        Power = Mathf.MoveTowards(Power, 0f, PowerDecayRate * Time.unscaledDeltaTime);
        UpdateReadout();
    }

    private void TrackSample(Vector2 localPosition)
    {
        if (touchArea.rect.height > 0f)
        {
            float normalizedDelta =
                Mathf.Abs(localPosition.y - lastLocalPosition.y) /
                touchArea.rect.height;

            if (normalizedDelta > 0f)
            {
                verticalTravel += normalizedDelta;
                movementDuration += Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            }
        }

        lastLocalPosition = localPosition;
    }

    private float AverageSwipeSpeed =>
        movementDuration > 0f
            ? verticalTravel / movementDuration
            : 0f;

    private bool TryGetLocalPosition(
        PointerEventData eventData,
        out Vector2 localPosition)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            touchArea,
            eventData.position,
            eventData.pressEventCamera,
            out localPosition
        );
    }

    private void UpdateIndicator(Vector2 localPosition)
    {
        Rect bounds = touchArea.rect;
        float halfWidth = swipeIndicator.rect.width * 0.5f;
        float halfHeight = swipeIndicator.rect.height * 0.5f;
        localPosition.x = Mathf.Clamp(
            localPosition.x,
            bounds.xMin + halfWidth,
            bounds.xMax - halfWidth
        );
        localPosition.y = Mathf.Clamp(
            localPosition.y,
            bounds.yMin + halfHeight,
            bounds.yMax - halfHeight
        );

        swipeIndicator.anchoredPosition = localPosition;
    }

    private void UpdateDepth(Vector2 localPosition)
    {
        Rect bounds = touchArea.rect;
        float verticalPosition = Mathf.InverseLerp(
            bounds.yMin,
            bounds.yMax,
            localPosition.y
        );
        Depth = Mathf.Lerp(-1f, 1f, verticalPosition);
    }

    private void UpdateReadout()
    {
        if (powerReadout == null)
            return;

        float displayedPower = Power;
        if (isTracking && verticalTravel >= MinimumPowerGestureDistance)
        {
            displayedPower = Mathf.InverseLerp(
                minimumSwipeSpeed,
                maximumSwipeSpeed,
                AverageSwipeSpeed
            );
        }

        int depthPercent = Mathf.RoundToInt((Depth + 1f) * 50f);
        int powerPercent = Mathf.RoundToInt(displayedPower * 100f);
        powerReadout.text =
            $"Profundidade: {depthPercent}%  |  Potência: {powerPercent}%";
    }
}
