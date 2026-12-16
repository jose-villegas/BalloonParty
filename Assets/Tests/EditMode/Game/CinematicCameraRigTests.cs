using System.Reflection;
using BalloonParty.Configuration;
using BalloonParty.Display;
using BalloonParty.Game.Cinematics;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Game
{
    [TestFixture]
    public class CinematicCameraRigTests
    {
        private GameObject _host;
        private Camera _camera;
        private IGameDisplayConfiguration _display;
        private CinematicCameraRig _rig;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("Rig");
            _camera = _host.AddComponent<Camera>();
            _camera.orthographic = true;
            _display = Substitute.For<IGameDisplayConfiguration>();

            var view = _host.AddComponent<CinematicCameraView>();
            Set(view, "_camera", _camera);
            var controller = _host.AddComponent<OrthogonalSizeCameraController>();
            Set(controller, "_camera", _camera);
            Set(controller, "_displayConfig", _display);
            _rig = new CinematicCameraRig(view, controller);
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
            Object.DestroyImmediate(_host);
        }

        // A foldable opened since the last cinematic: the next one must not bring the old screen's size back.
        [Test]
        public void Restore_AfterTheScreenChangedShape_FitsTheNewOne()
        {
            _display.GetOrthogonalSize().Returns(6f);
            _camera.orthographicSize = 6f;
            typeof(CinematicCameraRig).GetMethod("CaptureBaseState", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(_rig, null);

            _display.GetOrthogonalSize().Returns(4.8f);
            _rig.Restore();

            Assert.That(_camera.orthographicSize, Is.EqualTo(4.8f));
        }

        private static void Set(object target, string field, object value)
        {
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);
        }
    }
}
