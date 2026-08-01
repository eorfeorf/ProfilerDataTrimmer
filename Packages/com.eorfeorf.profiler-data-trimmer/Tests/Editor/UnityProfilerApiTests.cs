using NUnit.Framework;
using Unity.Profiling.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace ProfilerDataTrimmer.Editor.Tests
{
    public sealed class UnityProfilerApiTests
    {
        private const string ToolbarElementName = "profiler-view__toolbar-view-container";
        private const string ChartsElementName = "profiler-view__charts-view-container";

        [Test]
        public void TryInitialize_FindsRequiredProfilerMembers()
        {
            Assert.That(
                UnityProfilerApi.TryInitialize(out var error),
                Is.True,
                error);
        }

        [Test]
        public void ProfilerWindow_ContainsRequiredGuiContainers()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Profiler window UI validation requires a graphics device.");
            }

            var window = EditorWindow.CreateWindow<ProfilerWindow>();
            try
            {
                window.Show();

                var toolbar = window.rootVisualElement.Q<IMGUIContainer>(ToolbarElementName);
                var charts = window.rootVisualElement.Q<IMGUIContainer>(ChartsElementName);

                Assert.That(toolbar, Is.Not.Null);
                Assert.That(toolbar.onGUIHandler, Is.Not.Null);
                Assert.That(charts, Is.Not.Null);
                Assert.That(charts.onGUIHandler, Is.Not.Null);
            }
            finally
            {
                window.Close();
            }
        }
    }
}
