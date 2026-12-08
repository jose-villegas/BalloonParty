using UnityEngine;
using UnityEngine.Rendering;

namespace BalloonParty.Shared.Quality
{
    /// <summary>What <see cref="GraphicsQualityDetection" /> reads of a device to pick its quality.</summary>
    internal readonly struct DeviceProfile
    {
        /// <summary>A phone or tablet. Anything else (the Editor, a desktop) is High.</summary>
        public bool IsMobile { get; }

        /// <summary>The GPU's name as the driver gives it, such as "Mali-G715" or "Adreno (TM) 740".</summary>
        public string GpuName { get; }

        /// <summary>The device's memory in megabytes, or 0 when it isn't known.</summary>
        public int MemoryMb { get; }

        /// <summary>
        ///     The game runs on OpenGL ES, which it falls back to when the device has no Vulkan or a driver Unity
        ///     won't run Vulkan on: an older or cheaper device either way.
        /// </summary>
        public bool FallbackApi { get; }

        public DeviceProfile(bool isMobile, string gpuName, int memoryMb, bool fallbackApi)
        {
            IsMobile = isMobile;
            GpuName = gpuName ?? string.Empty;
            MemoryMb = memoryMb;
            FallbackApi = fallbackApi;
        }

        public static DeviceProfile Current()
        {
            return new DeviceProfile(
                Application.isMobilePlatform,
                SystemInfo.graphicsDeviceName,
                SystemInfo.systemMemorySize,
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES3);
        }

        public override string ToString()
        {
            return $"{GpuName}, {MemoryMb} MB{(FallbackApi ? ", OpenGL ES" : string.Empty)}" +
                   $"{(IsMobile ? string.Empty : ", not mobile")}";
        }
    }
}
