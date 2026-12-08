using BalloonParty.Configuration;
using BalloonParty.Shared.Quality;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Shared
{
    /// <summary>
    ///     Auto's pick for a device, from the settings class's own defaults (the shipped asset is checked in
    ///     <see cref="ShippedGraphicsQualityTests" />): the GPU picks it, and little memory or no Vulkan keep it lower.
    /// </summary>
    [TestFixture]
    public class GraphicsQualityDetectionTests
    {
        private const int Plenty = 12000;

        private GraphicsQualitySettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<GraphicsQualitySettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
        }

        [TestCase("Mali-G715", (int)GraphicsQuality.High)]
        [TestCase("Adreno (TM) 750", (int)GraphicsQuality.High)]
        [TestCase("Adreno (TM) 830", (int)GraphicsQuality.High)]
        [TestCase("Xclipse 940", (int)GraphicsQuality.High)]
        [TestCase("Mali-G1-Ultra MC12", (int)GraphicsQuality.High)]
        [TestCase("Mali-G715-Immortalis MC11", (int)GraphicsQuality.High)]
        [TestCase("Adreno (TM) 810", (int)GraphicsQuality.Medium)]
        [TestCase("Mali-G1-Pro MC6", (int)GraphicsQuality.Medium)]
        [TestCase("Mali-G78", (int)GraphicsQuality.Medium)]
        [TestCase("Adreno (TM) 650", (int)GraphicsQuality.Medium)]
        [TestCase("Mali-G610 MC6", (int)GraphicsQuality.Medium)]
        [TestCase("Adreno (TM) 610", (int)GraphicsQuality.Low)]
        [TestCase("Mali-G57 MC2", (int)GraphicsQuality.Low)]
        [TestCase("Mali-G52", (int)GraphicsQuality.Low)]
        [TestCase("PowerVR Rogue GE8320", (int)GraphicsQuality.Low)]
        [TestCase("Mali-T880", (int)GraphicsQuality.Low)]
        public void APhone_IsPickedByItsGpu(string gpu, int expected)
        {
            Assert.That(Pick(gpu, Plenty), Is.EqualTo((GraphicsQuality)expected));
        }

        [TestCase("Some Future GPU 9")]
        [TestCase("PowerVR D-Series DXT-48-1536")]
        public void AnUnknownGpu_GetsTheUnknownQuality(string gpu)
        {
            Assert.That(Pick(gpu, Plenty), Is.EqualTo(_settings.UnknownGpu));
        }

        [Test]
        public void NotAPhone_IsHigh_WhateverItsGpu()
        {
            var desktop = new DeviceProfile(false, "Mali-G52", 2000, true);

            Assert.That(GraphicsQualityDetection.Pick(desktop, _settings), Is.EqualTo(GraphicsQuality.High));
        }

        [Test]
        public void LittleMemory_IsLow_EvenOnAFastGpu()
        {
            Assert.That(Pick("Adreno (TM) 740", _settings.LowBelowMemoryMb - 1), Is.EqualTo(GraphicsQuality.Low));
        }

        [Test]
        public void SomeMemory_IsAtMostMedium()
        {
            var memory = _settings.HighFromMemoryMb - 1;

            Assert.That(Pick("Adreno (TM) 740", memory), Is.EqualTo(GraphicsQuality.Medium));
            Assert.That(Pick("Adreno (TM) 610", memory), Is.EqualTo(GraphicsQuality.Low), "never raised");
        }

        [Test]
        public void UnknownMemory_LeavesTheGpusPick()
        {
            Assert.That(Pick("Adreno (TM) 740", 0), Is.EqualTo(GraphicsQuality.High));
        }

        [Test]
        public void NoVulkan_IsAtMostTheFallbackCap()
        {
            var gles = new DeviceProfile(true, "Adreno (TM) 740", Plenty, true);

            Assert.That(GraphicsQualityDetection.Pick(gles, _settings), Is.EqualTo(_settings.FallbackApiCap));
        }

        [TestCase("Adreno (TM) 740", "Adreno", 740)]
        [TestCase("Mali-G715-Immortalis MC11", "Mali-G", 715)]
        [TestCase("Mali-G", "Mali-G", -1)]
        public void TheModel_IsTheFirstNumberAfterTheFamily(string gpu, string family, int model)
        {
            Assert.That(GraphicsQualityDetection.ModelAfter(gpu, gpu.IndexOf(family) + family.Length),
                Is.EqualTo(model));
        }

        [Test]
        public void TheFamily_IsMatchedInAnyCase()
        {
            Assert.That(Pick("ADRENO (TM) 750", Plenty), Is.EqualTo(GraphicsQuality.High));
        }

        private GraphicsQuality Pick(string gpu, int memoryMb)
        {
            return GraphicsQualityDetection.Pick(new DeviceProfile(true, gpu, memoryMb, false), _settings);
        }
    }
}
