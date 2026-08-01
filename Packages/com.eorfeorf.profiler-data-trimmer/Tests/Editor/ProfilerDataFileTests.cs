using System.IO;
using NUnit.Framework;

namespace ProfilerDataTrimmer.Editor.Tests
{
    public sealed class ProfilerDataFileTests
    {
        private const uint FrameHeaderMagic = 0x20220328;
        private const uint FrameTrailerMagic = 0xAFAFAFAF;
        private const uint FileTrailerMagic = 0xDEADFEED;

        [Test]
        public void FindFrameEndOffset_ReturnsRequestedFrameBoundary()
        {
            using (var stream = CreateProfilerData(3))
            {
                var firstFrameEnd = GetFrameSize();

                Assert.That(
                    ProfilerDataFile.FindFrameEndOffset(stream, 1),
                    Is.EqualTo(firstFrameEnd * 2));
            }
        }

        [Test]
        public void FindFrameEndOffset_RejectsInvalidHeader()
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                writer.Write(0x12345678u);
                writer.Flush();
                stream.Position = 0;

                var exception = Assert.Throws<InvalidDataException>(
                    () => ProfilerDataFile.FindFrameEndOffset(stream, 0));

                StringAssert.Contains("Invalid Profiler frame header", exception.Message);
            }
        }

        [Test]
        public void FindFrameEndOffset_RejectsFramePastEndOfStream()
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                writer.Write(FrameHeaderMagic);
                writer.Write(100u);
                writer.Flush();
                stream.Position = 0;

                var exception = Assert.Throws<InvalidDataException>(
                    () => ProfilerDataFile.FindFrameEndOffset(stream, 0));

                StringAssert.Contains("extends beyond the end", exception.Message);
            }
        }

        private static MemoryStream CreateProfilerData(int frameCount)
        {
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                for (var frame = 0; frame < frameCount; frame++)
                {
                    writer.Write(FrameHeaderMagic);
                    writer.Write(8u);
                    writer.Write(new byte[20]);
                    writer.Write(frame);
                    writer.Write(FrameTrailerMagic);
                }

                writer.Write(FileTrailerMagic);
            }

            stream.Position = 0;
            return stream;
        }

        private static int GetFrameSize()
        {
            const int headerSize = 28;
            const int payloadSize = 8;
            return headerSize + payloadSize;
        }
    }
}
