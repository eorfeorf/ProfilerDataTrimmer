using System;
using System.IO;
using System.Text;

namespace ProfilerDataTrimmer.Editor
{
    internal static class ProfilerDataFile
    {
        private const uint ProfilerFrameHeaderMagic = 0x20220328;
        private const uint ProfilerFrameTrailerMagic = 0xAFAFAFAF;
        private const uint ProfilerFileTrailerMagic = 0xDEADFEED;
        private const int ProfilerFrameHeaderSize = 28;
        private const int ProfilerFrameTrailerSize = sizeof(uint);

        public static long FindFrameEndOffset(
            string sourcePath,
            int targetLastFrame,
            Action<float, string> reportProgress)
        {
            using (var stream = new FileStream(
                       sourcePath,
                       FileMode.Open,
                       FileAccess.Read,
                       FileShare.Read))
            {
                return FindFrameEndOffset(stream, targetLastFrame, reportProgress);
            }
        }

        internal static long FindFrameEndOffset(
            Stream stream,
            int targetLastFrame,
            Action<float, string> reportProgress = null)
        {
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (!stream.CanRead || !stream.CanSeek)
            {
                throw new ArgumentException(
                    "The Profiler data stream must be readable and seekable.",
                    nameof(stream));
            }

            if (targetLastFrame < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(targetLastFrame));
            }

            using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
            {
                var frameIndex = 0;
                long frameStart = 0;

                while (frameStart < stream.Length)
                {
                    stream.Position = frameStart;
                    var magic = ReadUInt32(
                        reader,
                        stream,
                        "Profiler frame header");
                    if (magic == ProfilerFileTrailerMagic)
                    {
                        break;
                    }

                    if (magic != ProfilerFrameHeaderMagic)
                    {
                        throw new InvalidDataException(
                            $"Invalid Profiler frame header at byte {frameStart}.");
                    }

                    var payloadLength = ReadUInt32(
                        reader,
                        stream,
                        "Profiler frame length");
                    if (payloadLength < ProfilerFrameTrailerSize)
                    {
                        throw new InvalidDataException(
                            $"Invalid Profiler frame length at byte {frameStart}.");
                    }

                    long frameEnd;
                    try
                    {
                        frameEnd = checked(
                            frameStart
                            + ProfilerFrameHeaderSize
                            + payloadLength);
                    }
                    catch (OverflowException exception)
                    {
                        throw new InvalidDataException(
                            $"Invalid Profiler frame length at byte {frameStart}.",
                            exception);
                    }

                    if (frameEnd > stream.Length)
                    {
                        throw new InvalidDataException(
                            $"Profiler frame {frameIndex} extends beyond the end of the input file.");
                    }

                    stream.Position = frameEnd - ProfilerFrameTrailerSize;
                    if (ReadUInt32(
                            reader,
                            stream,
                            $"Profiler frame {frameIndex} trailer")
                        != ProfilerFrameTrailerMagic)
                    {
                        throw new InvalidDataException(
                            $"Invalid Profiler frame trailer for frame {frameIndex}.");
                    }

                    reportProgress?.Invoke(
                        0.05f + (0.85f * frameEnd / stream.Length),
                        $"Locating the file boundary of end frame {targetLastFrame}");

                    if (frameIndex == targetLastFrame)
                    {
                        return frameEnd;
                    }

                    frameIndex++;
                    frameStart = frameEnd;
                }
            }

            throw new InvalidDataException(
                $"Unable to locate end frame {targetLastFrame} in the input file.");
        }

        private static uint ReadUInt32(
            BinaryReader reader,
            Stream stream,
            string fieldName)
        {
            if (stream.Length - stream.Position < sizeof(uint))
            {
                throw new InvalidDataException(
                    $"The input file ended while reading the {fieldName}.");
            }

            return reader.ReadUInt32();
        }
    }

    internal sealed class ProfilerDataPrefix : IDisposable
    {
        private const int CopyBufferSize = 1024 * 1024;

        private readonly TemporaryDirectory _temporaryDirectory;
        private readonly FileStream _sourceStream;
        private readonly FileStream _prefixStream;
        private readonly byte[] _copyBuffer = new byte[CopyBufferSize];
        private bool _disposed;

        public ProfilerDataPrefix(string sourcePath)
        {
            SourceLength = new FileInfo(sourcePath).Length;
            if (SourceLength == 0)
            {
                throw new InvalidDataException("The input Profiler data is empty.");
            }

            _temporaryDirectory = new TemporaryDirectory();
            Path = _temporaryDirectory.GetFilePath("prefix.data");

            try
            {
                _sourceStream = new FileStream(
                    sourcePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read);
                _prefixStream = new FileStream(
                    Path,
                    FileMode.CreateNew,
                    FileAccess.ReadWrite,
                    FileShare.Read);
            }
            catch
            {
                _prefixStream?.Dispose();
                _sourceStream?.Dispose();
                _temporaryDirectory.Dispose();
                throw;
            }
        }

        public string Path { get; }

        public long SourceLength { get; }

        public void SetFrameEnd(long frameEnd)
        {
            if (frameEnd > SourceLength - sizeof(uint))
            {
                throw new ArgumentOutOfRangeException(nameof(frameEnd));
            }

            SetLength(frameEnd);
            _prefixStream.Position = frameEnd;
            _prefixStream.WriteByte(0xED);
            _prefixStream.WriteByte(0xFE);
            _prefixStream.WriteByte(0xAD);
            _prefixStream.WriteByte(0xDE);
            _prefixStream.Flush(true);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                _prefixStream.Dispose();
            }
            finally
            {
                try
                {
                    _sourceStream.Dispose();
                }
                finally
                {
                    _temporaryDirectory.Dispose();
                }
            }
        }

        private void SetLength(long length)
        {
            if (length < 0 || length > SourceLength)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            var currentLength = _prefixStream.Length;
            if (length < currentLength)
            {
                _prefixStream.SetLength(length);
            }
            else if (length > currentLength)
            {
                _sourceStream.Position = currentLength;
                _prefixStream.Position = currentLength;
                CopyBytes(length - currentLength);
            }

            _prefixStream.Flush(true);
        }

        private void CopyBytes(long byteCount)
        {
            while (byteCount > 0)
            {
                var readLength = (int)Math.Min(_copyBuffer.Length, byteCount);
                var readCount = _sourceStream.Read(_copyBuffer, 0, readLength);
                if (readCount == 0)
                {
                    throw new EndOfStreamException(
                        "Reached the end of the file while copying Profiler data.");
                }

                _prefixStream.Write(_copyBuffer, 0, readCount);
                byteCount -= readCount;
            }
        }
    }
}
