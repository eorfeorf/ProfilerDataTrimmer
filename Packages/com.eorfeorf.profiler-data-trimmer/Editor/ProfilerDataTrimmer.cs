using System;
using System.IO;
using UnityEditorInternal;

namespace ProfilerDataTrimmer.Editor
{
    internal static class ProfilerDataTrimmer
    {
        private const int ProbeFrameHistoryLength = 1;

        public static void Trim(
            string sourcePath,
            string outputPath,
            int startFrame,
            int endFrame,
            Action<float, string> reportProgress = null)
        {
            ValidateArguments(sourcePath, outputPath, startFrame, endFrame);

            using (var profilerState = new ProfilerSessionScope())
            using (var prefixFile = new ProfilerDataPrefix(sourcePath))
            {
                reportProgress?.Invoke(0f, "Validating input data");
                var sourceLastFrame = LoadLastFrame(sourcePath);
                if (sourceLastFrame < 0)
                {
                    throw new InvalidDataException(
                        "The input file contains no readable Profiler frames.");
                }

                if (endFrame > sourceLastFrame)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(endFrame),
                        $"End frame {endFrame} exceeds the last frame in the input data ({sourceLastFrame}).");
                }

                var prefixLength = ProfilerDataFile.FindFrameEndOffset(
                    sourcePath,
                    endFrame,
                    reportProgress);
                prefixFile.SetFrameEnd(prefixLength);

                var frameCount = checked(endFrame - startFrame + 1);
                UnityProfilerApi.SetMaxFrameHistoryLength(frameCount);
                ProfilerDriver.ClearAllFrames();
                if (!ProfilerDriver.LoadProfile(prefixFile.Path, false))
                {
                    throw new InvalidDataException(
                        "Unable to load the Profiler data prefix for the requested range.");
                }

                var loadedFirstFrame = ProfilerDriver.firstFrameIndex;
                var loadedLastFrame = ProfilerDriver.lastFrameIndex;
                if (loadedFirstFrame != startFrame || loadedLastFrame != endFrame)
                {
                    throw new InvalidDataException(
                        $"Unable to construct the requested range. The loaded range is " +
                        $"{loadedFirstFrame} to {loadedLastFrame}.");
                }

                reportProgress?.Invoke(0.94f, "Saving trimmed data");
                SaveAndValidate(outputPath, frameCount);
                reportProgress?.Invoke(1f, "Complete");
            }
        }

        private static void SaveAndValidate(
            string outputPath,
            int frameCount)
        {
            var outputDirectory = Path.GetDirectoryName(outputPath);
            if (string.IsNullOrEmpty(outputDirectory))
            {
                throw new ArgumentException(
                    "Unable to determine the output directory.",
                    nameof(outputPath));
            }

            Directory.CreateDirectory(outputDirectory);
            var temporaryOutputPath = Path.Combine(
                outputDirectory,
                $".{Path.GetFileNameWithoutExtension(outputPath)}.{Guid.NewGuid():N}.data");

            try
            {
                ProfilerDriver.SaveProfile(temporaryOutputPath);
                if (!File.Exists(temporaryOutputPath)
                    || new FileInfo(temporaryOutputPath).Length == 0)
                {
                    throw new IOException("Failed to save the trimmed Profiler data.");
                }

                UnityProfilerApi.SetMaxFrameHistoryLength(frameCount);
                ProfilerDriver.ClearAllFrames();
                var loaded = ProfilerDriver.LoadProfile(temporaryOutputPath, false);
                var loadedFirstFrame = ProfilerDriver.firstFrameIndex;
                var loadedLastFrame = ProfilerDriver.lastFrameIndex;
                if (!loaded
                    || loadedFirstFrame != 0
                    || loadedLastFrame != frameCount - 1)
                {
                    throw new InvalidDataException(
                        $"Failed to validate the saved Profiler data by reloading it. " +
                        $"The loaded range is {loadedFirstFrame} to {loadedLastFrame}.");
                }

                if (File.Exists(outputPath))
                {
                    File.Replace(temporaryOutputPath, outputPath, null);
                }
                else
                {
                    File.Move(temporaryOutputPath, outputPath);
                }
            }
            finally
            {
                if (File.Exists(temporaryOutputPath))
                {
                    File.Delete(temporaryOutputPath);
                }
            }
        }

        private static int LoadLastFrame(string path)
        {
            UnityProfilerApi.SetMaxFrameHistoryLength(ProbeFrameHistoryLength);
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.LoadProfile(path, false);
            return ProfilerDriver.lastFrameIndex;
        }

        private static void ValidateArguments(
            string sourcePath,
            string outputPath,
            int startFrame,
            int endFrame)
        {
            UnityProfilerApi.EnsureAvailable();

            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                throw new FileNotFoundException(
                    "The input Profiler data was not found.",
                    sourcePath);
            }

            if (string.IsNullOrWhiteSpace(outputPath))
            {
                throw new ArgumentException("Specify an output path.", nameof(outputPath));
            }

            if (!string.Equals(
                    Path.GetExtension(sourcePath),
                    ".data",
                    StringComparison.OrdinalIgnoreCase)
                || !string.Equals(
                    Path.GetExtension(outputPath),
                    ".data",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Input and output files must use the .data extension.");
            }

            if (string.Equals(
                    Path.GetFullPath(sourcePath),
                    Path.GetFullPath(outputPath),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Specify an output path different from the input file.");
            }

            if (startFrame < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(startFrame),
                    "The start frame must be zero or greater.");
            }

            if (endFrame < startFrame)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(endFrame),
                    "The end frame must be greater than or equal to the start frame.");
            }
        }
    }
}
