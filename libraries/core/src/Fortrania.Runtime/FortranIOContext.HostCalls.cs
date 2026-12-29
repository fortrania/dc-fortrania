// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Diagnostics.CodeAnalysis;

namespace Fortrania.Runtime;

/// <content>
/// What the input and output calls of a host's: a file, what a file is
/// made over, a provider of files and its connections, and whoever
/// listens as a file closes. Any of them may call back into a library,
/// so each is called with the context's call scope suspended: a
/// procedure reached meanwhile is given a call scope of its own, and
/// does not take the buffers or the statement of the call that is
/// running.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranIOContext
{
    // What a request's name stands for: to this context's own FortranIO
    // where one is set and takes the file, and to the shared one
    // otherwise. A context with none of its own asks the shared one and
    // nothing more, as it did before there were any.
    private bool TryResolve(in FortranFileRequest request, [NotNullWhen(true)] out IFortranFileConnection? connection)
    {
        Context?.SuspendCallScope();
        try
        {
            return (Local is { } local && local.TryResolve(in request, out connection)) || _io.TryResolve(in request, out connection);
        }
        finally
        {
            Context?.ResumeCallScope();
        }
    }

    private bool Exists(IFortranFileConnection connection)
    {
        Context?.SuspendCallScope();
        try
        {
            return connection.Exists();
        }
        finally
        {
            Context?.ResumeCallScope();
        }
    }

    private FortranFile OpenFile(IFortranFileConnection connection)
    {
        Context?.SuspendCallScope();
        try
        {
            return connection.Open();
        }
        finally
        {
            Context?.ResumeCallScope();
        }
    }

    private void DeleteFile(IFortranFileConnection connection, FortranProgramUnit programUnit)
    {
        Context?.SuspendCallScope();
        try
        {
            connection.Delete(programUnit);
        }
        finally
        {
            Context?.ResumeCallScope();
        }
    }

    // The file a unit holds, for the one that was opened: itself where
    // nothing of a host's is behind it, and otherwise one that suspends
    // the call scope around every call to it. An input and output of no
    // context has no call scope.
    private FortranFile GuardFile(FortranFile file) =>
        Context is { } context && file.CanCallBack ? new SuspendingFile(file, context) : file;

    // A file that suspends the call scope while the one it stands before
    // is called. A call that throws resumes it too: the input and output
    // turns some of what a file throws into a status and goes on.
    private sealed class SuspendingFile(FortranFile inner, FortranContext context) : DelegatingFortranFile(inner)
    {
        public override long Length
        {
            get
            {
                context.SuspendCallScope();
                try
                {
                    return Inner.Length;
                }
                finally
                {
                    context.ResumeCallScope();
                }
            }
        }

        public override bool IsSynchronized => Inner.IsSynchronized;

        public override int Read(long offset, Span<byte> buffer)
        {
            context.SuspendCallScope();
            try
            {
                return Inner.Read(offset, buffer);
            }
            finally
            {
                context.ResumeCallScope();
            }
        }

        public override void Write(long offset, ReadOnlySpan<byte> buffer)
        {
            context.SuspendCallScope();
            try
            {
                Inner.Write(offset, buffer);
            }
            finally
            {
                context.ResumeCallScope();
            }
        }

        public override void Truncate(long length)
        {
            context.SuspendCallScope();
            try
            {
                Inner.Truncate(length);
            }
            finally
            {
                context.ResumeCallScope();
            }
        }

        public override void Flush()
        {
            context.SuspendCallScope();
            try
            {
                Inner.Flush();
            }
            finally
            {
                context.ResumeCallScope();
            }
        }

        protected override void Dispose(bool disposing)
        {
            context.SuspendCallScope();
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                context.ResumeCallScope();
            }
        }
    }
}
