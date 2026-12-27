using System;
using MelonLoader;

namespace FrostForge.MateEngine2.DeepSeek
{
    internal sealed class DeepSeekSettings
    {
        internal const string DefaultModel = "deepseek-flash";
        internal const string DefaultReasoningEffort = "none";
        internal const string CategoryIdentifier = "DeepSeek";

        private static readonly string[] ReasoningEfforts = { "none", "low", "high", "max" };

        private readonly MelonPreferences_Entry<string> _protectedApiKey;
        private readonly MelonPreferences_Entry<string> _model;
        private readonly MelonPreferences_Entry<string> _reasoningEffort;
        private bool _warnedAboutKeyDecryption;

        internal DeepSeekSettings()
        {
            MelonPreferences_Category category = MelonPreferences.CreateCategory(CategoryIdentifier, "DeepSeek API");
            _protectedApiKey = category.CreateEntry(
                "ApiKeyProtected",
                string.Empty,
                "Protected API key",
                "DeepSeek API key encrypted with Windows DPAPI. Edit the key in MateEngine settings.");
            _model = category.CreateEntry(
                "Model",
                DefaultModel,
                "DeepSeek model",
                "DeepSeek model id. The list is refreshed from https://api.deepseek.com/models in MateEngine settings.");
            _reasoningEffort = category.CreateEntry(
                "ReasoningEffort",
                DefaultReasoningEffort,
                "Reasoning effort",
                "DeepSeek reasoning_effort value: none disables thinking; low, high, and max enable it.");
            // Materialize defaults so the model and reasoning effort are visible and
            // editable before the first API key is entered.
            MelonPreferences.Save();
        }

        internal string ApiKey
        {
            get
            {
                string stored = _protectedApiKey.Value ?? string.Empty;
                if (stored.Length == 0)
                {
                    return string.Empty;
                }

                try
                {
                    string plain = global::SecretProtector.Unprotect(stored);
                    if (plain.Length == 0 && !_warnedAboutKeyDecryption)
                    {
                        _warnedAboutKeyDecryption = true;
                        DeepSeekPlugin.Log?.LogWarning(
                            "The saved DeepSeek key could not be decrypted for the current Windows user. Enter it again in MateEngine settings.");
                    }

                    return plain;
                }
                catch (Exception)
                {
                    if (!_warnedAboutKeyDecryption)
                    {
                        _warnedAboutKeyDecryption = true;
                        DeepSeekPlugin.Log?.LogWarning(
                            "The saved DeepSeek key could not be read. Enter it again in MateEngine settings.");
                    }

                    return string.Empty;
                }
            }
        }

        internal string Model
        {
            get
            {
                string value = (_model.Value ?? string.Empty).Trim();
                return value.Length == 0 ? DefaultModel : value;
            }
        }

        internal string ReasoningEffort
        {
            get
            {
                string value = (_reasoningEffort.Value ?? string.Empty).Trim().ToLowerInvariant();
                return Array.IndexOf(ReasoningEfforts, value) >= 0 ? value : DefaultReasoningEffort;
            }
        }

        internal void SetApiKey(string value)
        {
            string trimmed = (value ?? string.Empty).Trim();
            string protectedValue = trimmed.Length == 0
                ? string.Empty
                : global::SecretProtector.Protect(trimmed);

            if (trimmed.Length > 0 && string.IsNullOrEmpty(protectedValue))
            {
                throw new InvalidOperationException("Windows DPAPI could not protect the API key.");
            }

            _protectedApiKey.Value = protectedValue;
            _warnedAboutKeyDecryption = false;
            MelonPreferences.Save();
        }

        internal void SetModel(string value)
        {
            string trimmed = (value ?? string.Empty).Trim();
            _model.Value = trimmed.Length == 0 ? DefaultModel : trimmed;
            MelonPreferences.Save();
        }
    }
}
