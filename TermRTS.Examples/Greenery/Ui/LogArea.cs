using System.Text;
using TermRTS.Data;
using TermRTS.Event;
using TermRTS.Io;
using TermRTS.Storage;
using TermRTS.Ui;

namespace TermRTS.Examples.Greenery.Ui;

// TODO: Implementation Ideas
//       - make it scrollable?
// TODO: Move log area to the bottom of the screen?
public class LogArea(int capacity) : UiElementBase, IEventSink
{
    #region Types

    private readonly record struct LogEntry(string Message, bool IsAltBg);

    private readonly record struct LogLine(string Text, bool IsAltBg);

    #endregion

    #region IEventSink Members

    public void ProcessEvent(IEvent evt)
    {
        if (evt is not Event<SystemLog>(var logContent)) return;

        AddLogEntry(Width, logContent.Content);
        IsRequireRender = true;
    }

    #endregion

    #region Fields

    private static readonly ConsoleColor DefaultFg = ConsoleColor.Gray;
    private static readonly ConsoleColor DefaultBg = ConsoleColor.Black;
    private static readonly ConsoleColor AltBg = ConsoleColor.DarkGray;

    private RingBuffer<LogEntry> _entries = new(Math.Max(capacity, 1));
    private RingBuffer<LogLine> _buffer = new(Math.Max(capacity, 1));
    private bool _isAltBg;

    #endregion

    #region Public Methods

    /// <summary>
    ///     Adds a log entry to the log. Depending on length and newlines, it may be distributed over several lines.
    /// </summary>
    public void AddLogEntry(int lineWidth, string message)
    {
        _isAltBg = !_isAltBg;
        var entry = new LogEntry(message, _isAltBg);
        _entries.PushBack(entry);
        AppendWrappedEntry(lineWidth, entry);
    }

    public void UpdateLayout(int newWidth, int newHeight)
    {
        var targetCapacity = Math.Max(newHeight, 1);
        var entries = _entries.ToArray();
        if (targetCapacity > _entries.Capacity)
        {
            _entries = new RingBuffer<LogEntry>(targetCapacity);
            foreach (var entry in entries) _entries.PushBack(entry);
        }

        _buffer = new RingBuffer<LogLine>(targetCapacity);
        foreach (var entry in entries) AppendWrappedEntry(newWidth, entry);
    }

    #endregion

    #region Private Methods

    private void AppendWrappedEntry(int lineWidth, LogEntry entry)
    {
        var maxWidth = Math.Max(lineWidth, 1);
        var normalized = entry.Message.Replace("\r\n", "\n").TrimEnd('\n');
        var paragraphs = normalized.Split('\n');

        foreach (var paragraph in paragraphs)
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                _buffer.PushBack(new LogLine(string.Empty, entry.IsAltBg));
                continue;
            }

            var currentLine = new StringBuilder();
            foreach (var rawWord in words)
            {
                var word = rawWord;
                while (word.Length > 0)
                {
                    if (currentLine.Length == 0)
                    {
                        if (word.Length <= maxWidth)
                        {
                            currentLine.Append(word);
                            word = string.Empty;
                        }
                        else
                        {
                            _buffer.PushBack(new LogLine(word[..maxWidth], entry.IsAltBg));
                            word = word[maxWidth..];
                        }
                    }
                    else if (currentLine.Length + 1 + word.Length <= maxWidth)
                    {
                        currentLine.Append(' ').Append(word);
                        word = string.Empty;
                    }
                    else
                    {
                        _buffer.PushBack(new LogLine(currentLine.ToString(), entry.IsAltBg));
                        currentLine.Clear();
                    }
                }
            }

            if (currentLine.Length > 0)
                _buffer.PushBack(new LogLine(currentLine.ToString(), entry.IsAltBg));
        }
    }

    #endregion

    #region UiElementBase Members

    public override void UpdateSelfFromComponents(
        in IReadonlyStorage componentStorage,
        double timeStepSizeMs,
        double howFarIntoNextFramePercent)
    {
        // Does not require components to work.
    }

    protected override void RenderSelf(RenderContext ctx)
    {
        var idx = 0;
        foreach (var line in _buffer)
        {
            if (idx >= Height) break;

            var bgColor = line.IsAltBg ? AltBg : DefaultBg;
            var text = line.Text;

            for (var i = 0; i < Width; i++)
            {
                var ch = i < text.Length ? text[i] : Cp437.WhiteSpace;
                ctx.Draw(i, idx, ch, DefaultFg, bgColor);
            }

            idx++;
        }

        for (; idx < Height; idx++)
        {
            for (var i = 0; i < Width; i++)
                ctx.Draw(i, idx, Cp437.WhiteSpace, DefaultFg, DefaultBg);
        }
    }

    protected override void OnXChanged()
    {
        IsRequireRender = true;
        IsRequireRootRender = true;
    }

    protected override void OnYChanged()
    {
        IsRequireRender = true;
        IsRequireRootRender = true;
    }

    protected override void OnWidthChanged()
    {
        UpdateLayout(Width, Height);
        IsRequireRender = true;
        IsRequireRootRender = true;
    }

    protected override void OnHeightChanged()
    {
        UpdateLayout(Width, Height);
        IsRequireRender = true;
        IsRequireRootRender = true;
    }

    #endregion
}
