using NUnit.Framework;
using UnityEngine;

namespace ProfilerDataTrimmer.Editor.Tests
{
    public sealed class FrameRangeSelectionTests
    {
        [Test]
        public void MovingBoundaries_DoesNotInvertSelection()
        {
            var selection = new FrameRangeSelection();
            selection.Initialize(10, 20);

            selection.MoveStartBoundary(30, 0);
            Assert.That(selection.StartFrame, Is.EqualTo(20));

            selection.MoveEndBoundary(5, 40);
            Assert.That(selection.EndFrame, Is.EqualTo(20));
        }

        [Test]
        public void ClampTo_ClampsSelectionToVisibleFrames()
        {
            var selection = new FrameRangeSelection();
            selection.Initialize(2, 30);

            Assert.That(selection.ClampTo(10, 20), Is.True);
            Assert.That(selection.StartFrame, Is.EqualTo(10));
            Assert.That(selection.EndFrame, Is.EqualTo(20));
        }

        [Test]
        public void PositionConversion_MapsGraphEdgesToDomainBoundaries()
        {
            var graphRect = new Rect(100f, 0f, 200f, 50f);

            Assert.That(
                FrameRangeSelection.PositionToBoundaryFrame(
                    graphRect.x,
                    graphRect,
                    50,
                    100),
                Is.EqualTo(50));
            Assert.That(
                FrameRangeSelection.PositionToBoundaryFrame(
                    graphRect.xMax,
                    graphRect,
                    50,
                    100),
                Is.EqualTo(150));
            Assert.That(
                FrameRangeSelection.BoundaryFrameToPosition(
                    100,
                    graphRect,
                    50,
                    100),
                Is.EqualTo(200f));
        }

        [Test]
        public void CalculateGraphRect_UsesCurrentContainerWidth()
        {
            var staleChartRect = new Rect(180f, 42f, 620f, 100f);

            var graphRect = ProfilerWindowTrimmerBridge.CalculateGraphRect(
                staleChartRect,
                new Rect(0f, 0f, 1200f, 300f));

            Assert.That(graphRect.x, Is.EqualTo(180f));
            Assert.That(graphRect.xMax, Is.EqualTo(1200f));
            Assert.That(graphRect.y, Is.EqualTo(42f));
            Assert.That(graphRect.height, Is.EqualTo(100f));
        }

        [Test]
        public void CalculateGraphRect_ClampsChartVerticalBoundsToContainer()
        {
            var graphRect = ProfilerWindowTrimmerBridge.CalculateGraphRect(
                new Rect(180f, -20f, 620f, 360f),
                new Rect(0f, 0f, 1200f, 300f));

            Assert.That(graphRect.yMin, Is.EqualTo(0f));
            Assert.That(graphRect.yMax, Is.EqualTo(300f));
        }

        [Test]
        public void EndBoundaryLine_StaysLeftOfLegacyScrollBar()
        {
            var viewportRect =
                ProfilerWindowTrimmerBridge.CalculateChartsViewportRect(
                    new Rect(0f, 0f, 1267f, 383f),
                    14f);
            var graphRect = ProfilerWindowTrimmerBridge.CalculateGraphRect(
                new Rect(180f, 42f, 620f, 100f),
                viewportRect);
            var endLineRect =
                ProfilerWindowTrimmerBridge.CalculateBoundaryLineRect(
                    graphRect.xMax,
                    graphRect);

            Assert.That(viewportRect.x, Is.EqualTo(0f));
            Assert.That(viewportRect.y, Is.EqualTo(0f));
            Assert.That(viewportRect.width, Is.EqualTo(1253f));
            Assert.That(viewportRect.height, Is.EqualTo(383f));
            Assert.That(graphRect.xMax, Is.EqualTo(1253f));
            Assert.That(endLineRect.xMax, Is.EqualTo(1253f));
        }

        [Test]
        public void CalculateBoundaryLineRect_KeepsEdgeLinesInsideGraph()
        {
            var graphRect = new Rect(180f, 0f, 1020f, 300f);

            var startLineRect =
                ProfilerWindowTrimmerBridge.CalculateBoundaryLineRect(
                    graphRect.xMin,
                    graphRect);
            var endLineRect =
                ProfilerWindowTrimmerBridge.CalculateBoundaryLineRect(
                    graphRect.xMax,
                    graphRect);

            Assert.That(startLineRect.xMin, Is.EqualTo(graphRect.xMin));
            Assert.That(endLineRect.xMax, Is.EqualTo(graphRect.xMax));
        }
    }
}
