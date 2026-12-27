// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <content>
/// Where a statement is in its format.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    /// <summary>
    /// Where a statement is in its format: which part comes next, in which
    /// round of which group, and where the format starts again when it is
    /// used up and items are left. It is the one place the order of a
    /// format's parts is followed, for every statement that has one.
    /// </summary>
    /// <remarks>
    /// It gives a statement the parts it has to act on, one at a time, and
    /// acts on none itself: what a blank, a position, a slash or a constant
    /// does differs between reading and writing, and is the statement's.
    /// </remarks>
    internal struct FormatCursor
    {
        private readonly List<Frame>? _frames;
        private readonly int _reversion;
        private bool _sawData;

        /// <summary>Initializes a new instance of the <see cref="FormatCursor"/> struct, at the start of a format.</summary>
        /// <param name="frames">A list to keep the groups being followed in, which is emptied first.</param>
        /// <param name="format">The format's parts, or nothing where it could not be read: the cursor then has no part to give.</param>
        /// <param name="reversion">The part the format starts again at.</param>
        public FormatCursor(List<Frame> frames, List<FormatItem>? format, int reversion)
        {
            frames.Clear();
            if (format is not null)
            {
                frames.Add(new Frame(format, 1));
            }

            _frames = frames;
            _reversion = reversion;
            _sawData = false;
        }

        /// <summary>Gets the list the groups are kept in, for whoever lent it to have back; nothing where the cursor was given none.</summary>
        public readonly List<Frame>? Frames => _frames;

        /// <summary>
        /// Gives the next part the statement has to act on: one that takes
        /// a value of the list, or one that does something by itself, a
        /// blank, a position, a sign, a slash, a scale, a constant. Groups,
        /// counts and colons are followed here and never given.
        /// </summary>
        /// <param name="atEnd">Whether the list has no more items: the format is then followed as far as its next part that takes a value, or a colon, and no further.</param>
        /// <param name="endsRecord">Whether the format was used up with items left and starts again, which ends the record: the statement ends it and asks again.</param>
        /// <returns>The part, or nothing where there is none to act on now.</returns>
        public FormatItem? Next(bool atEnd, out bool endsRecord)
        {
            endsRecord = false;
            if (_frames is null || _frames.Count == 0)
            {
                return null;
            }

            while (true)
            {
                // The frame is changed where it lies in the list, which is
                // looked at again after anything is added or taken away.
                ref var frame = ref CollectionsMarshal.AsSpan(_frames)[^1];
                if (frame.Index == frame.Items.Count)
                {
                    if (_frames.Count > 1)
                    {
                        if (--frame.Rounds > 0)
                        {
                            frame.Index = 0;
                        }
                        else
                        {
                            _frames.RemoveAt(_frames.Count - 1);
                        }

                        continue;
                    }

                    // A format that took no item of the list would never
                    // take one, however often it started again.
                    if (atEnd || !_sawData)
                    {
                        return null;
                    }

                    _sawData = false;
                    frame.Index = _reversion;
                    endsRecord = true;
                    return null;
                }

                var item = frame.Items[frame.Index];
                switch (item.Kind)
                {
                    case FormatKind.Group:
                        frame.Index++;
                        _frames.Add(new Frame(item.Items, item.Repeat));
                        break;
                    case FormatKind.Colon:
                        if (atEnd)
                        {
                            return null;
                        }

                        frame.Index++;
                        break;
                    case FormatKind.Skip or FormatKind.Tab or FormatKind.Sign or FormatKind.Slash or FormatKind.Dollar
                        or FormatKind.Scale or FormatKind.Blanks or FormatKind.Literal:
                        frame.Index++;
                        return item;
                    default:
                        if (atEnd)
                        {
                            return null;
                        }

                        if (frame.Used == 0)
                        {
                            frame.Used = item.Repeat;
                        }

                        if (--frame.Used == 0)
                        {
                            frame.Index++;
                        }

                        _sawData = true;
                        return item;
                }
            }
        }
    }
}
