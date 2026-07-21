using System;
using System.IO;
using UnityEngine;

namespace ProfilerDataTrimmer.Editor
{
    internal sealed class TemporaryDirectory : IDisposable
    {
        private bool _disposed;

        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "ProfilerDataTrimmer",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string GetFilePath(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)
                || System.IO.Path.GetFileName(fileName) != fileName)
            {
                throw new ArgumentException(
                    "Specify a file name without directory components.",
                    nameof(fileName));
            }

            return System.IO.Path.Combine(Path, fileName);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (!Directory.Exists(Path))
            {
                return;
            }

            try
            {
                Directory.Delete(Path, true);
            }
            catch (IOException exception)
            {
                Debug.LogException(exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
