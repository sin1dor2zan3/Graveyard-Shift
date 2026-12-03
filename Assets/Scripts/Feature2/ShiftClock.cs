using TMPro;
using UnityEngine;

public class ShiftClock : MonoBehaviour
{
    [SerializeField] private Transform hourHand;
    [SerializeField] private Transform minuteHand;
    [SerializeField] private TMP_Text nightText;

    [Header("Endless Stats")]
    [SerializeField] private GameObject endlessStatsPanel;
    [SerializeField] private TMP_Text endlessStatsText;

    [Tooltip("Adjust if the hand artwork does not point up at zero rotation.")]
    [SerializeField] private float hourRotationOffset;

    [SerializeField] private float minuteRotationOffset;

    [SerializeField, Min(1f)]
    private float secondsPerMinuteHandRevolution = 60f;

    private float minuteAngle;

    private void Update()
    {
        bool endless = EndlessRun.IsActive;

        if (endlessStatsPanel != null &&
            endlessStatsPanel.activeSelf != endless)
        {
            endlessStatsPanel.SetActive(endless);
        }

        ShiftController shift = ShiftController.Instance;

        if (shift == null || shift.NightNumber < 1)
            return;

        int completed =
            shift.SuccessfulOrders + shift.FailedOrders;

        if (nightText != null)
        {
            nightText.text = endless
                ? "Endless"
                : $"Night {shift.NightNumber}";
        }

        if (endless && endlessStatsText != null)
        {
            endlessStatsText.text =
                $"Order: {shift.CurrentOrderNumber}    Score: {EndlessRun.Score}\n" +
                $"Failures: {EndlessRun.Failures} / {EndlessRun.FailureLimit}";
        }

        float hours = endless
            ? completed % 12
            : 6f * Mathf.Clamp01(
                completed / (float)Mathf.Max(1, shift.OrderCount));

        if (hourHand != null)
        {
            hourHand.localRotation = Quaternion.Euler(
                0f,
                0f,
                hourRotationOffset - hours * 30f);
        }

        if (minuteHand != null)
        {
            bool finished = endless
                ? EndlessRun.HasEnded
                : completed >= shift.OrderCount;

            if (!PauseMenu.IsPaused && !finished)
            {
                minuteAngle = Mathf.Repeat(
                    minuteAngle +
                    360f /
                    Mathf.Max(1f, secondsPerMinuteHandRevolution) *
                    Time.deltaTime,
                    360f);
            }

            minuteHand.localRotation = Quaternion.Euler(
                0f,
                0f,
                minuteRotationOffset - minuteAngle);
        }
    }
}