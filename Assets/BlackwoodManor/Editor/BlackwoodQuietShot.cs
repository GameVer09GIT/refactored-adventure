using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blackwood.EditorTools
{
    /// <summary>
    /// Chụp ảnh kiểm tra "lặng lẽ" trong scene đang mở (không Play, không hiện cửa sổ): camera tạm + RenderTexture,
    /// ánh sáng môi trường phẳng và tắt sương để soi chi tiết; chụp xong mở lại scene từ đĩa để bỏ mọi thay đổi tạm.
    /// Ảnh ở Temp/Blackwood/&lt;tên&gt;.png.
    /// </summary>
    public static class BlackwoodQuietShot
    {
        public struct Shot { public string file; public Vector3 eye, target; public float fov; }

        public static Shot At(string file, Vector3 eye, Vector3 target, float fov = 55f) => new Shot { file = file, eye = eye, target = target, fov = fov };

        /// <summary>Đặt camera lệch <paramref name="offset"/> so với vật tên <paramref name="objectPath"/> (đường dẫn kiểu "A/B/C" hoặc tên).</summary>
        public static Shot Near(string file, string objectPath, Vector3 offset, float fov = 55f, float lookUp = 0.6f)
        {
            var t = FindPath(objectPath);
            var p = t != null ? t.position : Vector3.zero;
            return new Shot { file = file, eye = p + offset, target = p + Vector3.up * lookUp, fov = fov };
        }

        public static Transform FindPath(string path)
        {
            var go = GameObject.Find(path);
            if (go != null) return go.transform;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == path) return t;
            return null;
        }

        public static string Take(IEnumerable<Shot> shots, bool flat = true, int w = 960, int h = 600, bool reopen = true)
        {
            Directory.CreateDirectory("Temp/Blackwood");
            var amb = RenderSettings.ambientMode; var al = RenderSettings.ambientLight; var fog = RenderSettings.fog;
            if (flat) { RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f); RenderSettings.fog = false; }
            var go = new GameObject("TmpShotCam"); var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f; cam.farClipPlane = 250f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.22f, 0.26f);
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var done = new List<string>();
            try
            {
                foreach (var s in shots)
                {
                    cam.fieldOfView = s.fov; go.transform.position = s.eye; go.transform.LookAt(s.target);
                    cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                    File.WriteAllBytes("Temp/Blackwood/" + s.file + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
                    done.Add(s.file);
                }
            }
            finally
            {
                RenderTexture.active = null; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(go);
                RenderSettings.ambientMode = amb; RenderSettings.ambientLight = al; RenderSettings.fog = fog;
                if (reopen && !EditorApplication.isPlaying) { var sc = EditorSceneManager.GetActiveScene(); if (!string.IsNullOrEmpty(sc.path)) EditorSceneManager.OpenScene(sc.path); }
            }
            return string.Join(" ", done);
        }
    }
}
