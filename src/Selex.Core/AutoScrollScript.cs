using System.Text.Json;

namespace Selex.Core;

public static class AutoScrollScript
{
    public const int TimeoutMs = 1200;

    public static string Build(TranslationEngine engine, string targetLanguage, bool enabled)
    {
        if (!enabled)
        {
            return string.Empty;
        }

        var target = LanguageCatalog.GetTarget(targetLanguage);
        var langCode = engine == TranslationEngine.DeepL
            ? target.DeepLTargetCode
            : target.GoogleCode;
        var langLiteral = JsonSerializer.Serialize(langCode);

        var selectorExpr = engine == TranslationEngine.DeepL
            ? "['d-textarea[name=\"target\"]', '[data-testid=\"translator-target-input\"]', '[lang^=' + langPrefix + ']']"
            : "['[data-result-index]', 'main [lang=\"' + lang + '\"]', 'main [lang^=\"' + langPrefix + '\"]', '[role=\"region\"] [lang^=\"' + langPrefix + '\"]']";

        // Non-destructive scroll only: leaves Google/DeepL branding, headers, and DOM intact.
        return $$"""
        (() => {
          const lang = {{langLiteral}};
          const langPrefix = lang.split('-')[0];
          const selectors = {{selectorExpr}};
          let done = false;

          const findTarget = () => {
            for (const selector of selectors) {
              const el = document.querySelector(selector);
              if (el && (el.innerText || '').trim().length > 0) {
                return el;
              }
            }
            return null;
          };

          const tryScroll = () => {
            if (done) return true;
            const target = findTarget();
            if (!target) return false;
            done = true;
            const container = target.closest('[role="region"], section, c-wiz') || target;
            container.scrollIntoView({ behavior: 'instant', block: 'start' });
            observer.disconnect();
            clearTimeout(timer);
            return true;
          };

          const observer = new MutationObserver(() => { tryScroll(); });
          const timer = setTimeout(() => {
            done = true;
            observer.disconnect();
          }, {{TimeoutMs}});

          if (!tryScroll() && document.documentElement) {
            observer.observe(document.documentElement, { childList: true, subtree: true });
          }
        })();
        """;
    }

    public static string BuildEscapeListener() =>
        """
        (() => {
          if (window.__selexEscBound) return;
          window.__selexEscBound = true;
          window.addEventListener('keydown', (event) => {
            if (event.key === 'Escape' && window.chrome && window.chrome.webview) {
              event.preventDefault();
              window.chrome.webview.postMessage('close');
            }
          }, true);
        })();
        """;
}
