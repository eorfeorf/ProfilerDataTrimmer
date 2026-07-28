using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling.Editor;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProfilerDataTrimmer.Editor
{
    [InitializeOnLoad]
    internal static class ProfilerWindowTrimmerIntegration
    {
        private const double AttachIntervalSeconds = 0.5d;

        private static readonly Dictionary<int, ProfilerWindowTrimmerBridge> Bridges =
            new Dictionary<int, ProfilerWindowTrimmerBridge>();

        private static double _nextAttachTime;
        private static bool _compatibilityWarningLogged;

        static ProfilerWindowTrimmerIntegration()
        {
            EditorApplication.update += Update;
            AssemblyReloadEvents.beforeAssemblyReload += DisposeAll;
        }

        private static void Update()
        {
            RemoveClosedWindows();

            if (EditorApplication.timeSinceStartup < _nextAttachTime)
            {
                return;
            }

            _nextAttachTime = EditorApplication.timeSinceStartup + AttachIntervalSeconds;
            if (!UnityProfilerApi.TryInitialize(out var compatibilityError))
            {
                if (!_compatibilityWarningLogged)
                {
                    _compatibilityWarningLogged = true;
                    Debug.LogWarning($"Profiler Data Trimmer: {compatibilityError}");
                }

                return;
            }

            var windows = Resources.FindObjectsOfTypeAll<ProfilerWindow>();
            for (var i = 0; i < windows.Length; i++)
            {
                var window = windows[i];
                var instanceId = window.GetInstanceID();
                if (Bridges.ContainsKey(instanceId))
                {
                    continue;
                }

                if (ProfilerWindowTrimmerBridge.TryCreate(window, out var bridge))
                {
                    Bridges.Add(instanceId, bridge);
                }
            }
        }

        private static void RemoveClosedWindows()
        {
            if (Bridges.Count == 0)
            {
                return;
            }

            var closedWindowIds = ListPool<int>.Get();
            foreach (var pair in Bridges)
            {
                if (pair.Value.RequiresRemoval)
                {
                    pair.Value.Dispose();
                    closedWindowIds.Add(pair.Key);
                }
            }

            for (var i = 0; i < closedWindowIds.Count; i++)
            {
                Bridges.Remove(closedWindowIds[i]);
            }

            ListPool<int>.Release(closedWindowIds);
        }

        private static void DisposeAll()
        {
            foreach (var bridge in Bridges.Values)
            {
                bridge.Dispose();
            }

            Bridges.Clear();
        }

        private static class ListPool<T>
        {
            private static readonly Stack<List<T>> Pool = new Stack<List<T>>();

            public static List<T> Get()
            {
                return Pool.Count > 0 ? Pool.Pop() : new List<T>();
            }

            public static void Release(List<T> list)
            {
                list.Clear();
                Pool.Push(list);
            }
        }
    }

    internal sealed class ProfilerWindowTrimmerBridge : IDisposable
    {
        private const string ToolbarElementName = "profiler-view__toolbar-view-container";
        private const string ChartsElementName = "profiler-view__charts-view-container";
        private const float ChartSideWidth = 180f;
        private const float ToolbarButtonGap = 1f;
        private const float TrimButtonWidth = 38f;
        private const float ApplyButtonWidth = 40f;
        private const float HandleHitWidth = 10f;
        private const float SelectionLineWidth = 2f;

        private static readonly int SelectionControlHash =
            "ProfilerDataTrimmerFrameRangeSelection".GetHashCode();

        private readonly ProfilerWindow _window;
        private readonly IMGUIContainer _toolbarContainer;
        private readonly IMGUIContainer _chartsContainer;
        private readonly Action _originalToolbarHandler;
        private readonly Action _originalChartsHandler;
        private readonly FrameRangeSelection _selection = new FrameRangeSelection();

        private Rect _clearButtonRect;
        private Rect _graphRect;
        private int _draggingBoundary;
        private bool _editing;
        private bool _applyScheduled;
        private bool _wasRecordingBeforeEdit;
        private bool _shouldRestoreRecording;
        private bool _disposed;

        private ProfilerWindowTrimmerBridge(
            ProfilerWindow window,
            IMGUIContainer toolbarContainer,
            IMGUIContainer chartsContainer)
        {
            _window = window;
            _toolbarContainer = toolbarContainer;
            _chartsContainer = chartsContainer;
            _originalToolbarHandler = toolbarContainer.onGUIHandler;
            _originalChartsHandler = chartsContainer.onGUIHandler;

            _toolbarContainer.onGUIHandler = DrawToolbar;
            _chartsContainer.onGUIHandler = DrawCharts;
            _chartsContainer.RegisterCallback<GeometryChangedEvent>(
                OnChartsGeometryChanged);
        }

        public bool RequiresRemoval =>
            _window == null
            || _toolbarContainer == null
            || _chartsContainer == null
            || _window.rootVisualElement.Q<IMGUIContainer>(ToolbarElementName)
                != _toolbarContainer
            || _window.rootVisualElement.Q<IMGUIContainer>(ChartsElementName)
                != _chartsContainer
            || _toolbarContainer.onGUIHandler != DrawToolbar
            || _chartsContainer.onGUIHandler != DrawCharts;

        public static bool TryCreate(
            ProfilerWindow window,
            out ProfilerWindowTrimmerBridge bridge)
        {
            bridge = null;
            if (!UnityProfilerApi.TryInitialize(out _))
            {
                return false;
            }

            var toolbarContainer = window.rootVisualElement.Q<IMGUIContainer>(ToolbarElementName);
            var chartsContainer = window.rootVisualElement.Q<IMGUIContainer>(ChartsElementName);
            if (toolbarContainer?.onGUIHandler == null || chartsContainer?.onGUIHandler == null)
            {
                return false;
            }

            bridge = new ProfilerWindowTrimmerBridge(
                window,
                toolbarContainer,
                chartsContainer);
            return true;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            ReleaseSelectionControl();
            RestoreRecordingState();
            _chartsContainer?.UnregisterCallback<GeometryChangedEvent>(
                OnChartsGeometryChanged);

            if (_toolbarContainer != null
                && _toolbarContainer.onGUIHandler == DrawToolbar)
            {
                _toolbarContainer.onGUIHandler = _originalToolbarHandler;
            }

            if (_chartsContainer != null
                && _chartsContainer.onGUIHandler == DrawCharts)
            {
                _chartsContainer.onGUIHandler = _originalChartsHandler;
            }
        }

        private void DrawToolbar()
        {
            _originalToolbarHandler();
            UpdateClearButtonRect();

            if (_clearButtonRect.width <= 0f)
            {
                return;
            }

            var editRect = new Rect(
                _clearButtonRect.xMax + ToolbarButtonGap,
                _clearButtonRect.y,
                TrimButtonWidth,
                _clearButtonRect.height);
            var applyRect = new Rect(
                editRect.xMax + ToolbarButtonGap,
                editRect.y,
                ApplyButtonWidth,
                editRect.height);

            var hasFrames = ProfilerDriver.firstFrameIndex >= 0
                && ProfilerDriver.lastFrameIndex >= ProfilerDriver.firstFrameIndex;
            var isRecording = ProfilerDriver.enabled;
            using (new EditorGUI.DisabledScope(
                       !hasFrames || isRecording || _applyScheduled))
            {
                var newEditing = GUI.Toggle(
                    editRect,
                    _editing,
                    new GUIContent(
                        "Trim",
                        isRecording
                            ? "Stop recording before selecting the Profiler data range to keep"
                            : "Select the Profiler data range to keep"),
                    EditorStyles.toolbarButton);
                if (newEditing != _editing)
                {
                    SetEditing(newEditing);
                }
            }

            if (!_editing)
            {
                return;
            }

            using (new EditorGUI.DisabledScope(_applyScheduled))
            {
                if (GUI.Button(
                        applyRect,
                        new GUIContent("Apply", "Apply the selected range to the current Profiler data"),
                        EditorStyles.toolbarButton))
                {
                    ScheduleApply();
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void DrawCharts()
        {
            if (_editing)
            {
                HandleSelectionEvents();
            }

            _originalChartsHandler();
            UpdateGraphRect();

            if (!_editing)
            {
                return;
            }

            ClampSelectionToVisibleFrames();
            DrawSelectionOverlay();
        }

        private void OnChartsGeometryChanged(GeometryChangedEvent geometryChangedEvent)
        {
            if (_editing)
            {
                _chartsContainer.MarkDirtyRepaint();
            }
        }

        private void SetEditing(bool editing)
        {
            if (_editing == editing)
            {
                return;
            }

            _editing = editing;
            ReleaseSelectionControl();

            if (_editing)
            {
                _wasRecordingBeforeEdit = ProfilerDriver.enabled;
                _shouldRestoreRecording = true;
                ProfilerDriver.enabled = false;
                InitializeSelection();
            }
            else
            {
                RestoreRecordingState();
            }

            _toolbarContainer.MarkDirtyRepaint();
            _chartsContainer.MarkDirtyRepaint();
        }

        private void InitializeSelection()
        {
            var firstVisibleFrame = GetFirstVisibleFrame();
            _selection.Initialize(firstVisibleFrame, ProfilerDriver.lastFrameIndex);
        }

        private void HandleSelectionEvents()
        {
            if (!TryGetSelectionGeometry(
                    out var selectionRect,
                    out var startBoundaryX,
                    out var endBoundaryX,
                    out var firstDomainFrame,
                    out var frameCount))
            {
                return;
            }

            var controlId = GUIUtility.GetControlID(
                SelectionControlHash,
                FocusType.Passive,
                selectionRect);
            var currentEvent = Event.current;

            switch (currentEvent.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (currentEvent.button == 0 && selectionRect.Contains(currentEvent.mousePosition))
                    {
                        var distanceToStart = Mathf.Abs(currentEvent.mousePosition.x - startBoundaryX);
                        var distanceToEnd = Mathf.Abs(currentEvent.mousePosition.x - endBoundaryX);
                        if (distanceToStart > HandleHitWidth
                            && distanceToEnd > HandleHitWidth)
                        {
                            break;
                        }

                        _draggingBoundary = distanceToStart <= distanceToEnd ? 1 : 2;
                        GUIUtility.hotControl = controlId;
                        UpdateDraggedBoundary(
                            currentEvent.mousePosition.x,
                            firstDomainFrame,
                            frameCount);
                        currentEvent.Use();
                    }
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId && _draggingBoundary != 0)
                    {
                        UpdateDraggedBoundary(
                            currentEvent.mousePosition.x,
                            firstDomainFrame,
                            frameCount);
                        currentEvent.Use();
                    }
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId)
                    {
                        ReleaseSelectionControl();
                        currentEvent.Use();
                    }
                    break;
            }

            EditorGUIUtility.AddCursorRect(
                new Rect(
                    startBoundaryX - (HandleHitWidth * 0.5f),
                    selectionRect.y,
                    HandleHitWidth,
                    selectionRect.height),
                MouseCursor.ResizeHorizontal);
            EditorGUIUtility.AddCursorRect(
                new Rect(
                    endBoundaryX - (HandleHitWidth * 0.5f),
                    selectionRect.y,
                    HandleHitWidth,
                    selectionRect.height),
                MouseCursor.ResizeHorizontal);
        }

        private void UpdateDraggedBoundary(
            float mouseX,
            int firstDomainFrame,
            int frameCount)
        {
            var boundaryFrame = FrameRangeSelection.PositionToBoundaryFrame(
                mouseX,
                _graphRect,
                firstDomainFrame,
                frameCount);
            var firstVisibleFrame = GetFirstVisibleFrame();
            var lastVisibleFrame = ProfilerDriver.lastFrameIndex;

            if (_draggingBoundary == 1)
            {
                _selection.MoveStartBoundary(boundaryFrame, firstVisibleFrame);
                _window.selectedFrameIndex = _selection.StartFrame;
            }
            else
            {
                _selection.MoveEndBoundary(boundaryFrame, lastVisibleFrame);
                _window.selectedFrameIndex = _selection.EndFrame;
            }

            _chartsContainer.MarkDirtyRepaint();
            _toolbarContainer.MarkDirtyRepaint();
        }

        private void DrawSelectionOverlay()
        {
            if (Event.current.type != EventType.Repaint
                || !TryGetSelectionGeometry(
                    out var selectionRect,
                    out var startBoundaryX,
                    out var endBoundaryX,
                    out _,
                    out _))
            {
                return;
            }

            var shadeColor = EditorGUIUtility.isProSkin
                ? new Color(0.08f, 0.08f, 0.08f, 0.58f)
                : new Color(0.35f, 0.35f, 0.35f, 0.38f);
            var lineColor = EditorGUIUtility.isProSkin
                ? new Color(0.3f, 0.75f, 1f, 1f)
                : new Color(0f, 0.42f, 0.75f, 1f);

            EditorGUI.DrawRect(
                new Rect(
                    selectionRect.x,
                    selectionRect.y,
                    Mathf.Max(0f, startBoundaryX - selectionRect.x),
                    selectionRect.height),
                shadeColor);
            EditorGUI.DrawRect(
                new Rect(
                    endBoundaryX,
                    selectionRect.y,
                    Mathf.Max(0f, selectionRect.xMax - endBoundaryX),
                    selectionRect.height),
                shadeColor);

            EditorGUI.DrawRect(
                CalculateBoundaryLineRect(startBoundaryX, selectionRect),
                lineColor);
            EditorGUI.DrawRect(
                CalculateBoundaryLineRect(endBoundaryX, selectionRect),
                lineColor);

            DrawBoundaryLabel(
                startBoundaryX,
                selectionRect.y,
                $"Start {_selection.StartFrame}",
                false);
            DrawBoundaryLabel(
                endBoundaryX,
                selectionRect.y,
                $"End {_selection.EndFrame}",
                true);
        }

        private static void DrawBoundaryLabel(
            float boundaryX,
            float top,
            string text,
            bool alignRight)
        {
            var content = new GUIContent(text);
            var size = EditorStyles.miniLabel.CalcSize(content);
            var labelRect = new Rect(
                alignRight ? boundaryX - size.x - 4f : boundaryX + 4f,
                top + 2f,
                size.x,
                EditorGUIUtility.singleLineHeight);
            GUI.Label(labelRect, content, EditorStyles.miniLabel);
        }

        private bool TryGetSelectionGeometry(
            out Rect selectionRect,
            out float startBoundaryX,
            out float endBoundaryX,
            out int firstDomainFrame,
            out int frameCount)
        {
            selectionRect = default;
            startBoundaryX = 0f;
            endBoundaryX = 0f;
            firstDomainFrame = 0;
            frameCount = UnityProfilerApi.GetConfiguredFrameCount();

            if (_graphRect.width <= 0f
                || _graphRect.height <= 0f
                || frameCount <= 0
                || ProfilerDriver.lastFrameIndex < 0)
            {
                return false;
            }

            firstDomainFrame = ProfilerDriver.lastFrameIndex + 1 - frameCount;
            selectionRect = _graphRect;
            startBoundaryX = FrameRangeSelection.BoundaryFrameToPosition(
                _selection.StartFrame,
                _graphRect,
                firstDomainFrame,
                frameCount);
            endBoundaryX = FrameRangeSelection.BoundaryFrameToPosition(
                _selection.EndFrame + 1,
                _graphRect,
                firstDomainFrame,
                frameCount);
            return true;
        }

        private void UpdateGraphRect()
        {
            var modules = UnityProfilerApi.GetAllModules(_window);
            if (modules == null)
            {
                return;
            }

            foreach (var module in modules)
            {
                if (!UnityProfilerApi.IsModuleActive(module))
                {
                    continue;
                }

                var chart = UnityProfilerApi.GetModuleChart(module);
                if (chart == null)
                {
                    continue;
                }

                var chartRect = UnityProfilerApi.GetChartRect(chart);
                if (chartRect.width <= 0f)
                {
                    continue;
                }

                _graphRect = CalculateGraphRect(
                    chartRect,
                    GetChartsViewportRect());
                return;
            }
        }

        private Rect GetChartsViewportRect()
        {
            var verticalScrollbar = GUI.skin.verticalScrollbar;
            var scrollbarWidth = verticalScrollbar.fixedWidth
                + verticalScrollbar.padding.horizontal;
            return CalculateChartsViewportRect(
                _chartsContainer.contentRect,
                scrollbarWidth);
        }

        internal static Rect CalculateChartsViewportRect(
            Rect chartsContentRect,
            float verticalScrollbarWidth)
        {
            chartsContentRect.width = Mathf.Max(
                0f,
                chartsContentRect.width
                - Mathf.Max(0f, verticalScrollbarWidth));
            return chartsContentRect;
        }

        internal static Rect CalculateGraphRect(
            Rect chartRect,
            Rect chartsContentRect)
        {
            var graphX = Mathf.Max(ChartSideWidth, chartRect.x);
            var graphY = Mathf.Clamp(
                chartRect.y,
                chartsContentRect.yMin,
                chartsContentRect.yMax);
            var graphBottom = Mathf.Clamp(
                chartRect.yMax,
                graphY,
                chartsContentRect.yMax);
            return new Rect(
                graphX,
                graphY,
                Mathf.Max(0f, chartsContentRect.xMax - graphX),
                Mathf.Max(0f, graphBottom - graphY));
        }

        internal static Rect CalculateBoundaryLineRect(
            float boundaryX,
            Rect selectionRect)
        {
            var lineWidth = Mathf.Min(
                SelectionLineWidth,
                selectionRect.width);
            return new Rect(
                Mathf.Clamp(
                    boundaryX - (lineWidth * 0.5f),
                    selectionRect.xMin,
                    selectionRect.xMax - lineWidth),
                selectionRect.y,
                lineWidth,
                selectionRect.height);
        }

        private void ClampSelectionToVisibleFrames()
        {
            var firstVisibleFrame = GetFirstVisibleFrame();
            var lastVisibleFrame = ProfilerDriver.lastFrameIndex;
            if (!_selection.ClampTo(firstVisibleFrame, lastVisibleFrame))
            {
                SetEditing(false);
            }
        }

        private static int GetFirstVisibleFrame()
        {
            var lastFrame = ProfilerDriver.lastFrameIndex;
            var configuredFrameCount = UnityProfilerApi.GetConfiguredFrameCount();
            return Mathf.Max(
                ProfilerDriver.firstFrameIndex,
                lastFrame + 1 - configuredFrameCount);
        }

        private void UpdateClearButtonRect()
        {
            var topLevel = UnityProfilerApi.GetGUILayoutTopLevel();
            if (TryFindClearButtonRect(topLevel, out var clearButtonRect)
                && clearButtonRect.width > 0f)
            {
                _clearButtonRect = clearButtonRect;
            }
        }

        private static bool TryFindClearButtonRect(object layoutEntry, out Rect clearButtonRect)
        {
            clearButtonRect = default;
            if (layoutEntry == null)
            {
                return false;
            }

            if (!UnityProfilerApi.TryGetLayoutEntries(layoutEntry, out var entries))
            {
                return false;
            }

            for (var i = 1; i < entries.Count; i++)
            {
                if (!UnityProfilerApi.IsFlexibleSpace(entries[i]))
                {
                    continue;
                }

                var candidateRect = UnityProfilerApi.GetLayoutEntryRect(entries[i - 1]);
                if (candidateRect.height > 0f
                    && candidateRect.height <= EditorGUIUtility.singleLineHeight + 4f
                    && candidateRect.width >= 20f
                    && candidateRect.width <= 100f)
                {
                    clearButtonRect = candidateRect;
                    return true;
                }
            }

            for (var i = 0; i < entries.Count; i++)
            {
                if (TryFindClearButtonRect(entries[i], out clearButtonRect))
                {
                    return true;
                }
            }

            return false;
        }

        private void ScheduleApply()
        {
            if (_applyScheduled)
            {
                return;
            }

            _applyScheduled = true;
            EditorApplication.delayCall += ApplySelection;
        }

        private void ApplySelection()
        {
            if (_window == null)
            {
                _applyScheduled = false;
                return;
            }

            TemporaryDirectory temporaryDirectory = null;

            try
            {
                temporaryDirectory = new TemporaryDirectory();
                var sourcePath = temporaryDirectory.GetFilePath("current.data");
                var trimmedPath = temporaryDirectory.GetFilePath("trimmed.data");
                ProfilerDriver.enabled = false;

                var originalFirstFrame = ProfilerDriver.firstFrameIndex;
                ProfilerDriver.SaveProfile(sourcePath);
                if (!File.Exists(sourcePath))
                {
                    throw new IOException("Failed to save the current Profiler data to a temporary file.");
                }

                ProfilerDataTrimmer.Trim(
                    sourcePath,
                    trimmedPath,
                    _selection.StartFrame - originalFirstFrame,
                    _selection.EndFrame - originalFirstFrame,
                    ShowProgress);

                if (!ProfilerDriver.LoadProfile(trimmedPath, false))
                {
                    throw new InvalidDataException(
                        "Failed to load the trimmed Profiler data.");
                }

                _editing = false;
                _shouldRestoreRecording = false;
                _selection.Initialize(
                    ProfilerDriver.firstFrameIndex,
                    ProfilerDriver.lastFrameIndex);
                _window.selectedFrameIndex = _selection.EndFrame;
                _window.ShowNotification(
                    new GUIContent(
                        $"Trimmed the Profiler data to {_selection.EndFrame + 1} frames"));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(
                    "Profiler Data Trimmer",
                    exception.Message,
                    "OK");
            }
            finally
            {
                _applyScheduled = false;
                EditorUtility.ClearProgressBar();
                ReleaseSelectionControl();
                temporaryDirectory?.Dispose();
                _toolbarContainer.MarkDirtyRepaint();
                _chartsContainer.MarkDirtyRepaint();
                _window.Repaint();
            }
        }

        private static void ShowProgress(float progress, string message)
        {
            EditorUtility.DisplayProgressBar(
                "Profiler Data Trimmer",
                message,
                Mathf.Clamp01(progress));
        }

        private void ReleaseSelectionControl()
        {
            if (_draggingBoundary != 0)
            {
                GUIUtility.hotControl = 0;
                _draggingBoundary = 0;
            }
        }

        private void RestoreRecordingState()
        {
            if (!_shouldRestoreRecording)
            {
                return;
            }

            _shouldRestoreRecording = false;
            ProfilerDriver.enabled = _wasRecordingBeforeEdit;
        }
    }
}
