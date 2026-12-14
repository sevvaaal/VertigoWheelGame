using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vertigo.Tests.EditMode
{
    public class AndroidPlayerSettingsTests
    {
        #region Constants

        private const string PROJECT_SETTINGS_PATH = "ProjectSettings/ProjectSettings.asset";

        #endregion

        #region Tests

        // Without it Android letterboxes the game in split screen, on foldables and whenever the display size changes.
        [Test]
        public void Android_WindowIsResizable()
        {
            Assert.IsTrue(PlayerSettings.Android.resizableWindow, "The Android window is not resizable.");
        }

        [Test]
        public void Android_RotatesBetweenTheTwoLandscapeSidesOnly()
        {
            Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft, "Landscape left is not allowed.");
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight, "Landscape right is not allowed.");
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait, "Portrait is allowed.");
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown, "Portrait upside down is allowed.");
        }

        [Test]
        public void Android_BuildsWithIl2CppForArm64()
        {
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android));
            Assert.IsTrue((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "ARM64 is not a target.");
        }

        // The Android emulator on macOS shows a blank screen with Vulkan first.
        [Test]
        public void Android_UsesOpenGLES3BeforeVulkan()
        {
            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android), "Android uses the default graphics APIs.");

            GraphicsDeviceType[] graphicsApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            Assert.AreEqual(GraphicsDeviceType.OpenGLES3, graphicsApis[0]);
            CollectionAssert.Contains(graphicsApis, GraphicsDeviceType.Vulkan);
        }

        // Prefer External asks for the SD card, which is slower and can be taken out. Automatic leaves it to the phone.
        [Test]
        public void Android_InstallLocationIsAutomatic()
        {
            Assert.AreEqual(AndroidPreferredInstallLocation.Auto, PlayerSettings.Android.preferredInstallLocation);
        }

        // Android ignores this setting, the editor and desktop builds do not. Kept off, as it was before the move to 2021.
        // Read from the file: the test runner itself turns the setting on while tests run.
        [Test]
        public void ProjectSettings_RunInBackgroundIsOff()
        {
            string projectSettings = File.ReadAllText(PROJECT_SETTINGS_PATH);

            StringAssert.Contains("\n  runInBackground: 0\n", projectSettings, "Run In Background is on.");
        }

        #endregion
    }
}
