using System;
using System.IO;
using UnityEngine;

namespace NepalTrek.Trekking
{
    /// <summary>
    /// Mountain photography system that captures real screenshots of Nepal vistas
    /// into persistent local storage and notifies the HUD.
    /// </summary>
    public class PhotographySystem : MonoBehaviour
    {
        public int PhotosTaken { get; private set; }
        public event Action<string> OnPhotoCaptured;

        public void CapturePhoto(float altitudeMeters)
        {
            string folder = Path.Combine(Application.persistentDataPath, "NepalTrekPhotos");
            Directory.CreateDirectory(folder);

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"NepalTrek_{Mathf.RoundToInt(altitudeMeters)}m_{timestamp}.png";
            string fullPath = Path.Combine(folder, fileName);

            ScreenCapture.CaptureScreenshot(fullPath);
            PhotosTaken++;
            OnPhotoCaptured?.Invoke($"Photo saved ({PhotosTaken}): {fileName}");
        }
    }
}
