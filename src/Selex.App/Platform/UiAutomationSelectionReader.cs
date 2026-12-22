using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using Selex.Core;

namespace Selex.App.Platform;

internal sealed class UiAutomationSelectionReader : IUiAutomationReader
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(120);

    public async Task<string?> TryReadSelectedTextAsync(CancellationToken cancellationToken)
    {
        var readTask = Task.Run(() => ReadSelectionCore(), cancellationToken);
        try
        {
            return await readTask.WaitAsync(Timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            return null;
        }
    }

    private static string? ReadSelectionCore()
    {
        try
        {
            var focused = AutomationElement.FocusedElement;
            if (focused is null)
            {
                return null;
            }

            if (!focused.TryGetCurrentPattern(TextPattern.Pattern, out var patternObj) ||
                patternObj is not TextPattern textPattern)
            {
                return null;
            }

            var ranges = textPattern.GetSelection();
            if (ranges is null || ranges.Length == 0)
            {
                return null;
            }

            var parts = new List<string>(ranges.Length);
            foreach (var range in ranges)
            {
                var chunk = range.GetText(TranslationUrlBuilder.MaxTextLength + 128);
                if (!string.IsNullOrWhiteSpace(chunk))
                {
                    parts.Add(chunk);
                }
            }

            return parts.Count == 0 ? null : string.Join("\n", parts);
        }
        catch
        {
            return null;
        }
    }
}
