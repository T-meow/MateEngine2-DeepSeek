using System;
using System.IO;
using MelonLoader;

[assembly: MelonInfo(typeof(FrostForge.MateEngine2.MelonProbe.MelonProbeMod), "MateEngine 2 Melon Probe", "1.0.0", "FrostForge")]
[assembly: MelonGame("Shinymoon", "MateEngineX")]

namespace FrostForge.MateEngine2.MelonProbe
{
    public sealed class MelonProbeMod : MelonMod
    {
        public override void OnInitializeMelon()
        {
            try
            {
                string marker = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "melon-probe-result.txt");
                File.WriteAllText(marker, "MELON_PROBE_OK\r\nAssembly=" + typeof(MelonProbeMod).Assembly.FullName + "\r\nHarmony=" + HarmonyInstance.Id + "\r\n");
                LoggerInstance.Msg("MELON_PROBE_OK: MelonLoader mod pipeline executed OnInitializeMelon.");
            }
            catch (Exception ex)
            {
                MelonLogger.Error("MELON_PROBE_FAILED: " + ex);
            }
        }
    }
}
