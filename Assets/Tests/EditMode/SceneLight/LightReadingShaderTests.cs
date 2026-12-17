using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BalloonParty.Tests.SceneLight
{
    // Every game shader that reads the light gets its uniforms and functions from a package, through the names that
    // Include/SceneLight.cginc gives them. One that is missing there turns whatever the shader draws magenta, and no
    // C# build says so. Each is compiled twice: as it is with no keyword set, and with every keyword it declares on,
    // since the code that reads the light sits behind some of them (_SHADOW_ON, _CLOUD_FADE_ON, ...).
    [TestFixture]
    public class LightReadingShaderTests
    {
        private const string ShaderFolder = "Assets/Shaders/BalloonParty";

        private static readonly string[] Roots = { "SceneLight.cginc", "com.baiyuandian.bouncelight2d" };

        private static readonly Regex KeywordPragma =
            new(@"#pragma\s+(?:multi_compile|shader_feature)(?:_local|_fragment|_vertex)*\s+(?<words>[^\r\n]+)");

        [TestCaseSource(nameof(ShadersThatReadTheLight))]
        public void AShaderThatReadsTheLight_Compiles(string path, bool withKeywords)
        {
            Assume.That(LightPictures.CanDraw, "needs a graphics device");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            var material = new Material(shader);
            try
            {
                if (withKeywords)
                {
                    foreach (var keyword in KeywordsOf(path))
                    {
                        material.EnableKeyword(keyword);
                    }
                }

                // A result kept from an earlier compile would show no errors for a shader that has some.
                ShaderUtil.ClearShaderMessages(shader);
                for (var pass = 0; pass < material.passCount; pass++)
                {
                    ShaderUtil.CompilePass(material, pass, true);
                }

                var errors = ShaderUtil.GetShaderMessages(shader)
                    .Where(message => message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                    .Select(message => $"{message.file}({message.line}): {message.message}");
                Assert.That(errors, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        private static IEnumerable<TestCaseData> ShadersThatReadTheLight()
        {
            // A shader reaches the light through any include that reaches it, not only by naming it itself.
            var reaching = new HashSet<string>(Roots);
            var includes = Directory.GetFiles(ShaderFolder, "*.*", SearchOption.AllDirectories)
                .Where(path => path.EndsWith(".cginc") || path.EndsWith(".hlsl"))
                .ToDictionary(path => Path.GetFileName(path), path => File.ReadAllText(path));
            bool grew;
            do
            {
                grew = false;
                foreach (var include in includes.Where(pair => !reaching.Contains(pair.Key)))
                {
                    if (reaching.Any(include.Value.Contains))
                    {
                        reaching.Add(include.Key);
                        grew = true;
                    }
                }
            }
            while (grew);

            return Directory.GetFiles(ShaderFolder, "*.shader", SearchOption.AllDirectories)
                .Where(path => reaching.Any(File.ReadAllText(path).Contains))
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path)
                .SelectMany(path => new[]
                {
                    new TestCaseData(path, false).SetName($"{path}_NoKeywords"),
                    new TestCaseData(path, true).SetName($"{path}_EveryKeywordOn")
                });
        }

        private static IEnumerable<string> KeywordsOf(string path)
        {
            return KeywordPragma.Matches(File.ReadAllText(path))
                .SelectMany(match => match.Groups["words"].Value.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries))
                .Where(word => word.Trim('_').Length > 0 && !word.StartsWith("//"))
                .Distinct();
        }
    }
}
