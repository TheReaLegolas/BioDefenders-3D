using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Saves a text file for the user. In the web build the browser downloads it
    /// (through Plugins/WebGL/FileDownload.jslib); in the editor it goes to the Exports folder next to the saved data.
    /// </summary>
    public static class FileDownload
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PC_DownloadFile(string fileName, string text);
#endif

        /// <summary>Last place a file was saved (editor/desktop only), for the UI to show.</summary>
        public static string LastSavedPath { get; private set; } = "";

        public static void Save(string fileName, string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PC_DownloadFile(fileName, text);
            LastSavedPath = "your Downloads folder";
#else
            var dir = Path.Combine(Application.persistentDataPath, "Exports");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, fileName);
            File.WriteAllText(path, text);
            LastSavedPath = path;
            Debug.Log("Saved results to " + path);
            Application.OpenURL("file://" + dir);
#endif
        }
    }
}
