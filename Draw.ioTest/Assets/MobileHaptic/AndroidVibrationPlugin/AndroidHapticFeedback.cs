using UnityEngine;

/// <summary>
/// Android haptic feedback, mirroring iOSHapticFeedback's enum + Trigger structure.
/// Android only offers duration/pattern vibration, so each type maps to a duration in ms.
/// </summary>
public static class AndroidHapticFeedback
{
    public enum AndroidFeedbackType
    {
        SelectionChange,
        ImpactLight,
        ImpactMedium,
        ImpactHeavy,
        Success,
        Warning,
        Failure,
        None
    }

    private static readonly long[] s_VibrationDurations =
    {
        10L,  // SelectionChange
        20L,  // ImpactLight
        35L,  // ImpactMedium
        60L,  // ImpactHeavy
        30L,  // Success
        45L,  // Warning
        80L,  // Failure
        0L    // None
    };

    public static void Trigger(AndroidFeedbackType type)
    {
        long duration = s_VibrationDurations[(int)type];
        if (duration <= 0L)
            return;

        AndroidVibration.Vibrate(duration);
    }
}
