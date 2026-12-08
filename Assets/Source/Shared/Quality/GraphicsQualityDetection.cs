using System;
using System.Collections.Generic;
using BalloonParty.Configuration;

namespace BalloonParty.Shared.Quality
{
    /// <summary>
    ///     Picks the quality a device gets when the player leaves it on Auto. A device that isn't a phone or tablet is
    ///     High. A phone's GPU picks it by the first rule its family and model fall in, or the quality for an unknown
    ///     GPU; then little memory, or no Vulkan, keeps it lower.
    /// </summary>
    internal static class GraphicsQualityDetection
    {
        public static GraphicsQuality Pick(DeviceProfile device, IGraphicsQualityDetectionSettings settings)
        {
            if (!device.IsMobile)
            {
                return GraphicsQuality.High;
            }

            var quality = ByGpu(device.GpuName, settings.GpuRules) ?? settings.UnknownGpu;
            if (device.MemoryMb > 0 && device.MemoryMb < settings.LowBelowMemoryMb)
            {
                return GraphicsQuality.Low;
            }

            if (device.MemoryMb > 0 && device.MemoryMb < settings.HighFromMemoryMb)
            {
                quality = Lower(quality, GraphicsQuality.Medium);
            }

            if (device.FallbackApi)
            {
                quality = Lower(quality, settings.FallbackApiCap);
            }

            return quality;
        }

        internal static GraphicsQuality? ByGpu(string gpuName, IReadOnlyList<GpuQualityRule> rules)
        {
            if (string.IsNullOrEmpty(gpuName) || rules == null)
            {
                return null;
            }

            foreach (var rule in rules)
            {
                if (string.IsNullOrEmpty(rule.Family))
                {
                    continue;
                }

                var at = gpuName.IndexOf(rule.Family, StringComparison.OrdinalIgnoreCase);
                if (at < 0)
                {
                    continue;
                }

                var model = ModelAfter(gpuName, at + rule.Family.Length);
                if (model >= rule.From && model <= rule.To)
                {
                    return rule.Quality;
                }
            }

            return null;
        }

        // The first run of digits after the family's name, skipping what lies between ("Adreno (TM) 740"), or -1.
        internal static int ModelAfter(string name, int start)
        {
            var i = start;
            while (i < name.Length && !char.IsDigit(name[i]))
            {
                i++;
            }

            if (i == name.Length)
            {
                return -1;
            }

            var model = 0;
            while (i < name.Length && char.IsDigit(name[i]) && model < 100000)
            {
                model = model * 10 + (name[i] - '0');
                i++;
            }

            return model;
        }

        private static GraphicsQuality Lower(GraphicsQuality a, GraphicsQuality b)
        {
            return a < b ? a : b;
        }
    }
}
