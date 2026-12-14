using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vertigo.UI;

namespace Vertigo.Tests.EditMode
{
    // Raycast Target and Maskable cost work on every graphic that has them, so they stay off unless needed.
    public class UIGraphicRulesTests
    {
        #region Constants

        private const string SCENE_PATH = "Assets/_Project/Scenes/GameScene.unity";
        private static readonly string[] PREFAB_FOLDERS = { "Assets/_Project/Prefabs" };

        #endregion

        #region Tests

        // Only buttons and the full-screen popup roots, which block clicks to the game behind them, take clicks.
        [Test]
        public void Graphics_CatchClicksOnlyOnButtonsAndPopupBlockers()
        {
            List<string> offenders = new List<string>();
            foreach ((string source, GameObject root) in GetUIRoots())
            {
                HashSet<Graphic> buttonGraphics = new HashSet<Graphic>(root.GetComponentsInChildren<Selectable>(true)
                    .Select(selectable => selectable.targetGraphic)
                    .Where(graphic => graphic));

                foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
                {
                    bool isNeeded = buttonGraphics.Contains(graphic) || graphic.GetComponent<PopupView>();
                    if (graphic.raycastTarget && !isNeeded)
                    {
                        offenders.Add($"{source}: {graphic.name}");
                    }
                }
            }

            CollectionAssert.IsEmpty(offenders, "Raycast Target is on where nothing is clicked.");
        }

        [Test]
        public void Graphics_AreMaskableOnlyInsideAMask()
        {
            List<string> offenders = new List<string>();
            foreach ((string source, GameObject root) in GetUIRoots())
            {
                foreach (MaskableGraphic graphic in root.GetComponentsInChildren<MaskableGraphic>(true))
                {
                    if (graphic.maskable && !HasMaskAbove(graphic.transform))
                    {
                        offenders.Add($"{source}: {graphic.name}");
                    }
                }
            }

            CollectionAssert.IsEmpty(offenders, "Maskable is on outside any mask.");
        }

        #endregion

        #region Private Methods

        private static IEnumerable<(string Source, GameObject Root)> GetUIRoots()
        {
            foreach (string prefabGuid in AssetDatabase.FindAssets("t:Prefab", PREFAB_FOLDERS))
            {
                string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuid);
                yield return (prefabPath, AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
            }

            // Opened next to whatever is open, and closed again only if this test opened it.
            Scene scene = SceneManager.GetSceneByPath(SCENE_PATH);
            bool wasOpen = scene.isLoaded;
            if (!wasOpen)
            {
                scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Additive);
            }

            try
            {
                foreach (GameObject sceneRoot in scene.GetRootGameObjects())
                {
                    yield return (SCENE_PATH, sceneRoot);
                }
            }
            finally
            {
                if (!wasOpen)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        // A mask clips the graphics below it, not its own.
        private static bool HasMaskAbove(Transform graphicTransform)
        {
            for (Transform parent = graphicTransform.parent; parent; parent = parent.parent)
            {
                if (parent.GetComponent<RectMask2D>() || parent.GetComponent<Mask>())
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
