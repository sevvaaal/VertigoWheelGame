using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vertigo.Tests.EditMode
{
    public class AndroidPlayerSettingsTests
    {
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

        #endregion
    }
}
