#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Vertigo.UI;

namespace Vertigo.Tests.PlayMode
{
    // Plays the real scene, wired by GameBootstrapper, by clicking its buttons. Any error logged on the way fails the test.
    public class GameSceneTests
    {
        #region Constants

        private const string SCENE_PATH = "Assets/_Project/Scenes/GameScene.unity";
        private const float START_TIMEOUT_SECONDS = 10f;
        private const float SPIN_TIMEOUT_SECONDS = 10f;
        private const float FAST_TIME_SCALE = 10f;
        private const int MAX_SPINS = 300;

        #endregion

        #region Fields

        private Button _spin;
        private Button _leave;
        private GameObject _bombPopup;
        private GameObject _collectPopup;
        private Button _restart;
        private Button _playAgain;

        #endregion

        #region Setup

        [TearDown]
        public void RestoreTimeScale()
        {
            Time.timeScale = 1f;
        }

        #endregion

        #region Tests

        [UnityTest]
        public IEnumerator GameScene_Starts_ThenPlaysABombAndACollect()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(SCENE_PATH, new LoadSceneParameters(LoadSceneMode.Single));
            FindButtonsAndPopups();

            float waitStart = Time.realtimeSinceStartup;
            while (!_spin.interactable && Time.realtimeSinceStartup - waitStart < START_TIMEOUT_SECONDS)
            {
                yield return null;
            }

            AssertSceneIsWhole();
            Assert.IsTrue(_spin.interactable, "Spin is not available after the start.");
            Assert.IsFalse(_leave.interactable, "Leave is available on zone 1, a normal zone.");
            Assert.IsFalse(_bombPopup.activeSelf || _collectPopup.activeSelf, "A popup is open at the start.");

            Time.timeScale = FAST_TIME_SCALE;
            bool hasBusted = false;
            bool hasCollected = false;
            int spinCount = 0;
            while ((!hasBusted || !hasCollected) && spinCount < MAX_SPINS)
            {
                if (!hasCollected && _leave.interactable)
                {
                    yield return LeaveAndPlayAgain();
                    hasCollected = true;
                    continue;
                }

                yield return SpinOnce();
                spinCount++;

                if (_bombPopup.activeSelf)
                {
                    yield return RestartAfterBomb();
                    hasBusted = true;
                }
            }

            Assert.IsTrue(hasBusted, $"No bomb in {spinCount} spins.");
            Assert.IsTrue(hasCollected, $"No safe zone reached in {spinCount} spins.");
        }

        #endregion

        #region Private Methods

        private void FindButtonsAndPopups()
        {
            _spin = Object.FindObjectsOfType<SpinButtonView>(true).Single().GetComponent<Button>();
            _leave = Object.FindObjectsOfType<LeaveButtonView>(true).Single().GetComponent<Button>();
            _bombPopup = Object.FindObjectsOfType<BombPopup>(true).Single().gameObject;
            _collectPopup = Object.FindObjectsOfType<CollectPopup>(true).Single().gameObject;
            _restart = _bombPopup.GetComponentsInChildren<RestartButtonView>(true).Single().GetComponent<Button>();
            _playAgain = _collectPopup.GetComponentsInChildren<RestartButtonView>(true).Single().GetComponent<Button>();
        }

        private static void AssertSceneIsWhole()
        {
            Component[] components = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Component>(true))
                .ToArray();
            Assert.IsFalse(components.Any(component => !component), "A component's script is missing.");

            TMP_Text[] texts = components.OfType<TMP_Text>().ToArray();
            Assert.IsFalse(texts.Any(text => !text.font), "A text has no font.");

            // The move to Unity 2021 once turned wrapping off on every text. Only SPIN is meant to stay on one line.
            string[] unwrapped = texts.Where(text => !text.enableWordWrapping).Select(text => text.name).ToArray();
            CollectionAssert.AreEqual(new[] { "ui_text_spin" }, unwrapped, "Texts without wrapping.");
        }

        private IEnumerator SpinOnce()
        {
            _spin.onClick.Invoke();

            float waitStart = Time.realtimeSinceStartup;
            while (!_spin.interactable && !_bombPopup.activeSelf && Time.realtimeSinceStartup - waitStart < SPIN_TIMEOUT_SECONDS)
            {
                yield return null;
            }

            Assert.IsTrue(_spin.interactable || _bombPopup.activeSelf, "The spin never finished.");
        }

        private IEnumerator RestartAfterBomb()
        {
            yield return null;
            Assert.IsTrue(_restart.interactable, "Restart is not available on the bomb popup.");
            Assert.IsFalse(_spin.interactable, "Spin is available after a bomb.");

            _restart.onClick.Invoke();
            yield return null;
            Assert.IsFalse(_bombPopup.activeSelf, "The bomb popup is still open after Restart.");
            Assert.IsTrue(_spin.interactable, "Spin is not available after Restart.");
        }

        private IEnumerator LeaveAndPlayAgain()
        {
            _leave.onClick.Invoke();
            yield return null;
            Assert.IsTrue(_collectPopup.activeSelf, "The collect popup did not open after Leave.");
            Assert.IsTrue(_playAgain.interactable, "Play Again is not available on the collect popup.");
            Assert.IsFalse(_spin.interactable, "Spin is available after Leave.");

            _playAgain.onClick.Invoke();
            yield return null;
            Assert.IsFalse(_collectPopup.activeSelf, "The collect popup is still open after Play Again.");
            Assert.IsTrue(_spin.interactable, "Spin is not available after Play Again.");
            Assert.IsFalse(_leave.interactable, "Leave is available on zone 1 after Play Again.");
        }

        #endregion
    }
}
#endif
