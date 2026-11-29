using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Tools → Cloud Strike → Capture Juice Look: әр деңгейден FX ON / FX OFF скриншот (Logs/SmokeTest/look_*.png).
// Түсті тексеру үшін (Bloom платформаны ағартып жібермей ме). Edit Mode-та, ойынды қоспай.
public static class JuiceLookCapture
{
    static readonly string[] Levels =
    {
        "Assets/Scenes/Level1_Outpost.unity", "Assets/Scenes/Level2_SkyIslands.unity",
        "Assets/Scenes/Level3_SpikeBridge.unity", "Assets/Scenes/Level4_BossArena.unity",
    };

    [MenuItem("Tools/Cloud Strike/Capture Juice Look")]
    public static void Run()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/SmokeTest"));
        Directory.CreateDirectory(dir);
        foreach (string path in Levels)
        {
            EditorSceneManager.OpenScene(path);
            Camera cam = Camera.main;
            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow != null && follow.target != null)
            {
                // ойындағыдай: кейіпкердің артында, иық үстінде
                Transform t = follow.target;
                Quaternion rot = Quaternion.Euler(follow.defaultPitch + 6f, t.eulerAngles.y, 0f);
                cam.transform.SetPositionAndRotation(t.position + Vector3.up * follow.pivotHeight + rot * (follow.shoulderOffset + Vector3.back * (follow.followDistance + 2f)), rot);
            }
            Volume v = Object.FindAnyObjectByType<JuiceVolume>().GetComponent<Volume>();
            string name = Path.GetFileNameWithoutExtension(path);
            v.weight = 1f; Shot(cam, Path.Combine(dir, $"look_{name}_on.png"));
            v.weight = 0f; Shot(cam, Path.Combine(dir, $"look_{name}_off.png"));
            v.weight = 1f;
        }
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Shot(Camera cam, string file)
    {
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
