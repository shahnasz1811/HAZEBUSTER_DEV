using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HazeBuster.Editor
{
    /// <summary>
    /// Makes the Play button in the Unity Editor start the game on the MAIN MENU, whichever scene is open,
    /// the same way a built game does. Also makes sure MainMenu is the first scene in the Build Profiles list.
    ///
    /// Runs by itself whenever Unity reloads scripts. Switch it off with HazeBuster > Play From Main Menu
    /// (a tick shows it is on) when you want Play to start in the scene you are editing, for example to test
    /// the game scene directly. The game then uses the save slot that was selected last on the menu.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromMainMenu
    {
        private const string MenuPath = "HazeBuster/Play From Main Menu";
        private const string PrefKey = "HazeBuster_PlayFromMainMenu";
        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

        static PlayFromMainMenu()
        {
            // Wait until the editor has finished loading before touching editor and project settings.
            EditorApplication.delayCall += Apply;
        }

        private static bool Enabled
        {
            get { return EditorPrefs.GetBool(PrefKey, true); }
            set { EditorPrefs.SetBool(PrefKey, value); }
        }

        [MenuItem(MenuPath, false, 100)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Apply();
            Debug.Log("[HAZEBUSTER] Play From Main Menu is " + (Enabled ? "ON: Play starts on the main menu." : "OFF: Play starts in the open scene."));
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static void Apply()
        {
            SceneAsset menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath);
            if (menu == null)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            EnsureMenuIsFirstInBuild();
            EditorSceneManager.playModeStartScene = Enabled ? menu : null;
        }

        /// <summary>A built game opens on the first scene of this list, so the menu must be first.</summary>
        private static void EnsureMenuIsFirstInBuild()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Length > 0 && scenes[0].path == MenuScenePath && scenes[0].enabled) return;

            System.Collections.Generic.List<EditorBuildSettingsScene> fixedList = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            fixedList.Add(new EditorBuildSettingsScene(MenuScenePath, true));
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path != MenuScenePath)
                {
                    fixedList.Add(scenes[i]);
                }
            }
            EditorBuildSettings.scenes = fixedList.ToArray();
            Debug.Log("[HAZEBUSTER] MainMenu was moved to the top of the Build Profiles scene list, so a built game opens on it.");
        }
    }
}
