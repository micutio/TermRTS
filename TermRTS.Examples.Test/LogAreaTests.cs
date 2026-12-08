using TermRTS.Event;
using TermRTS.Examples.Greenery.Event;
using TermRTS.Examples.Greenery.Ui;
using TermRTS.Ui;
using Xunit;

namespace TermRTS.Examples.Test;

public class LogAreaTests
{
    private sealed class RecordingCanvas(int width, int height) : ICanvas
    {
        public readonly (char Ch, ConsoleColor Fg, ConsoleColor Bg)[,] Cells =
            new (char, ConsoleColor, ConsoleColor)[width, height];

        public void SetCell(
            int x,
            int y,
            char character,
            ConsoleColor fgColor,
            ConsoleColor bgColor)
        {
            Assert.InRange(x, 0, width - 1);
            Assert.InRange(y, 0, height - 1);
            Cells[x, y] = (character, fgColor, bgColor);
        }

        public void SetText(
            int x,
            int y,
            string text,
            bool isCentered,
            ConsoleColor fgColor,
            ConsoleColor bgColor)
        {
            throw new InvalidOperationException("LogArea should render via SetCell within bounds.");
        }
    }

    private sealed class TestableLogArea(int capacity) : LogArea(capacity)
    {
        public void RenderTo(RenderContext ctx)
        {
            RenderSelf(ctx);
        }
    }

    [Fact]
    public void MultilineHelpOutput_StaysWithinBoundsAndDoesNotContainNewlines()
    {
        const int logX = 10;
        const int logY = 2;
        const int logWidth = 20;
        const int logHeight = 6;

        var canvas = new RecordingCanvas(35, 10);
        var logArea = new TestableLogArea(logHeight)
        {
            X = logX,
            Y = logY,
            Width = logWidth,
            Height = logHeight
        };

        logArea.ProcessEvent(new Event<SystemLog>(
            new SystemLog("load loads game.\nsave saves game.\ngo Move drone.\n"), 0));

        var ctx = new RenderContext(canvas, new Rect(logX, logY, logWidth, logHeight));
        logArea.RenderTo(ctx);

        // Nothing should be drawn to the left of logX
        for (var x = 0; x < logX; x++)
        {
            for (var y = 0; y < 10; y++)
            {
                Assert.Equal('\0', canvas.Cells[x, y].Ch);
            }
        }

        // Each line of the help output should start at logX
        Assert.Equal('l', canvas.Cells[logX, logY].Ch);
        Assert.Equal('s', canvas.Cells[logX, logY + 1].Ch);
        Assert.Equal('g', canvas.Cells[logX, logY + 2].Ch);
    }

    [Fact]
    public void ConsecutiveLogEntries_AlternateFullRowBackgroundColors()
    {
        const int width = 12;
        const int height = 4;

        var canvas = new RecordingCanvas(width, height);
        var logArea = new TestableLogArea(height)
        {
            X = 0,
            Y = 0,
            Width = width,
            Height = height
        };

        // First entry wraps across 2 lines
        logArea.ProcessEvent(new Event<SystemLog>(new SystemLog("first entry wraps here"), 0));
        // Second entry is 1 line
        logArea.ProcessEvent(new Event<SystemLog>(new SystemLog("second"), 0));

        var ctx = new RenderContext(canvas, new Rect(0, 0, width, height));
        logArea.RenderTo(ctx);

        var firstEntryBg = canvas.Cells[0, 0].Bg;
        var secondEntryBg = canvas.Cells[0, 2].Bg;

        Assert.NotEqual(firstEntryBg, secondEntryBg);

        // Both wrapped rows of the first entry must share the same background across the entire row
        for (var x = 0; x < width; x++)
        {
            Assert.Equal(firstEntryBg, canvas.Cells[x, 0].Bg);
            Assert.Equal(firstEntryBg, canvas.Cells[x, 1].Bg);
            Assert.Equal(secondEntryBg, canvas.Cells[x, 2].Bg);
        }
    }
}
