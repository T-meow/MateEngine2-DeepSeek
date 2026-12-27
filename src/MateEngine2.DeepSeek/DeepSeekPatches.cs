using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace FrostForge.MateEngine2.DeepSeek
{
    internal static class DeepSeekPatches
    {
        internal const int ProviderId = 4;
        internal const string ProviderLabel = "DEEPSEEK API";
        internal const string OfficialBaseUrl = "https://api.deepseek.com";

        private const BindingFlags MemberFlags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static AIProviderType DeepSeekProvider => (AIProviderType)ProviderId;
        private static bool IsDeepSeek(AIProviderType provider) => (int)provider == ProviderId;

        internal static int ApplyAll(HarmonyLib.Harmony harmony)
        {
            if (harmony == null)
            {
                throw new ArgumentNullException(nameof(harmony));
            }

            int installed = 0;

            try
            {
                Patch(harmony, ref installed, "AIProviderConfig.Current",
                    AccessTools.PropertyGetter(typeof(AIProviderConfig), nameof(AIProviderConfig.Current)),
                    nameof(Current_Prefix), null);

                Patch(harmony, ref installed, "AIProviderConfig.DisplayName",
                    Require(typeof(AIProviderConfig), "DisplayName", new[] { typeof(AIProviderType) }),
                    null, nameof(DisplayName_Postfix));

                Patch(harmony, ref installed, "AIProviderConfig.CreditLine",
                    Require(typeof(AIProviderConfig), "CreditLine", new[] { typeof(AIProviderType) }),
                    null, nameof(CreditLine_Postfix));

                Patch(harmony, ref installed, "AIProviderConfig.GetApiKey",
                    Require(typeof(AIProviderConfig), "GetApiKey", new[] { typeof(AIProviderType) }),
                    nameof(GetApiKey_Prefix), null);

                Patch(harmony, ref installed, "AIProviderConfig.SetApiKey",
                    Require(typeof(AIProviderConfig), "SetApiKey", new[] { typeof(AIProviderType), typeof(string) }),
                    nameof(SetApiKey_Prefix), null);

                Patch(harmony, ref installed, "AIProviderConfig.GetModel",
                    Require(typeof(AIProviderConfig), "GetModel", new[] { typeof(AIProviderType) }),
                    nameof(GetModel_Prefix), null);

                Patch(harmony, ref installed, "AIProviderConfig.SetModel",
                    Require(typeof(AIProviderConfig), "SetModel", new[] { typeof(AIProviderType), typeof(string) }),
                    nameof(SetModel_Prefix), null);

                Patch(harmony, ref installed, "SettingsHandlerAIProvider.Init",
                    Require(typeof(SettingsHandlerAIProvider), "Init", Type.EmptyTypes),
                    null, nameof(Init_Postfix));

                Patch(harmony, ref installed, "SettingsHandlerAIProvider.OnProviderChanged",
                    Require(typeof(SettingsHandlerAIProvider), "OnProviderChanged", new[] { typeof(int) }),
                    nameof(OnProviderChanged_Prefix), null);

                Patch(harmony, ref installed, "CloudLLMClient.BaseUrl",
                    Require(typeof(CloudLLMClient), "BaseUrl", new[] { typeof(AIProviderType) }),
                    nameof(BaseUrl_Prefix), null);

                Patch(harmony, ref installed, "CloudLLMClient.IsChatModel",
                    Require(typeof(CloudLLMClient), "IsChatModel", new[] { typeof(AIProviderType), typeof(string) }),
                    nameof(IsChatModel_Prefix), null);

                Patch(harmony, ref installed, "CloudLLMClient.PickDefaultModel",
                    Require(typeof(CloudLLMClient), "PickDefaultModel", new[] { typeof(AIProviderType), typeof(List<CloudModelInfo>) }),
                    null, nameof(PickDefaultModel_Postfix));

                Patch(harmony, ref installed, "CloudLLMClient.BuildOpenAIBody",
                    Require(typeof(CloudLLMClient), "BuildOpenAIBody", new[] { typeof(string), typeof(string), typeof(List<CloudChatMessage>) }),
                    null, nameof(BuildOpenAIBody_Postfix));
            }
            catch (Exception ex)
            {
                DeepSeekPlugin.Log?.LogError($"DeepSeek compatibility check failed; no adapter patches remain active: {ex.GetType().Name}: {ex.Message}");
                try
                {
                    harmony.UnpatchSelf();
                }
                catch (Exception unpatchException)
                {
                    DeepSeekPlugin.Log?.LogError($"Could not roll back partially installed patches: {unpatchException.GetType().Name}");
                }

                return 0;
            }

            return installed;
        }

        private static MethodInfo Require(Type owner, string name, Type[] parameters)
        {
            MethodInfo method = AccessTools.Method(owner, name, parameters);
            if (method == null)
            {
                throw new MissingMethodException(owner.FullName, name);
            }

            return method;
        }

        private static void Patch(HarmonyLib.Harmony harmony, ref int installed, string label, MethodBase target, string prefix, string postfix)
        {
            HarmonyMethod prefixMethod = prefix == null ? null : new HarmonyMethod(RequirePatchMethod(prefix));
            HarmonyMethod postfixMethod = postfix == null ? null : new HarmonyMethod(RequirePatchMethod(postfix));
            harmony.Patch(target, prefixMethod, postfixMethod);
            installed++;
            DeepSeekPlugin.Log?.LogInfo($"Runtime patch installed: {label}");
        }

        private static MethodInfo RequirePatchMethod(string name)
        {
            MethodInfo method = typeof(DeepSeekPatches).GetMethod(name, MemberFlags);
            if (method == null)
            {
                throw new MissingMethodException(typeof(DeepSeekPatches).FullName, name);
            }

            return method;
        }

        private static bool Current_Prefix(ref AIProviderType __result)
        {
            try
            {
                SaveLoadHandler handler = SaveLoadHandler.Instance;
                if (handler != null && handler.data != null && handler.data.aiProvider == ProviderId)
                {
                    __result = DeepSeekProvider;
                    return false;
                }
            }
            catch (Exception ex)
            {
                DeepSeekPlugin.Log?.LogWarning($"Could not read the selected AI provider: {ex.GetType().Name}");
            }

            return true;
        }

        private static void DisplayName_Postfix(AIProviderType provider, ref string __result)
        {
            if (IsDeepSeek(provider))
            {
                __result = "DeepSeek";
            }
        }

        private static void CreditLine_Postfix(AIProviderType provider, ref string __result)
        {
            if (IsDeepSeek(provider))
            {
                __result = "Powered by the DeepSeek API with your own API key.\nNot affiliated with DeepSeek.";
            }
        }

        private static bool GetApiKey_Prefix(AIProviderType provider, ref string __result)
        {
            if (!IsDeepSeek(provider))
            {
                return true;
            }

            __result = DeepSeekPlugin.Settings?.ApiKey ?? string.Empty;
            return false;
        }

        private static bool SetApiKey_Prefix(AIProviderType provider, string key)
        {
            if (!IsDeepSeek(provider))
            {
                return true;
            }

            try
            {
                DeepSeekPlugin.Settings?.SetApiKey(key);
            }
            catch (Exception ex)
            {
                DeepSeekPlugin.Log?.LogError($"Could not save the DeepSeek API key: {ex.GetType().Name}: {ex.Message}");
            }

            return false;
        }

        private static bool GetModel_Prefix(AIProviderType provider, ref string __result)
        {
            if (!IsDeepSeek(provider))
            {
                return true;
            }

            __result = DeepSeekPlugin.Settings?.Model ?? DeepSeekSettings.DefaultModel;
            return false;
        }

        private static bool SetModel_Prefix(AIProviderType provider, string model)
        {
            if (!IsDeepSeek(provider))
            {
                return true;
            }

            try
            {
                DeepSeekPlugin.Settings?.SetModel(model);
            }
            catch (Exception ex)
            {
                DeepSeekPlugin.Log?.LogError($"Could not save the DeepSeek model selection: {ex.GetType().Name}: {ex.Message}");
            }

            return false;
        }

        private static void Init_Postfix(SettingsHandlerAIProvider __instance)
        {
            try
            {
                if (__instance == null || __instance.providerDropdown == null)
                {
                    return;
                }

                bool alreadyPresent = false;
                for (int i = 0; i < __instance.providerDropdown.options.Count; i++)
                {
                    if (string.Equals(__instance.providerDropdown.options[i].text, ProviderLabel, StringComparison.Ordinal))
                    {
                        alreadyPresent = true;
                        break;
                    }
                }

                if (!alreadyPresent)
                {
                    __instance.providerDropdown.AddOptions(new List<string> { ProviderLabel });
                }
            }
            catch (Exception ex)
            {
                DeepSeekPlugin.Log?.LogError($"Could not add the DeepSeek provider option: {ex.GetType().Name}");
            }
        }

        private static bool OnProviderChanged_Prefix(SettingsHandlerAIProvider __instance, int index)
        {
            if (index != ProviderId)
            {
                return true;
            }

            try
            {
                AIProviderType provider = DeepSeekProvider;
                AIProviderConfig.SetProvider(provider);
                if (__instance.apiKeyInput != null)
                {
                    __instance.apiKeyInput.SetTextWithoutNotify(AIProviderConfig.GetApiKey(provider));
                }

                InvokeSettingsMethod(__instance, "RefreshProviderUI");
                InvokeSettingsMethod(__instance, "GateLocalModel");
                __instance.chatBot?.OnProviderChanged();
                InvokeSettingsMethod(__instance, "RefreshModels", true);
            }
            catch (Exception ex)
            {
                DeepSeekPlugin.Log?.LogError($"Could not activate the DeepSeek provider: {ex.GetType().Name}: {ex.Message}");
            }

            return false;
        }

        private static void InvokeSettingsMethod(SettingsHandlerAIProvider instance, string name, params object[] args)
        {
            Type[] parameterTypes = args.Length == 0 ? Type.EmptyTypes : new[] { typeof(bool) };
            MethodInfo method = Require(typeof(SettingsHandlerAIProvider), name, parameterTypes);
            try
            {
                method.Invoke(instance, args);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }
        }

        private static bool BaseUrl_Prefix(AIProviderType provider, ref string __result)
        {
            if (!IsDeepSeek(provider))
            {
                return true;
            }

            __result = OfficialBaseUrl;
            return false;
        }

        private static bool IsChatModel_Prefix(AIProviderType provider, string id, ref bool __result)
        {
            if (!IsDeepSeek(provider))
            {
                return true;
            }

            // DeepSeek's /models endpoint is authoritative for the chat models available to this key.
            __result = !string.IsNullOrWhiteSpace(id);
            return false;
        }

        private static void PickDefaultModel_Postfix(AIProviderType provider, List<CloudModelInfo> models, ref string __result)
        {
            if (!IsDeepSeek(provider))
            {
                return;
            }

            if (models == null || models.Count == 0)
            {
                __result = string.Empty;
                return;
            }

            for (int i = 0; i < models.Count; i++)
            {
                if (string.Equals(models[i].id, DeepSeekSettings.DefaultModel, StringComparison.OrdinalIgnoreCase))
                {
                    __result = models[i].id;
                    return;
                }
            }

            // The preferred id is not offered: the first model returned by /models wins.
            __result = models[0].id;
        }

        private static void BuildOpenAIBody_Postfix(string model, ref string __result)
        {
            try
            {
                if (!IsDeepSeek(AIProviderConfig.Current) || string.IsNullOrEmpty(__result))
                {
                    return;
                }

                JObject body = JObject.Parse(__result);
                body["reasoning_effort"] = DeepSeekPlugin.Settings?.ReasoningEffort ?? DeepSeekSettings.DefaultReasoningEffort;
                __result = body.ToString(Newtonsoft.Json.Formatting.None);
            }
            catch (Exception ex)
            {
                DeepSeekPlugin.Log?.LogWarning($"Could not add DeepSeek reasoning_effort to this request: {ex.GetType().Name}");
            }
        }
    }
}
