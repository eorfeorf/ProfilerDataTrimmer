using UnityEngine;

namespace ProfilerDataTrimmer.Editor
{
    internal sealed class FrameRangeSelection
    {
        public int StartFrame { get; private set; }

        public int EndFrame { get; private set; }

        public void Initialize(int firstFrame, int lastFrame)
        {
            StartFrame = firstFrame;
            EndFrame = lastFrame;
        }

        public bool ClampTo(int firstFrame, int lastFrame)
        {
            if (firstFrame < 0 || lastFrame < firstFrame)
            {
                return false;
            }

            StartFrame = Mathf.Clamp(StartFrame, firstFrame, lastFrame);
            EndFrame = Mathf.Clamp(EndFrame, StartFrame, lastFrame);
            return true;
        }

        public void MoveStartBoundary(int boundaryFrame, int firstFrame)
        {
            StartFrame = Mathf.Clamp(boundaryFrame, firstFrame, EndFrame);
        }

        public void MoveEndBoundary(int boundaryFrame, int lastFrame)
        {
            EndFrame = Mathf.Clamp(boundaryFrame - 1, StartFrame, lastFrame);
        }

        public static int PositionToBoundaryFrame(
            float position,
            Rect graphRect,
            int firstDomainFrame,
            int frameCount)
        {
            var normalizedPosition = Mathf.Clamp01(
                (position - graphRect.x) / graphRect.width);
            return firstDomainFrame
                + Mathf.RoundToInt(normalizedPosition * frameCount);
        }

        public static float BoundaryFrameToPosition(
            int boundaryFrame,
            Rect graphRect,
            int firstDomainFrame,
            int frameCount)
        {
            var normalizedPosition = Mathf.Clamp01(
                (float)(boundaryFrame - firstDomainFrame) / frameCount);
            return graphRect.x + (graphRect.width * normalizedPosition);
        }
    }
}
