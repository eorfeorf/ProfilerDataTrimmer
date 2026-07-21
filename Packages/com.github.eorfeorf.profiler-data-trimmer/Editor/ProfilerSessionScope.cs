using System;
using System.IO;
using UnityEditorInternal;
using UnityEngine;

namespace ProfilerDataTrimmer.Editor
{
    internal sealed class ProfilerSessionScope : IDisposable
    {
        private readonly bool _wasEnabled;
        private readonly bool _wasProfilingEditor;
        private readonly int _configuredFrameCount;
        private readonly int _loadedFrameCount;
        private readonly TemporaryDirectory _temporaryDirectory;
        private readonly string _backupPath;
        private readonly bool _hasBackup;
        private bool _disposed;

        public ProfilerSessionScope()
        {
            _wasEnabled = ProfilerDriver.enabled;
            _wasProfilingEditor = ProfilerDriver.profileEditor;
            _configuredFrameCount = UnityProfilerApi.GetConfiguredFrameCount();
            _loadedFrameCount = GetLoadedFrameCount();

            ProfilerDriver.enabled = false;
            try
            {
                if (_loadedFrameCount > 0)
                {
                    _temporaryDirectory = new TemporaryDirectory();
                    _backupPath = _temporaryDirectory.GetFilePath("profiler-state.data");
                    ProfilerDriver.SaveProfile(_backupPath);
                    _hasBackup = File.Exists(_backupPath);
                    if (!_hasBackup)
                    {
                        throw new IOException(
                            "Failed to save the current Profiler data to a temporary file.");
                    }
                }
            }
            catch
            {
                RestoreSettingsAfterConstructionFailure();
                throw;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            ProfilerDriver.enabled = false;

            try
            {
                ProfilerDriver.ClearAllFrames();
                if (_hasBackup)
                {
                    UnityProfilerApi.SetMaxFrameHistoryLength(
                        Math.Max(_configuredFrameCount, _loadedFrameCount));
                    if (!ProfilerDriver.LoadProfile(_backupPath, false))
                    {
                        Debug.LogError(
                            "Profiler Data Trimmer: Failed to restore the Profiler data from before the operation.");
                    }
                }
            }
            finally
            {
                try
                {
                    UnityProfilerApi.SetMaxFrameHistoryLength(_configuredFrameCount);
                }
                finally
                {
                    try
                    {
                        ProfilerDriver.profileEditor = _wasProfilingEditor;
                    }
                    finally
                    {
                        ProfilerDriver.enabled = _wasEnabled;
                        _temporaryDirectory?.Dispose();
                    }
                }
            }
        }

        private void RestoreSettingsAfterConstructionFailure()
        {
            ProfilerDriver.profileEditor = _wasProfilingEditor;
            ProfilerDriver.enabled = _wasEnabled;
            _temporaryDirectory?.Dispose();
        }

        private static int GetLoadedFrameCount()
        {
            var firstFrame = ProfilerDriver.firstFrameIndex;
            var lastFrame = ProfilerDriver.lastFrameIndex;
            return firstFrame >= 0 && lastFrame >= firstFrame
                ? checked(lastFrame - firstFrame + 1)
                : 0;
        }
    }
}
