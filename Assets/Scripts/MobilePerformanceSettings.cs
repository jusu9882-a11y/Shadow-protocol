using UnityEngine;

namespace ShadowProtocol
{
    public sealed class MobilePerformanceSettings : MonoBehaviour
    {
        [SerializeField, Min(15)] private int lowMemoryFrameRate = 30;
        [SerializeField, Min(30)] private int standardFrameRate = 60;
        [SerializeField, Min(2048)] private int lowMemoryThresholdMb = 4096;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            bool lowMemoryDevice = SystemInfo.systemMemorySize > 0 &&
                                   SystemInfo.systemMemorySize <= lowMemoryThresholdMb;

            Application.targetFrameRate = lowMemoryDevice
                ? lowMemoryFrameRate
                : standardFrameRate;

            if (lowMemoryDevice)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.antiAliasing = 0;
                QualitySettings.pixelLightCount = 1;
            }
        }
    }
}
