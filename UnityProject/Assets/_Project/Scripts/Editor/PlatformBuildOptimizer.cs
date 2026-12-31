#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace NepalTrek.EditorTools
{
    /// <summary>
    /// Cross-platform build preparation helpers for Android, iOS, and WebGL (Stage 7).
    /// </summary>
    public static class PlatformBuildOptimizer
    {
        [MenuItem("Nepal Trek Adventure/Prepare Build Settings/Android (IL2CPP + ARM64)")]
        public static void PrepareAndroid()
        {
            PlayerSettings.companyName = "NepalTrekStudio";
            PlayerSettings.productName = "Nepal Trek Adventure";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            Debug.Log("[Nepal Trek Adventure] Android build settings configured (IL2CPP, ARM64, API 24+).");
        }

        [MenuItem("Nepal Trek Adventure/Prepare Build Settings/iOS (IL2CPP + Metal)")]
        public static void PrepareIOS()
        {
            PlayerSettings.companyName = "NepalTrekStudio";
            PlayerSettings.productName = "Nepal Trek Adventure";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "14.0";
            PlayerSettings.iOS.microphoneUsageDescription = "Used for proximity and group voice chat with nearby trekkers.";
            Debug.Log("[Nepal Trek Adventure] iOS build settings configured (IL2CPP, iOS 14+, Microphone usage description).");
        }

        [MenuItem("Nepal Trek Adventure/Prepare Build Settings/WebGL (Brotli Compression)")]
        public static void PrepareWebGL()
        {
            PlayerSettings.companyName = "NepalTrekStudio";
            PlayerSettings.productName = "Nepal Trek Adventure";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            Debug.Log("[Nepal Trek Adventure] WebGL build settings configured (Brotli + decompression fallback).");
        }
    }
}
#endif
