// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Fortrania.Runtime;

/// <content>
/// Formatted transfer in sequence: text, a record to a line. A statement
/// names its unit and its format, passes its items one by one, and ends;
/// the format is followed as the items come, so that each item meets the
/// part of the format that is its turn. Text is bytes throughout; they are
/// decoded only for the screen and encoded only from the keyboard.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    private const int EndOfFile = -1;
    private const int FormatError = 5006;
    private const int PastEndOfFile = 5008;
    private const int BadValue = 5010;

    private const byte Blank = (byte)' ';

    // The formats read last, each as it was written and as it was read,
    // since a statement is mostly run again with the format it had, and a
    // procedure has a handful of them that it uses in turn.
    private ParsedFormat?[] _formats = new ParsedFormat?[DefaultFormatCacheSize];
    private int _formatReplaced;

    // The record a unit's reading found last: where its bytes lie.
    private byte[] _input = [];
    private int _inputStart;
    private int _inputLength;

    private byte[] _newLineBytes = Encoding.ASCII.GetBytes(Environment.NewLine);
    private string _newLine = Environment.NewLine;

    /// <summary>
    /// Gets or sets what ends a record written as text. By default it is
    /// the running platform's line ending, which is what the reference
    /// compiler writes there. Whatever it is set to, a record read may end
    /// in a line feed, a carriage return, or the two together.
    /// </summary>
    public string NewLine
    {
        get
        {
            return _newLine;
        }

        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _newLine = value;
            _newLineBytes = Encoding.UTF8.GetBytes(value);
        }
    }

    /// <summary>
    /// Gets or sets where unit 6 writes while no file is opened on it. It
    /// is this context's own, and comes before any provider. By default it
    /// is <see langword="null"/>: the providers are then asked for the
    /// screen when the unit is first used, and where none gives one, what
    /// is written is dropped. An instance is one of perhaps many in a
    /// program, and the console is the program's.
    /// </summary>
    /// <remarks>
    /// A writer given to several contexts is to be safe for several
    /// threads, as the console's are and as <see cref="TextWriter.Synchronized"/>
    /// makes one. A record is written to it in one call, line ending and
    /// all, so its lines then come out whole, in no promised order.
    /// </remarks>
    public TextWriter? Output { get; set; }

    /// <summary>Gets or sets where unit 0 writes while no file is opened on it; by default <see langword="null"/>, and then as <see cref="Output"/> is.</summary>
    public TextWriter? Error { get; set; }

    /// <summary>Gets or sets where unit 5 reads while no file is opened on it; by default <see langword="null"/>: the providers are then asked for the keyboard, and where none gives one, a read finds the end of the file.</summary>
    public TextReader? Input { get; set; }

    /// <summary>
    /// Sets units 6, 0 and 5 to the console's output, error output and
    /// input, as a FORTRAN program run on its own has them.
    /// </summary>
    public void UseConsole()
    {
        Output = Console.Out;
        Error = Console.Error;
        Input = Console.In;
    }

    // Makes what was written last the end of the file, as writing in
    // sequence does.
    private void Settle(Unit unit)
    {
        // A record a statement left open is ended first, as the
        // reference compiler ends it. What takes bytes in the order they
        // come, the screen, is left as it is, as it is there.
        if (unit.HasOpenRecord)
        {
            unit.HasOpenRecord = false;
            if (unit.CanSeek)
            {
                unit.File.Write(unit.Position, _newLineBytes);
                unit.Position += _newLineBytes.Length;
                unit.HasWritten = true;
            }
        }

        if (unit.HasWritten)
        {
            unit.HasWritten = false;
            unit.File.Truncate(unit.Position);
        }
    }

    // Finds the next line of a file, whichever of the three endings it
    // has, and leaves the unit after it. False at the end of the file.
    private bool ReadLine(Unit unit)
    {
        unit.Buffer ??= new byte[4096];
        var offset = unit.Position - unit.BufferStart;
        if (unit.BufferStart < 0 || offset < 0 || offset > unit.BufferCount)
        {
            unit.BufferStart = unit.Position;
            unit.BufferCount = unit.File.Read(unit.Position, unit.Buffer);
            unit.BufferEndsFile = unit.BufferCount < unit.Buffer.Length;
            offset = 0;
        }

        var start = (int)offset;
        var scanned = 0;
        while (true)
        {
            var window = unit.Buffer.AsSpan(start, unit.BufferCount - start);
            var end = window[scanned..].IndexOfAny((byte)'\r', (byte)'\n');
            var needsMore = end < 0;
            if (!needsMore)
            {
                end += scanned;
                var ending = 1;
                if (window[end] == '\r')
                {
                    // A line feed after it belongs to the same ending, and
                    // may not have been read yet.
                    if (end + 1 < window.Length)
                    {
                        ending = window[end + 1] == '\n' ? 2 : 1;
                    }
                    else
                    {
                        needsMore = !unit.BufferEndsFile;
                    }
                }

                if (!needsMore)
                {
                    SetInput(unit.Buffer, start, end);
                    unit.Position += end + ending;
                    return true;
                }

                scanned = end;
            }
            else
            {
                scanned = window.Length;
            }

            if (unit.BufferEndsFile)
            {
                // The last line may have no ending at all.
                if (window.Length == 0)
                {
                    return false;
                }

                SetInput(unit.Buffer, start, window.Length);
                unit.Position += window.Length;
                return true;
            }

            // The line runs past what has been read: it is moved to the
            // front, into a larger buffer if it fills this one, and more
            // of the file is read behind it.
            var kept = unit.BufferCount - start;
            var buffer = kept == unit.Buffer.Length ? new byte[unit.Buffer.Length * 2] : unit.Buffer;
            unit.Buffer.AsSpan(start, kept).CopyTo(buffer);
            unit.Buffer = buffer;
            unit.BufferStart += start;
            start = 0;

            var read = unit.File.Read(unit.BufferStart + kept, buffer.AsSpan(kept));
            unit.BufferEndsFile = read < buffer.Length - kept;
            unit.BufferCount = kept + read;
        }
    }

    // Finds the next line of a file that cannot seek, and asks the file
    // for more only when it holds no whole line, so that nothing is taken
    // from a keyboard before the program wants it. False at the end.
    private bool ReadLineInSequence(Unit unit)
    {
        unit.Buffer ??= new byte[4096];
        while (true)
        {
            var pending = unit.Buffer.AsSpan(unit.BufferTaken, unit.BufferCount - unit.BufferTaken);
            if (unit.SkipsLineFeed && pending.Length > 0)
            {
                unit.SkipsLineFeed = false;
                if (pending[0] == '\n')
                {
                    unit.BufferTaken++;
                    unit.Position++;
                    continue;
                }
            }

            var end = pending.IndexOfAny((byte)'\r', (byte)'\n');
            if (end >= 0)
            {
                // A line feed after a carriage return belongs to the same
                // ending. One that has not come yet is not waited for,
                // which at a keyboard would be the next line: it is
                // skipped when it comes.
                var ending = 1;
                if (pending[end] == '\r')
                {
                    if (end + 1 < pending.Length)
                    {
                        ending = pending[end + 1] == '\n' ? 2 : 1;
                    }
                    else
                    {
                        unit.SkipsLineFeed = true;
                    }
                }

                SetInput(unit.Buffer, unit.BufferTaken, end);
                unit.BufferTaken += end + ending;
                unit.Position += end + ending;
                return true;
            }

            // No whole line is held: what there is of one is moved to the
            // front, into a larger buffer if it fills this one, and more is
            // read behind it.
            var kept = pending.Length;
            var buffer = kept == unit.Buffer.Length ? new byte[unit.Buffer.Length * 2] : unit.Buffer;
            pending.CopyTo(buffer);
            unit.Buffer = buffer;
            unit.BufferTaken = 0;
            unit.BufferCount = kept;

            var read = unit.File.Read(unit.Position + kept, buffer.AsSpan(kept));
            if (read == 0)
            {
                // The last line may have no ending at all.
                if (kept == 0)
                {
                    return false;
                }

                SetInput(buffer, 0, kept);
                unit.Position += kept;
                unit.BufferCount = 0;
                return true;
            }

            unit.BufferCount = kept + read;
        }
    }

    // What a unit a program starts with is while no file is opened on it.
    // It is made when the unit is first used and kept; a host that sets
    // the context's own writer or reader afterwards has it made again.
    private Unit? FindStandard(FortranProgramUnit programUnit, int unit, out int status)
    {
        status = 0;
        var which = unit switch
        {
            5 => FortranStandardIO.Input,
            6 => FortranStandardIO.Output,
            _ => FortranStandardIO.Error,
        };
        object source = which switch
        {
            FortranStandardIO.Input => Input,
            FortranStandardIO.Output => Output,
            _ => (object?)Error,
        } ?? _io;

        var index = (int)which - 1;
        return _standardUnits[index] is { } made && ReferenceEquals(_standardSources[index], source)
            ? made
            : MakeStandard(programUnit, unit, which, source, out status);
    }

    // The context's own writer or reader first, then the providers, asked
    // once; where none gives one, a file that drops what is written and
    // is at its end when read.
    private Unit? MakeStandard(FortranProgramUnit programUnit, int unit, FortranStandardIO which, object source, out int status)
    {
        status = 0;
        var index = (int)which - 1;
        ReleaseStandard(index);

        FortranFile file;
        IFortranFileConnection? connection = null;
        try
        {
            switch (source)
            {
                case TextWriter writer:
                    file = new TextWriterFile(writer);
                    break;
                case TextReader reader:
                    file = new TextReaderFile(reader);
                    break;
                default:
                    var request = new FortranFileRequest { IO = this, ProgramUnit = programUnit, Unit = unit, StandardIO = which };
                    Context?.SuspendCallScope();
                    try
                    {
                        file = _io.TryResolve(in request, out connection) ? connection.Open() : FortranFile.NullConsole;
                    }
                    finally
                    {
                        Context?.ResumeCallScope();
                    }

                    break;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            connection?.Dispose();
            status = Fail(ToStatus(exception), $"Unit {unit} could not be given its screen or keyboard: {exception.Message}");
            return null;
        }

        var name = which switch
        {
            FortranStandardIO.Input => "stdin",
            FortranStandardIO.Output => "stdout",
            _ => "stderr",
        };
        var made = new Unit(unit, GuardFile(file), connection, name, isDirect: false, isFormatted: true, isScratch: false, recordLength: 0) { StandardIO = which };
        _standardUnits[index] = made;
        _standardSources[index] = source;
        return made;
    }

    private void SetInput(byte[] bytes, int start, int length)
    {
        _input = bytes;
        _inputStart = start;
        _inputLength = length;
    }

    // A place in a list of format items: the item whose turn it is, how
    // often that item is still to be used, and how often the list is
    // still to be gone through.
    internal struct Frame(List<FormatItem> items, int rounds)
    {
        public readonly List<FormatItem> Items = items;
        public int Index;
        public int Used;
        public int Rounds = rounds;
    }

    // A format as it was written, its parts, and the part it starts again
    // at when it is used up with items left.
    private sealed class ParsedFormat(byte[] text, List<FormatItem>? items, int reversion)
    {
        public byte[] Text { get; } = text;

        public List<FormatItem>? Items { get; } = items;

        public int Reversion { get; } = reversion;
    }
}
