using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using Newtonsoft.Json.Linq;
using UnityEngine;

[assembly: MelonInfo(typeof(FrostForge.MateEngine2.DeepSeek.Diagnostics.DiagnosticsMod), "MateEngine 2 DeepSeek Diagnostics", "1.0.0", "FrostForge")]
[assembly: MelonGame("Shinymoon", "MateEngineX")]

namespace FrostForge.MateEngine2.DeepSeek.Diagnostics
{
    // Local acceptance harness. It stays outside the shipped release. The placeholder below
    // is synthetic test data, never a credential, and is cleared on the second-launch phase.
    public sealed class DiagnosticsMod : MelonMod
    {
        private const string SyntheticRoundTripValue = "unit-test-not-a-real-key";
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private static DiagnosticsMod _active;
        private bool _ran;
        private int _updates;

        public override void OnInitializeMelon()
        {
            _active = this;
            MethodInfo update = typeof(SaveLoadHandler).GetMethod("Update", PrivateInstance);
            MethodInfo postfix = typeof(DiagnosticsMod).GetMethod(nameof(GameUpdatePostfix), BindingFlags.NonPublic | BindingFlags.Static);
            HarmonyInstance.Patch(update, postfix: new HarmonyMethod(postfix));
        }

        private static void GameUpdatePostfix()
        {
            _active?.Pump();
        }

        private void Pump()
        {
            _updates++;
            if (_updates == 1)
            {
                LoggerInstance.Msg("[DeepSeekDiag] update loop entered");
            }

            if (!_ran && _updates > 30)
            {
                TryRun();
            }

            if (!_ran && _updates == 300)
            {
                int handlerCount = Resources.FindObjectsOfTypeAll<SettingsHandlerAIProvider>().Count(h => h != null);
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "deepseek-diagnostic-wait.txt"), "saveHandler=" + (SaveLoadHandler.Instance != null) + " data=" + (SaveLoadHandler.Instance != null && SaveLoadHandler.Instance.data != null) + " handlers=" + handlerCount + " timeFrame=" + Time.frameCount);
            }
        }

        private void TryRun()
        {
            if (_ran || SaveLoadHandler.Instance == null || SaveLoadHandler.Instance.data == null)
            {
                return;
            }

            SettingsHandlerAIProvider handler = Resources.FindObjectsOfTypeAll<SettingsHandlerAIProvider>().FirstOrDefault(h => h != null && h.providerDropdown != null);
            if (handler == null)
            {
                return;
            }

            _ran = true;
            string root = AppDomain.CurrentDomain.BaseDirectory;
            string phaseFile = Path.Combine(root, "deepseek-diagnostic-phase.txt");
            string resultFile = Path.Combine(root, "deepseek-diagnostic-result.txt");
            bool firstPhase = !File.Exists(phaseFile);
            var lines = new List<string>();
            try
            {
                RunPhase(firstPhase, handler, lines);
                lines.Add("DIAG_RESULT=PASS_PHASE_" + (firstPhase ? "1" : "2"));
            }
            catch (Exception ex)
            {
                Exception inner = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                lines.Add("DIAG_RESULT=FAIL " + inner.GetType().Name + ": " + inner.Message);
            }

            File.WriteAllLines(resultFile, lines.ToArray());
            File.WriteAllText(phaseFile, firstPhase ? "1" : "2");
            foreach (string line in lines)
            {
                LoggerInstance.Msg("[DeepSeekDiag] " + line);
            }
        }

        private static void RunPhase(bool firstPhase, SettingsHandlerAIProvider handler, List<string> lines)
        {
            var data = SaveLoadHandler.Instance.data;
            AIProviderType deepSeek = (AIProviderType)4;

            Check(lines, "original_providers_preserved", AIProviderConfig.DisplayName(AIProviderType.Local) == "Local AI" && AIProviderConfig.DisplayName(AIProviderType.Groq) == "Groq" && AIProviderConfig.DisplayName(AIProviderType.OpenAI) == "OpenAI" && AIProviderConfig.DisplayName(AIProviderType.Claude) == "Claude");
            Check(lines, "deepseek_labels", AIProviderConfig.DisplayName(deepSeek) == "DeepSeek" && AIProviderConfig.CreditLine(deepSeek).Contains("DeepSeek API"));
            Check(lines, "official_base_url", BaseUrl(deepSeek) == "https://api.deepseek.com" && BaseUrl(AIProviderType.OpenAI) == "https://api.openai.com/v1" && BaseUrl(AIProviderType.Groq) == "https://api.groq.com/openai/v1");
            Check(lines, "model_filter", IsChatModel(deepSeek, "deepseek-v4-pro") && !IsChatModel(deepSeek, ""));

            var withPreferred = new List<CloudModelInfo> { new CloudModelInfo { id = "other-first" }, new CloudModelInfo { id = "deepseek-flash" } };
            var withoutPreferred = new List<CloudModelInfo> { new CloudModelInfo { id = "first-returned" }, new CloudModelInfo { id = "second-returned" } };
            Check(lines, "default_model_preference", CloudLLMClient.PickDefaultModel(deepSeek, withPreferred) == "deepseek-flash");
            Check(lines, "missing_default_uses_first_returned", CloudLLMClient.PickDefaultModel(deepSeek, withoutPreferred) == "first-returned");

            MethodInfo init = typeof(SettingsHandlerAIProvider).GetMethod("Init", PrivateInstance);
            init.Invoke(handler, null);
            string[] labels = handler.providerDropdown.options.Select(o => o.text).ToArray();
            Check(lines, "dropdown_five_options", labels.Length == 5 && labels[0] == "LOCAL AI" && labels[1] == "GROQ API" && labels[2] == "OPENAI API" && labels[3] == "CLAUDE API" && labels[4] == "DEEPSEEK API");

            if (firstPhase)
            {
                handler.providerDropdown.SetValueWithoutNotify(4);
                MethodInfo changed = typeof(SettingsHandlerAIProvider).GetMethod("OnProviderChanged", PrivateInstance);
                changed.Invoke(handler, new object[] { 4 });
                Check(lines, "provider_four_selected", (int)AIProviderConfig.Current == 4);
                Check(lines, "empty_key_original_prompt", handler.modelDropdown != null && handler.modelDropdown.options.Count == 1 && handler.modelDropdown.options[0].text == "ENTER API KEY" && !handler.modelDropdown.interactable);
                Check(lines, "cloud_rows_enabled_without_local_gate", handler.apiKeyRow == null || handler.apiKeyRow.gameObject.activeSelf);

                AIProviderConfig.SetModel(deepSeek, "deepseek-v4-pro");
                MelonPreferences.GetEntry<string>("DeepSeek", "ReasoningEffort").Value = "high";
                MelonPreferences.Save();
                AIProviderConfig.SetApiKey(deepSeek, SyntheticRoundTripValue);
                string stored = MelonPreferences.GetEntryValue<string>("DeepSeek", "ApiKeyProtected") ?? "";
                Check(lines, "synthetic_key_dpapi_only", stored.StartsWith("dpapi:", StringComparison.Ordinal) && !stored.Contains(SyntheticRoundTripValue));
                Check(lines, "phase1_left_state_for_restart", (int)AIProviderConfig.Current == 4 && AIProviderConfig.GetModel(deepSeek) == "deepseek-v4-pro" && AIProviderConfig.GetApiKey(deepSeek) == SyntheticRoundTripValue);
                return;
            }

            // Phase 2: every value below was loaded from disk by a fresh game process.
            Check(lines, "restart_provider_persisted", (int)AIProviderConfig.Current == 4);
            Check(lines, "restart_model_persisted", AIProviderConfig.GetModel(deepSeek) == "deepseek-v4-pro");
            Check(lines, "restart_dpapi_key_roundtrip", AIProviderConfig.GetApiKey(deepSeek) == SyntheticRoundTripValue);
            Check(lines, "restart_reasoning_persisted", MelonPreferences.GetEntryValue<string>("DeepSeek", "ReasoningEffort") == "high");

            string bodyHigh = BuildOpenAIBody("deepseek-v4-pro");
            Check(lines, "reasoning_high_in_body", (string)JObject.Parse(bodyHigh)["reasoning_effort"] == "high");
            MelonPreferences_Entry<string> effort = MelonPreferences.GetEntry<string>("DeepSeek", "ReasoningEffort");
            foreach (string level in new[] { "none", "low", "high", "max" })
            {
                effort.Value = level;
                string body = BuildOpenAIBody("deepseek-flash");
                Check(lines, "reasoning_body_" + level, (string)JObject.Parse(body)["reasoning_effort"] == level);
            }

            int savedProvider = data.aiProvider;
            try
            {
                data.aiProvider = (int)AIProviderType.OpenAI;
                string openAiBody = BuildOpenAIBody("gpt-test");
                Check(lines, "openai_body_untouched", JObject.Parse(openAiBody)["reasoning_effort"] == null);
                data.aiProvider = 99;
                Check(lines, "unknown_provider_falls_back_local", AIProviderConfig.Current == AIProviderType.Local);
            }
            finally
            {
                data.aiProvider = savedProvider;
            }

            // Restore shipping defaults and clear the synthetic value through the same path
            // used when the player empties the password field.
            AIProviderConfig.SetModel(deepSeek, "deepseek-flash");
            effort.Value = "none";
            MelonPreferences.Save();
            AIProviderConfig.SetApiKey(deepSeek, "");
            Check(lines, "cleared_state_restored", (int)AIProviderConfig.Current == 4 && AIProviderConfig.GetModel(deepSeek) == "deepseek-flash" && AIProviderConfig.GetApiKey(deepSeek) == "" && MelonPreferences.GetEntryValue<string>("DeepSeek", "ReasoningEffort") == "none");
        }

        private static string BaseUrl(AIProviderType provider)
        {
            MethodInfo method = typeof(CloudLLMClient).GetMethod("BaseUrl", PrivateStatic);
            return (string)method.Invoke(null, new object[] { provider });
        }

        private static bool IsChatModel(AIProviderType provider, string id)
        {
            MethodInfo method = typeof(CloudLLMClient).GetMethod("IsChatModel", PrivateStatic);
            return (bool)method.Invoke(null, new object[] { provider, id });
        }

        private static string BuildOpenAIBody(string model)
        {
            MethodInfo method = typeof(CloudLLMClient).GetMethod("BuildOpenAIBody", PrivateStatic);
            return (string)method.Invoke(null, new object[] { model, string.Empty, new List<CloudChatMessage>() });
        }

        private static void Check(List<string> lines, string name, bool passed)
        {
            lines.Add((passed ? "PASS " : "FAIL ") + name);
        }
    }
}
