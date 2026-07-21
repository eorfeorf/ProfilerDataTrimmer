using System;
using System.Collections;
using System.Reflection;
using Unity.Profiling.Editor;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace ProfilerDataTrimmer.Editor
{
    internal static class UnityProfilerApi
    {
        private const string SupportedUnityVersionPrefix = "6000.0.";

        private static bool _initializationAttempted;
        private static string _initializationError;
        private static MethodInfo _setMaxFrameHistoryLengthMethod;
        private static PropertyInfo _profilerFrameCountProperty;
        private static FieldInfo _allModulesField;
        private static FieldInfo _moduleActiveField;
        private static FieldInfo _moduleChartField;
        private static FieldInfo _chartRectField;
        private static PropertyInfo _guilayoutTopLevelProperty;

        public static bool TryInitialize(out string error)
        {
            if (!IsSupportedVersion)
            {
                error =
                    $"Profiler Data Trimmer supports only Unity {SupportedUnityVersionPrefix}x. " +
                    $"The current version is {Application.unityVersion}.";
                return false;
            }

            if (!_initializationAttempted)
            {
                try
                {
                    Initialize();
                }
                catch (Exception exception)
                {
                    _initializationAttempted = true;
                    _initializationError =
                        "Failed to inspect the required Unity Profiler APIs: " +
                        $"{exception.GetType().Name}: {exception.Message}";
                }
            }

            error = _initializationError;
            return string.IsNullOrEmpty(error);
        }

        public static void EnsureAvailable()
        {
            if (TryInitialize(out var error))
            {
                return;
            }

            if (!IsSupportedVersion)
            {
                throw new NotSupportedException(error);
            }

            throw new MissingMemberException(error);
        }

        public static int GetConfiguredFrameCount()
        {
            EnsureAvailable();
            return (int)_profilerFrameCountProperty.GetValue(null);
        }

        public static void SetMaxFrameHistoryLength(int frameCount)
        {
            EnsureAvailable();
            _setMaxFrameHistoryLengthMethod.Invoke(null, new object[] { frameCount });
        }

        public static IEnumerable GetAllModules(ProfilerWindow window)
        {
            EnsureAvailable();
            return _allModulesField.GetValue(window) as IEnumerable;
        }

        public static bool IsModuleActive(object module)
        {
            EnsureAvailable();
            return module != null && (bool)_moduleActiveField.GetValue(module);
        }

        public static object GetModuleChart(object module)
        {
            EnsureAvailable();
            return module == null ? null : _moduleChartField.GetValue(module);
        }

        public static Rect GetChartRect(object chart)
        {
            EnsureAvailable();
            return chart == null ? default : (Rect)_chartRectField.GetValue(chart);
        }

        public static object GetGUILayoutTopLevel()
        {
            EnsureAvailable();
            return _guilayoutTopLevelProperty.GetValue(null);
        }

        public static bool TryGetLayoutEntries(object layoutEntry, out IList entries)
        {
            entries = null;
            if (layoutEntry == null)
            {
                return false;
            }

            var entriesField = layoutEntry.GetType().GetField(
                "entries",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            entries = entriesField?.GetValue(layoutEntry) as IList;
            return entries != null;
        }

        public static bool IsFlexibleSpace(object layoutEntry)
        {
            if (layoutEntry == null)
            {
                return false;
            }

            var entryType = layoutEntry.GetType();
            var stretchWidthField = GetInstanceField(entryType, "stretchWidth");
            var minWidthField = GetInstanceField(entryType, "minWidth");
            var maxWidthField = GetInstanceField(entryType, "maxWidth");

            return stretchWidthField != null
                && minWidthField != null
                && maxWidthField != null
                && (int)stretchWidthField.GetValue(layoutEntry) > 0
                && Mathf.Approximately((float)minWidthField.GetValue(layoutEntry), 0f)
                && Mathf.Approximately((float)maxWidthField.GetValue(layoutEntry), 0f);
        }

        public static Rect GetLayoutEntryRect(object layoutEntry)
        {
            var rectField = layoutEntry == null
                ? null
                : GetInstanceField(layoutEntry.GetType(), "rect");
            return rectField != null
                ? (Rect)rectField.GetValue(layoutEntry)
                : default;
        }

        private static bool IsSupportedVersion =>
            Application.unityVersion.StartsWith(
                SupportedUnityVersionPrefix,
                StringComparison.Ordinal);

        private static void Initialize()
        {
            _initializationAttempted = true;

            _setMaxFrameHistoryLengthMethod = typeof(ProfilerDriver).GetMethod(
                "SetMaxFrameHistoryLength",
                BindingFlags.Static | BindingFlags.NonPublic,
                null,
                new[] { typeof(int) },
                null);
            _profilerFrameCountProperty = typeof(ProfilerDriver).Assembly
                .GetType("UnityEditor.Profiling.ProfilerUserSettings")
                ?.GetProperty(
                    "frameCount",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            _allModulesField = typeof(ProfilerWindow).GetField(
                "m_AllModules",
                BindingFlags.Instance | BindingFlags.NonPublic);
            _moduleActiveField = typeof(ProfilerModule).GetField(
                "m_Active",
                BindingFlags.Instance | BindingFlags.NonPublic);
            _moduleChartField = typeof(ProfilerModule).GetField(
                "m_Chart",
                BindingFlags.Instance | BindingFlags.NonPublic);
            _chartRectField = typeof(ProfilerWindow).Assembly
                .GetType("UnityEditorInternal.ProfilerChart")
                ?.BaseType
                ?.GetField(
                    "lastChartRect",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            _guilayoutTopLevelProperty = typeof(GUILayoutUtility).GetProperty(
                "topLevel",
                BindingFlags.Static | BindingFlags.NonPublic);

            _initializationError = GetMissingMemberError();
        }

        private static string GetMissingMemberError()
        {
            if (_setMaxFrameHistoryLengthMethod == null)
            {
                return "Required Unity API ProfilerDriver.SetMaxFrameHistoryLength(int) was not found.";
            }

            if (_profilerFrameCountProperty == null)
            {
                return "Required Unity API ProfilerUserSettings.frameCount was not found.";
            }

            if (_allModulesField == null)
            {
                return "Required Unity API ProfilerWindow.m_AllModules was not found.";
            }

            if (_moduleActiveField == null)
            {
                return "Required Unity API ProfilerModule.m_Active was not found.";
            }

            if (_moduleChartField == null)
            {
                return "Required Unity API ProfilerModule.m_Chart was not found.";
            }

            if (_chartRectField == null)
            {
                return "Required Unity API Chart.lastChartRect was not found.";
            }

            if (_guilayoutTopLevelProperty == null)
            {
                return "Required Unity API GUILayoutUtility.topLevel was not found.";
            }

            return null;
        }

        private static FieldInfo GetInstanceField(Type type, string name)
        {
            return type.GetField(
                name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
    }
}
