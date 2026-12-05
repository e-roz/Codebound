using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Codebound.Editor
{
    // Batchmode screenshots for the progress report. Run (editor must be closed, no -nographics):
    //   Unity.exe -batchmode -projectPath <project> -executeMethod Codebound.Editor.ScreenshotTool.Begin -logFile shots.log
    // It enters Play mode, drives the menu, renders the camera to a texture and writes PNGs.
    // Play mode reloads the C# domain, so progress is stored in SessionState (static fields would be lost).
    [InitializeOnLoad]
    public static class ScreenshotTool
    {
        const string StepKey = "ShotStep";
        const string OutDir = @"F:\UnityGames\CODEBOUND\Report\Screenshots";
        const int Width = 1920, Height = 1080;

        static int _waitFrames;

        static ScreenshotTool()
        {
            if (SessionState.GetInt(StepKey, -1) >= 0)
                EditorApplication.update += Tick;
        }

        public static void Begin()
        {
            Directory.CreateDirectory(OutDir);
            SessionState.SetInt(StepKey, 0);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (_waitFrames-- > 0) return;

            try
            {
                var step = SessionState.GetInt(StepKey, 0);
                _waitFrames = 15; // let layout and fonts settle before each capture
                switch (step)
                {
                    case 0: Capture("1_Title_Screen"); break;
                    case 1: Show("NameLook"); break;
                    case 2: Capture("2_Character_Customization"); break;
                    case 3: ClickSkin(4); break;
                    case 4: Capture("3_Skin_Color_Choice"); break;
                    case 5: ClickSkin(2); GiveTemporarySave(2); Show("KeepWings"); break;
                    case 6: Capture("4_Keep_Map_Wings"); break;
                    case 7: ClickFirstButtonIn("_keepWingsPanel"); break;
                    case 8: Capture("5_Keep_Map_Rooms"); break;
                    case 9: SceneManager.LoadScene("Room"); _waitFrames = 60; break;
                    case 10: Capture("6_Room_Gameplay"); break;
                    default: Finish(0); return;
                }
                SessionState.SetInt(StepKey, step + 1);
            }
            catch (Exception e)
            {
                Debug.LogError("ScreenshotTool failed: " + e);
                Finish(1);
            }
        }

        static void Finish(int code)
        {
            SessionState.SetInt(StepKey, -1);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(code);
        }

        static Component Find(string typeName)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => a.GetTypes())
                .First(t => t.Name == typeName);
            return (Component)UnityEngine.Object.FindObjectOfType(type);
        }

        static object GetField(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);

        // Drive the menu through its own navigator so the real panels activate.
        static void Show(string screenName)
        {
            var menu = Find("MainMenuController");
            var navigator = GetField(menu, "_navigator");
            var screenType = navigator.GetType().Assembly.GetTypes().First(t => t.Name == "MenuScreen");
            navigator.GetType().GetMethod("Show").Invoke(navigator, new[] { Enum.Parse(screenType, screenName) });
        }

        // The Keep Map reads the in-memory save. We set one on the controller only; nothing is written to disk.
        static void GiveTemporarySave(int skinId)
        {
            var menu = Find("MainMenuController");
            var saveType = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => a.GetTypes())
                .First(t => t.Name == "PlayerSave");
            var save = Activator.CreateInstance(saveType);
            saveType.GetField("playerName").SetValue(save, "Thea");
            saveType.GetField("lookId").SetValue(save, 1);
            saveType.GetField("skinId").SetValue(save, skinId);
            menu.GetType().GetField("_save", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menu, save);
        }

        static void ClickSkin(int index)
        {
            var panel = Find("NameLookPanelController");
            ((Button[])GetField(panel, "_skinButtons"))[index].onClick.Invoke();
        }

        static void ClickFirstButtonIn(string panelField)
        {
            var panel = (GameObject)GetField(Find("MainMenuController"), panelField);
            panel.GetComponentsInChildren<Button>().First(b => b.interactable).onClick.Invoke();
        }

        // Overlay canvases are not drawn by cameras, so switch them to camera mode for the capture.
        static void Capture(string fileName)
        {
            var cam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            foreach (var canvas in UnityEngine.Object.FindObjectsOfType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }
            Canvas.ForceUpdateCanvases();

            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = previous;

            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OutDir, fileName + ".png"), tex.EncodeToPNG());
            Debug.Log("Saved screenshot " + fileName);
        }
    }
}
