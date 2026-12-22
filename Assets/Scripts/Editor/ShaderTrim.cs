using System;
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace Why.EditorTools
{
    /// <summary>
    /// Leaves out of a build the shaders of Unity's own terrain, which the editor adds to every player although nothing here
    /// draws with them. What URP itself leaves out is set in Assets/UniversalRenderPipelineGlobalSettings.asset; there it
    /// looks at the project's volume profiles for the effects in use, and as the app makes its own at runtime
    /// (GraphRoot.SetupPostProcessing), Assets/Settings/WhyPost.asset (desktop) and WhyPostXr.asset (headset) stand for them:
    /// an effect added there has to be added to them too, or a build draws without it.
    /// </summary>
    public sealed class ShaderTrim : IPreprocessShaders
    {
        static readonly string[] unused = { "Nature/Terrain/", "Hidden/TerrainEngine/", "Hidden/Nature/Terrain/" };

        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (Array.Exists(unused, u => shader.name.StartsWith(u, StringComparison.Ordinal))) data.Clear();
        }
    }
}
