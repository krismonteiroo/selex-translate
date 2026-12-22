using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Selex.Core;

namespace Selex.App.Platform;

internal sealed class Win32ClipboardAccess : IClipboardAccess
{
    private readonly Control _staInvoker;

    public Win32ClipboardAccess(Control staInvoker)
    {
        _staInvoker = staInvoker;
    }

    public ClipboardSnapshot CaptureSnapshot() => InvokeOnSta(() =>
    {
        return RetryClipboard(() =>
        {
            if (Clipboard.ContainsText())
            {
                return ClipboardSnapshot.FromText(Clipboard.GetText());
            }

            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList();
                var list = new List<string>(files.Count);
                foreach (var path in files)
                {
                    if (!string.IsNullOrEmpty(path))
                    {
                        list.Add(path);
                    }
                }

                return list.Count > 0 ? ClipboardSnapshot.FromFiles(list) : ClipboardSnapshot.Empty;
            }

            return ClipboardSnapshot.Empty;
        }, ClipboardSnapshot.Empty);
    });

    public void SetText(string text) => InvokeOnSta(() =>
    {
        RetryClipboard(() =>
        {
            Clipboard.SetText(text, TextDataFormat.UnicodeText);
            return true;
        }, false);
    });

    public string? TryGetText() => InvokeOnSta(() =>
    {
        return RetryClipboard<string?>(() =>
            Clipboard.ContainsText() ? Clipboard.GetText() : null, null);
    });

    public void RestoreSnapshot(ClipboardSnapshot snapshot) => InvokeOnSta(() =>
    {
        RetryClipboard(() =>
        {
            if (snapshot.IsEmpty)
            {
                Clipboard.Clear();
            }
            else if (snapshot.Text is not null)
            {
                Clipboard.SetText(snapshot.Text, TextDataFormat.UnicodeText);
            }
            else if (snapshot.FileDropPaths is { Count: > 0 })
            {
                var collection = new StringCollection();
                foreach (var path in snapshot.FileDropPaths)
                {
                    collection.Add(path);
                }

                Clipboard.SetFileDropList(collection);
            }
            else
            {
                Clipboard.Clear();
            }

            return true;
        }, false);
    });

    private T InvokeOnSta<T>(Func<T> action)
    {
        if (!_staInvoker.InvokeRequired)
        {
            return action();
        }

        return (T)_staInvoker.Invoke(action);
    }

    private void InvokeOnSta(Action action)
    {
        if (!_staInvoker.InvokeRequired)
        {
            action();
            return;
        }

        _staInvoker.Invoke(action);
    }

    private static T RetryClipboard<T>(Func<T> action, T fallback)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                return action();
            }
            catch (ExternalException)
            {
                Thread.Sleep(15);
            }
            catch (ThreadStateException)
            {
                return fallback;
            }
        }

        return fallback;
    }
}
