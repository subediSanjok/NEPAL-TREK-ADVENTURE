using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.Core
{
    /// <summary>
    /// Creates and caches URP Lit materials with safe fallbacks so procedural prototypes
    /// never render magenta regardless of pipeline configuration.
    /// </summary>
    public static class MaterialFactory
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Shader GetLitShader()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;

            s = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (s != null) return s;

            return Shader.Find("Standard");
        }

        public static Material CreateLit(string key, Color color, float smoothness = 0.25f, float metallic = 0f, bool doubleSided = false)
        {
            if (Cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            var mat = new Material(GetLitShader()) { name = key };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (doubleSided && mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);

            Cache[key] = mat;
            return mat;
        }

        public static Material CreateEmissive(string key, Color baseColor, Color emissionColor)
        {
            Material mat = CreateLit(key, baseColor, 0.2f, 0f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionColor);
            return mat;
        }
    }
}
