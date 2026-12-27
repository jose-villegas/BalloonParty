using System.Runtime.InteropServices;
using BalloonParty.Slots.Actor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.Slots
{
    public class SpeckSweepTests
    {
        private const string Path = "Assets/Shaders/BalloonParty/Scenario/SpeckField.compute";

        [Test]
        public void FirstSweepsAfterIdle_ColourAndMoveExistingSpecksThenClearTheOldPalette()
        {
            Assume.That(SystemInfo.supportsComputeShaders);
            var shader = Object.Instantiate(AssetDatabase.LoadAssetAtPath<ComputeShader>(Path));
            try
            {
                var particles = new SpeckField.Speck[6];
                for (var i = 0; i < particles.Length; i++)
                {
                    particles[i].Position = Vector2.right * (i + 0.5f);
                    particles[i].Lifetime = 3f;
                    particles[i].Heat = 0.5f;
                    particles[i].PaletteIndex = 1f;
                }

                var waves = new SpeckField.RewardSweep[4];
                using var specks = new ComputeBuffer(particles.Length, Marshal.SizeOf<SpeckField.Speck>());
                using var sweeps = new ComputeBuffer(waves.Length, Marshal.SizeOf<SpeckField.RewardSweep>());
                var kernel = shader.FindKernel("Advect");
                shader.SetInt("_Count", particles.Length);
                shader.SetFloat("_DeltaTime", 0.02f);
                shader.SetVector("_RegionSize", new Vector4(20, 20, 0, 0));
                shader.SetVector("_RegionMin", new Vector4(-10, -10, 0, 0));
                shader.SetFloat("_MinLifetime", 3);
                shader.SetFloat("_MaxLifetime", 3);
                shader.SetTexture(kernel, "_DisturbanceTex", Texture2D.blackTexture);
                shader.SetBuffer(kernel, "_Specks", specks);
                shader.SetBuffer(kernel, "_Sweeps", sweeps);
                specks.SetData(particles);
                sweeps.SetData(waves);
                shader.Dispatch(kernel, 1, 1, 1);

                // Three outward fronts and the gold return can coincide with a nuke pulling specks in.
                for (var i = 0; i < 3; i++)
                {
                    waves[i].Origin = new Vector4(0, 0, 2, 0);
                    waves[i].Fronts = new Vector4(i, i + 1, 0, 0);
                }

                waves[0].Tint = new Vector4(1f, 0.04f, 0.075f, waves.Length);
                waves[1].Tint = Color.white;
                waves[2].Tint = new Vector4(1f, 0.65f, 0.16f, 1f);
                waves[2].Fronts = new Vector4(2, 3, 3, 4);
                waves[3].Origin = new Vector4(4.25f, 0, -3, 0);
                waves[3].Fronts = new Vector4(0, 0.5f, 0, 0);
                waves[3].Tint = Color.white;
                sweeps.SetData(waves);
                shader.Dispatch(kernel, 1, 1, 1);
                specks.GetData(particles);
                for (var i = 0; i < 3; i++)
                {
                    Assert.That(particles[i].RewardTint, Is.EqualTo((Vector3)waves[i].Tint));
                    Assert.That(particles[i].Velocity.x, Is.Positive);
                }

                Assert.That(particles[3].RewardTint, Is.EqualTo((Vector3)waves[2].Tint));
                Assert.That(particles[3].Velocity.y, Is.Negative);
                Assert.That(particles[4].RewardTint, Is.EqualTo(Vector3.one));
                Assert.That(particles[4].Velocity.x, Is.Negative);
                Assert.That(particles[5].RewardTint, Is.EqualTo(Vector3.zero));
                Assert.That(particles[5].Velocity, Is.EqualTo(Vector2.zero));
                waves[0].Tint.w = 0;
                sweeps.SetData(waves);
                for (var i = 0; i < 21; i++)
                {
                    shader.Dispatch(kernel, 1, 1, 1);
                }

                specks.GetData(particles);
                Assert.That(particles[0].RewardTint, Is.EqualTo(Vector3.zero));
                Assert.That(particles[0].Heat, Is.Zero);
                Assert.That(particles[0].PaletteIndex, Is.EqualTo(-1f));
            }
            finally
            {
                Object.DestroyImmediate(shader);
            }
        }
    }
}
