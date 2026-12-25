// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <content>
/// Complex values as items of a statement that transfers text. Under a
/// format a complex value is two real ones, its parts, each with an edit
/// descriptor of its own. List-directed it is one value, the two parts in
/// parentheses with a comma between.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    /// <summary>Writes a complex value as the next item, or under a format as the next two.</summary>
    /// <param name="value">The value.</param>
    public void Write(FortranComplex value)
    {
        if (_isList)
        {
            ListWriteComplex(value.Real, value.Imaginary, 16, 9, 2);
        }
        else
        {
            Write(value.Real);
            Write(value.Imaginary);
        }
    }

    /// <summary>Writes a complex value of double precision as the next item, or under a format as the next two.</summary>
    /// <param name="value">The value.</param>
    public void Write(FortranDoubleComplex value)
    {
        if (_isList)
        {
            ListWriteComplex(value.Real, value.Imaginary, 25, 17, 3);
        }
        else
        {
            Write(value.Real);
            Write(value.Imaginary);
        }
    }

    /// <summary>Writes the elements of a complex array as the next items.</summary>
    /// <param name="values">The first element.</param>
    /// <param name="count">The number of elements.</param>
    public void Write(FortranComplex* values, int count)
    {
        for (var index = 0; index < count; index++)
        {
            Write(values[index]);
        }
    }

    /// <summary>Writes the elements of a complex array of double precision as the next items.</summary>
    /// <param name="values">The first element.</param>
    /// <param name="count">The number of elements.</param>
    public void Write(FortranDoubleComplex* values, int count)
    {
        for (var index = 0; index < count; index++)
        {
            Write(values[index]);
        }
    }

    /// <summary>Reads a complex value as the next item, or under a format as the next two.</summary>
    /// <param name="value">Where it goes. A part that is not read keeps the value it has.</param>
    public void Read(FortranComplex* value)
    {
        if (!_isList)
        {
            Read((float*)value, 2);
            return;
        }

        double real;
        double imaginary;
        if (ListReadComplex(&real, &imaginary))
        {
            *value = new FortranComplex((float)real, (float)imaginary);
        }
    }

    /// <summary>Reads a complex value of double precision as the next item, or under a format as the next two.</summary>
    /// <param name="value">Where it goes. A part that is not read keeps the value it has.</param>
    public void Read(FortranDoubleComplex* value)
    {
        if (!_isList)
        {
            Read((double*)value, 2);
            return;
        }

        double real;
        double imaginary;
        if (ListReadComplex(&real, &imaginary))
        {
            *value = new FortranDoubleComplex(real, imaginary);
        }
    }

    /// <summary>Reads the elements of a complex array as the next items.</summary>
    /// <param name="values">The first element.</param>
    /// <param name="count">The number of elements.</param>
    public void Read(FortranComplex* values, int count)
    {
        for (var index = 0; index < count; index++)
        {
            Read(values + index);
        }
    }

    /// <summary>Reads the elements of a complex array of double precision as the next items.</summary>
    /// <param name="values">The first element.</param>
    /// <param name="count">The number of elements.</param>
    public void Read(FortranDoubleComplex* values, int count)
    {
        for (var index = 0; index < count; index++)
        {
            Read(values + index);
        }
    }

    // A complex value of a list: the two parts in parentheses, set to the
    // right of a field as wide as two real numbers of the list and three
    // characters more, which is where the reference compiler puts it.
    private void ListWriteComplex(double real, double imaginary, int width, int digits, int exponentDigits)
    {
        // Each part with room for a digit more than a number by itself
        // has, the parentheses and the comma.
        Span<byte> text = stackalloc byte[(2 * (width + digits + exponentDigits + 16)) + 3];
        var length = 0;
        text[length++] = (byte)'(';
        length += NumberEditing.ListDirectedPart(real, width, digits, exponentDigits, text[length..]);
        text[length++] = (byte)',';
        length += NumberEditing.ListDirectedPart(imaginary, width, digits, exponentDigits, text[length..]);
        text[length++] = (byte)')';

        var whole = (2 * width) + 3;
        Span<byte> field = stackalloc byte[Math.Max(whole, length)];
        field.Fill((byte)' ');
        text[..length].CopyTo(field[Math.Max(whole - length, 0)..]);
        ListWriteNumber(field);
    }
}
