using System.Linq;
using BalloonParty.Balloon.View;
using BalloonParty.Thrower;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    [TestFixture]
    public class LitSurfaceTests
    {
        private static readonly int Direction = Shader.PropertyToID("_BL2D_MainDirection");
        private static readonly int MainColor = Shader.PropertyToID("_BL2D_MainColor");
        private static readonly int FieldOn = Shader.PropertyToID("_BL2D_FieldOn");

        [Test]
        public void MuzzleContact_FadesInWithTheShaftAndClearsOnRelease()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Thrower/Thrower.prefab");
            var parent = new GameObject();
            parent.SetActive(false);
            try
            {
                var root = Object.Instantiate(prefab, parent.transform);
                var view = root.GetComponent<ThrowerView>();
                var contact = root.transform.Find("Body/MuzzleContact").GetComponent<SpriteRenderer>();
                var lip = root.transform.Find("Body/CaparaceFront").GetComponent<SpriteRenderer>();
                Assert.That(contact.sprite, Is.Not.Null);
                Assert.That(contact.sortingOrder, Is.InRange(8, lip.sortingOrder - 1));
                Assert.That(contact.enabled, Is.False);
                view.SetMuzzleContact(0.5f);
                Assert.That(contact.enabled, Is.False);
                view.SetMuzzleContact(0.9f);
                Assert.That(contact.enabled, Is.True);
                Assert.That(contact.color.a, Is.GreaterThan(0f).And.LessThan(1f));
                view.SetMuzzleContact(1f);
                Assert.That(contact.color.a, Is.EqualTo(1f));
                view.SetMuzzleContact(0f);
                Assert.That(contact.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void OnlyThePointTakesTheGlowTint_AndResetsToOpaqueWhite()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Projectile/Projectile.prefab");
            var body = Object.Instantiate(root.transform.Find("Body").gameObject);
            try
            {
                var shaft = body.transform.Find("Pen").GetComponent<SpriteRenderer>();
                var tip = body.transform.Find("PenTip").GetComponent<SpriteRenderer>();
                var tint = body.GetComponentsInChildren<SpriteColorableRenderer>().Single();
                var lacquer = shaft.color;
                Assert.That(tip.color, Is.EqualTo(Color.white));
                Assert.That(lacquer.r, Is.GreaterThan(lacquer.b));
                tint.SetColor(new Color(0, 0, 1, 0.5f));
                Assert.That(tip.color, Is.EqualTo(Color.blue));
                Assert.That(shaft.color, Is.EqualTo(lacquer));
                tint.SetColor(new Color(1, 1, 1, 0));
                Assert.That(tip.color, Is.EqualTo(Color.white));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [TestCase("Thrower", "CaparaceFront", 0.18f, 0.32f)]
        [TestCase("Projectile", "Pen", -0.2f, 0.32f)]
        [TestCase("Projectile", "PenTip", 0.32f, 0.075f)]
        public void RightLight_StaysOnScreenRightWhenTheSpriteTurns(string prefab, string layer, float row, float offset)
        {
            Assume.That(LightPictures.CanDraw, "needs a graphics device");
            var root = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{prefab}/{prefab}.prefab");
            var renderer = root.transform.Find($"Body/{layer}").GetComponent<SpriteRenderer>();
            var sprite = renderer.sprite;
            var material = new Material(renderer.sharedMaterial) { mainTexture = sprite.texture };
            var mesh = new Mesh
            {
                vertices = sprite.vertices.Select(v => (Vector3)v).ToArray(),
                uv = sprite.uv,
                colors = Enumerable.Repeat(renderer.color, sprite.vertices.Length).ToArray(),
                triangles = sprite.triangles.Select(t => (int)t).ToArray()
            };
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(128, 128, 0, RenderTextureFormat.ARGBHalf);
            var direction = Shader.GetGlobalVector(Direction);
            var color = Shader.GetGlobalColor(MainColor);
            var field = Shader.GetGlobalFloat(FieldOn);
            GL.PushMatrix();
            try
            {
                Shader.SetGlobalVector(Direction, Vector2.right);
                Shader.SetGlobalColor(MainColor, Color.clear);
                Shader.SetGlobalFloat(FieldOn, 0f);
                // Draw in the target's own coordinates even when the editor has no active camera.
                RenderTexture.active = target;
                GL.LoadPixelMatrix(-1f, 1f, -1f, 1f);
                var size = sprite.bounds.size;
                // Bring a cross section of the barrel or hexagonal shaft to the middle of the target.
                var fit = Matrix4x4.TRS(new Vector3(0, -2f * row), Quaternion.identity,
                    new Vector3(2f / size.x, 2f / size.y, 1));
                foreach (var angle in new[] { 0, 180 })
                {
                    GL.Clear(false, true, Color.clear);
                    Assert.That(material.SetPass(0), Is.True);
                    Graphics.DrawMeshNow(mesh, Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * fit);
                    var left = LightPictures.Read(target, 0.5f - offset, 0.5f);
                    var right = LightPictures.Read(target, 0.5f + offset, 0.5f);
                    Assert.That(left.a, Is.EqualTo(1f).Within(0.05f), layer);
                    Assert.That(right.a, Is.EqualTo(1f).Within(0.05f), layer);
                    Assert.That(right.grayscale, Is.GreaterThan(left.grayscale + 0.04f), $"{layer} at {angle}°");
                    if (layer == "PenTip")
                    {
                        Assert.That(right.maxColorComponent, Is.GreaterThan(1f), "The tip should feed bloom.");
                    }
                    else
                    {
                        Assert.That(right.maxColorComponent, Is.LessThanOrEqualTo(1f), layer);
                    }
                }

                if (layer == "PenTip")
                {
                    // A partially tweened red from a real pop. A uniform boost would let the
                    // tonemapper bleach this to pink, even with no local lights.
                    mesh.colors = Enumerable.Repeat(new Color(0.879f, 0.458f, 0.355f), mesh.vertexCount).ToArray();
                    GL.Clear(false, true, Color.clear);
                    Assert.That(material.SetPass(0), Is.True);
                    Graphics.DrawMeshNow(mesh, fit);
                    var red = LightPictures.Read(target, 0.5f + offset, 0.5f);
                    Assert.That(red.r, Is.InRange(1.02f, 1.15f));
                    Assert.That(Mathf.Max(red.g, red.b), Is.LessThan(0.3f));
                }
            }
            finally
            {
                GL.PopMatrix();
                Shader.SetGlobalVector(Direction, direction);
                Shader.SetGlobalColor(MainColor, color);
                Shader.SetGlobalFloat(FieldOn, field);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(material);
            }
        }
    }
}
