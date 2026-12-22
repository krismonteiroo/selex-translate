using System.Text.Json;

namespace Selex.Core;

public static class AutoScrollScript
{
    public const int TimeoutMs = 4000;

    public static string Build(
        TranslationEngine engine,
        string targetLanguage,
        bool enabled,
        int scrollOffsetPx = 0)
    {
        if (!enabled)
        {
            return string.Empty;
        }

        var (langLiteral, selectorExpr) = GetTargetSelectors(engine, targetLanguage);

        // Non-destructive scroll only: leaves Google/DeepL/Yandex branding, headers, and DOM intact.
        // Never walk up to Google's outer wrapper node (which wraps the input box and header too).
        return $$"""
        (() => {
          const lang = {{langLiteral}};
          const langPrefix = lang.split('-')[0];
          const selectors = {{selectorExpr}};
          let done = false;

          const findTarget = () => {
            for (const selector of selectors) {
              const matches = document.querySelectorAll(selector);
              for (const el of matches) {
                const text = (el.innerText || '').trim();
                const rect = el.getBoundingClientRect();
                if (text.length > 0 && rect.height > 0 && rect.width > 0) {
                  return el;
                }
              }
            }
            return null;
          };

          const scrollToAnswer = (target) => {
            const userOffset = {{scrollOffsetPx}};
            target.scrollIntoView({ behavior: 'instant', block: 'start' });
            if (userOffset !== 0) {
              window.scrollBy({ top: userOffset, behavior: 'instant' });
            }
          };

          const tryScroll = () => {
            if (done) return true;
            const target = findTarget();
            if (!target) return false;
            done = true;
            observer.disconnect();
            clearTimeout(timer);
            requestAnimationFrame(() => {
              scrollToAnswer(target);
              setTimeout(() => scrollToAnswer(target), 120);
            });
            return true;
          };

          const observer = new MutationObserver(() => { tryScroll(); });
          const timer = setTimeout(() => {
            done = true;
            observer.disconnect();
          }, {{TimeoutMs}});

          if (!tryScroll() && document.documentElement) {
            observer.observe(document.documentElement, { childList: true, subtree: true, characterData: true });
          }
        })();
        """;
    }

    /// <summary>
    /// Immediate re-scroll helper used by the Options Live Preview when the user
    /// tweaks the auto-scroll toggle or offset slider without reloading the page.
    /// </summary>
    public static string BuildScrollNow(
        TranslationEngine engine,
        string targetLanguage,
        bool enabled,
        int scrollOffsetPx = 0)
    {
        if (!enabled)
        {
            return "window.scrollTo({ top: 0, behavior: 'instant' });";
        }

        var (langLiteral, selectorExpr) = GetTargetSelectors(engine, targetLanguage);
        return $$"""
        (() => {
          const lang = {{langLiteral}};
          const langPrefix = lang.split('-')[0];
          const selectors = {{selectorExpr}};
          const userOffset = {{scrollOffsetPx}};
          for (const selector of selectors) {
            const matches = document.querySelectorAll(selector);
            for (const el of matches) {
              const text = (el.innerText || '').trim();
              const rect = el.getBoundingClientRect();
              if (text.length > 0 && rect.height > 0 && rect.width > 0) {
                el.scrollIntoView({ behavior: 'instant', block: 'start' });
                if (userOffset !== 0) {
                  window.scrollBy({ top: userOffset, behavior: 'instant' });
                }
                return true;
              }
            }
          }
          window.scrollTo({ top: Math.max(0, userOffset), behavior: 'instant' });
          return false;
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

    private static (string LangLiteral, string SelectorExpr) GetTargetSelectors(
        TranslationEngine engine,
        string targetLanguage)
    {
        var target = LanguageCatalog.GetTarget(targetLanguage);
        var langCode = engine switch
        {
            TranslationEngine.DeepL => target.DeepLTargetCode,
            TranslationEngine.YandexTranslate => target.Code,
            _ => target.GoogleCode,
        };
        var langLiteral = JsonSerializer.Serialize(langCode);

        var selectorExpr = engine switch
        {
            TranslationEngine.DeepL =>
                "['d-textarea[name=\"target\"]', '[data-testid=\"translator-target-input\"]', '[lang^=\"' + langPrefix + '\"]']",
            TranslationEngine.YandexTranslate =>
                "['[data-testid=\"translation\"]', '#translation', '[lang^=\"' + langPrefix + '\"]']",
            _ =>
                "['[data-result-index]', '[aria-live=\"polite\"] [lang^=\"' + langPrefix + '\"]', 'main [lang=\"' + lang + '\"]', 'main [lang^=\"' + langPrefix + '\"]', '[role=\"region\"] [lang^=\"' + langPrefix + '\"]']",
        };

        return (langLiteral, selectorExpr);
    }
}
