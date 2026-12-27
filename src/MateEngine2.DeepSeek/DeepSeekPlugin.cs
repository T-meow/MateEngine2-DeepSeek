using System;
using MelonLoader;

[assembly: MelonInfo(typeof(FrostForge.MateEngine2.DeepSeek.DeepSeekPlugin), "MateEngine 2 DeepSeek API", "1.1.0", "FrostForge")]
[assembly: MelonGame("Shinymoon", "MateEngineX")]

namespace FrostForge.MateEngine2.DeepSeek
{
    public sealed class DeepSeekPlugin : MelonMod
    {
        public const string PluginGuid = "com.frostforge.mateengine2.deepseek";
        public const string PluginName = "MateEngine 2 DeepSeek API";
        public const string PluginVersion = "1.1.0";

        internal static PluginLog Log { get; private set; }
        internal static DeepSeekSettings Settings { get; private set; }
        internal static int AppliedPatchCount { get; private set; }

        public override void OnInitializeMelon()
        {
            Log = new PluginLog();
            try
            {
                Settings = new DeepSeekSettings();
                AppliedPatchCount = DeepSeekPatches.ApplyAll(HarmonyInstance);
                Log.LogInfo(
                    $"{PluginName} {PluginVersion} loaded; {AppliedPatchCount} runtime patches installed. Default model: {Settings.Model}; reasoning_effort: {Settings.ReasoningEffort}.");
            }
            catch (Exception ex)
            {
                Log.LogError($"{PluginName} could not start; the game will continue without DeepSeek support: {ex.GetType().Name}: {ex.Message}");
            }
        }

        public override void OnDeinitializeMelon()
        {
            try
            {
                HarmonyInstance?.UnpatchSelf();
            }
            catch (Exception ex)
            {
                Log?.LogWarning($"Could not remove runtime patches: {ex.GetType().Name}");
            }
        }
    }

    // MelonLoader owns the console/log file. Keep the adapter deliberately narrow so
    // patch code can only emit status and exception-type information.
    internal sealed class PluginLog
    {
        private const string Prefix = "[DeepSeek] ";

        internal void LogInfo(object message)
        {
            MelonLogger.Msg(Prefix + message);
        }

        internal void LogWarning(object message)
        {
            MelonLogger.Warning(Prefix + message);
        }

        internal void LogError(object message)
        {
            MelonLogger.Error(Prefix + message);
        }
    }
}
