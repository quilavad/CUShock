using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace CUShock;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
    private static Harmony _harmony;

    internal static ConfigEntry<string> APIMode;
    internal static ConfigEntry<int> ShockerID;
    internal static ConfigEntry<string> PortName;
    internal static ConfigEntry<string> APIKey;

    internal static ConfigEntry<bool> CumalativeIntensity;

    internal static ConfigEntry<bool> PainSustainedEnabled;
    internal static ConfigEntry<bool> PainSustainedUnconsciousEnabled;
    internal static ConfigEntry<float> PainSustainedUnconsciousMult;
    internal static ConfigEntry<int> PainSustainedDuration;
    internal static ConfigEntry<int> PainSustainedInterval;
    internal static ConfigEntry<int> PainSustainedMinIntensity;
    internal static ConfigEntry<int> PainSustainedMinThreshold;        
    internal static ConfigEntry<int> PainSustainedMaxIntensity;
    internal static ConfigEntry<int> PainSustainedMaxThreshold;

    internal static ConfigEntry<bool> PainIncreaseEnabled;
    internal static ConfigEntry<bool> PainIncreaseUnconsciousEnabled;
    internal static ConfigEntry<float> PainIncreaseUnconsciousMult;
    internal static ConfigEntry<int> PainIncreaseDuration;
    internal static ConfigEntry<int> PainIncreaseMinIntensity;
    internal static ConfigEntry<int> PainIncreaseMinThreshold;        
    internal static ConfigEntry<int> PainIncreaseMaxIntensity;
    internal static ConfigEntry<int> PainIncreaseMaxThreshold;

    internal static ConfigEntry<bool> DefibEnabled;
    internal static ConfigEntry<int> DefibDuration;
    internal static ConfigEntry<int> DefibIntensity;

    internal static ConfigEntry<bool> DeathEnabled;
    internal static ConfigEntry<int> DeathIntensity;
    internal static ConfigEntry<int> DeathDuration;

    internal static PiShockSerialController SerialController;
        
    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

        APIMode = Config.Bind(
            new ConfigDefinition("PiShock", "API Mode"),
            "serial",
            new ConfigDescription("Determines the PiShock API to use. Serial has (basically) no latency, but can only connect to shockers connected to the hub connected to this computer, and requires running the \"SerialRelay\" application. Web can connect to any shocker, but has a few seconds of latency. You must specify \"Serial Port Name\" for \"serial\", or \"Web API Key\" for \"web\"",
                new AcceptableValueList<string>("serial", "web"))
        );

        ShockerID = Config.Bind("PiShock", "Shocker ID", 0, "The ID number of the PiShock device to send shocks to. This can be determined from the PiShock control screen and clicking on the gears icon");
        APIKey = Config.Bind("PiShock", "Web API Key", "", "The web API key for your PiShock account. You can create a new key on the PiShock accounts page. Only required if \"API Mode\" is \"web\"");
        PortName = Config.Bind("PiShock", "Serial Port Name", "auto", "The port name of the connected PiShock Hub. Set to \"auto\" to automatically find the right port. Check README for more info");

        CumalativeIntensity = Config.Bind("General", "Cumalative Intensity", false, "If a shock occurs during the duration of an earlier shock, the intensities of the shocks are added together for the overlapping duration. This can exceed the maximum shock values. Otherwise, the greater intensity value will be used");

        PainSustainedEnabled = Config.Bind("Pain Sustained Shock", "Enable", true, "Enables continuous shocks based on average pain");
        PainSustainedUnconsciousEnabled = Config.Bind("Pain Sustained Shock", "Trigger While Unconscious", false, "Enables pain sustained shocks to trigger even while unconcious. Intensity of such shocks will be multiplied by \"Unconscious Multiplier\"");
        PainSustainedUnconsciousMult = Config.Bind(
            new ConfigDefinition("Pain Sustained Shock", "Unconscious Multiplier"),
            0.5f,
            new ConfigDescription("Intensity of shocks from pain sustained while unconscious is multiplied by this value. \"Trigger While Unconscious\" must be enabled to work",
                new AcceptableValueRange<float>(0f,1f))
        );
        PainSustainedDuration = Config.Bind(
            new ConfigDefinition("Pain Sustained Shock", "Duration"),
            100,
            new ConfigDescription("Determines the duration of shocks, in milliseconds, triggered by pain sustained",
                new AcceptableValueRange<int>(100,15000))
        );
        PainSustainedInterval = Config.Bind(
            new ConfigDefinition("Pain Sustained Shock", "Interval"),
            1000,
            new ConfigDescription("Determines the time between shocks, in milliseconds, triggered by pain sustained. Rounds up to the next factor of 20ms.",
                new AcceptableValueRange<int>(100,30000))
        );
        PainSustainedMinIntensity = Config.Bind(
            new ConfigDefinition("Pain Sustained Shock", "Minimum Intensity"),
            1,
            new ConfigDescription("Determines the intensity of shocks from sustained pain  equal to \"Pain Sustained Minimum Threshold\", linearly scaling to \"Pain Sustained Maximum Shock\" as pain amount increases to \"Pain Sustained Maximum Threshold\"",
                new AcceptableValueRange<int>(1,100))
        );
        PainSustainedMinThreshold = Config.Bind(
            new ConfigDefinition("Pain Sustained Shock", "Minimum Threshold"),
            10,
            new ConfigDescription("Determines the minimum amount of sustained pain required to trigger shocks",
                new AcceptableValueRange<int>(1,100))
        );
        PainSustainedMaxIntensity = Config.Bind(
            new ConfigDefinition("Pain Sustained Shock", "Maximum Intensity"),
            5,
            new ConfigDescription("Determines the intensity of shocks from sustained pain  equal to or greater than \"Pain Sustained Maximum Threshold\", linearly scaling to \"Pain Sustained Minimum Shock\" as pain amount decreases to \"Pain Sustained Minimum Threshold\"",
                new AcceptableValueRange<int>(1,100))
        );
        PainSustainedMaxThreshold = Config.Bind(
            new ConfigDefinition("Pain Sustained Shock", "Maximum Threshold"),
            100,
            new ConfigDescription("Determines the amount of sustained pain at which shock intensity maxes out at \"Pain Sustained Maximum Shock\"",
                new AcceptableValueRange<int>(1,100))
        );

        PainIncreaseEnabled = Config.Bind("Pain Increase Shock", "Enable", true, "Enables shocks triggered by increase in pain");
        PainIncreaseUnconsciousEnabled = Config.Bind("Pain Increase Shock", "Trigger While Unconscious", false, "Enables pain increase shocks to trigger even while unconcious. Intensity of such shocks will be multiplied by \"Unconscious Multiplier\"");
        PainIncreaseUnconsciousMult = Config.Bind(
            new ConfigDefinition("Pain Increase Shock", "Unconscious Multiplier"),
            0.5f,
            new ConfigDescription("Intensity of shocks from pain increase while unconscious is multiplied by this value. \"Trigger While Unconscious\" must be enabled to work",
                new AcceptableValueRange<float>(0f,1f))
        );
        PainIncreaseDuration = Config.Bind(
            new ConfigDefinition("Pain Increase Shock", "Duration"),
            300,
            new ConfigDescription("Determines the duration of shocks, in milliseconds, triggered by gaining pain",
                new AcceptableValueRange<int>(100,15000))
        );
        PainIncreaseMinIntensity = Config.Bind(
            new ConfigDefinition("Pain Increase Shock", "Minimum Intensity"),
            1,
            new ConfigDescription("Determines the intensity of shocks upon gaining pain equal to \"Pain Increase Minimum Threshold\", linearly scaling to \"Pain Increase Maximum Shock\" as pain amount increases to \"Pain Increase Maximum Threshold\"",
                new AcceptableValueRange<int>(1,100))
        );
        PainIncreaseMinThreshold = Config.Bind(
            new ConfigDefinition("Pain Increase Shock", "Minimum Threshold"),
            10,
            new ConfigDescription("Determines the minimum amount of increase in pain required to trigger shocks",
                new AcceptableValueRange<int>(1,100))
        );
        PainIncreaseMaxIntensity = Config.Bind(
            new ConfigDefinition("Pain Increase Shock", "Maximum Intensity"),
            10,
            new ConfigDescription("Determines the intensity of shocks upon gaining pain equal to or greater than \"Pain Increase Maximum Threshold\", linearly scaling to \"Pain Increase Minimum Shock\" as pain amount decreases to \"Pain Increase Minimum Threshold\"",
                new AcceptableValueRange<int>(1,100))
        );
        PainIncreaseMaxThreshold = Config.Bind(
            new ConfigDefinition("Pain Increase Shock", "Maximum Threshold"),
            100,
            new ConfigDescription("Determines the amount of pain increase at which shock intensity maxes out at \"Pain Increase Maximum Shock\"",
                new AcceptableValueRange<int>(1,100))
        );

        DefibEnabled = Config.Bind("Defib Shock", "Enable", true, "Enables shocks triggered by use of debrillators. Do note that defibrillation causes 20 pain, so even if this is disabled shocks may still occur from pain");
        DefibDuration = Config.Bind(
            new ConfigDefinition("Defib Shock", "Duration"),
            1000,
            new ConfigDescription("Determines the duration of shocks, in milliseconds, triggered by debrillators",
                new AcceptableValueRange<int>(100,15000))
        );
        DefibIntensity = Config.Bind(
            new ConfigDefinition("Defib Shock", "Intensity"),
            10,
            new ConfigDescription("Determines the intensity of shocks triggered by debrillators",
                new AcceptableValueRange<int>(1,100))
        );

        DeathEnabled = Config.Bind("Death Shock", "Enable", true, "Enables shocks triggered by death");
        DeathDuration = Config.Bind(
            new ConfigDefinition("Death Shock", "Duration"),
            5000,
            new ConfigDescription("Determines the duration of shocks, in milliseconds, triggered by dying",
                new AcceptableValueRange<int>(100,15000))
        );
        DeathIntensity = Config.Bind(
            new ConfigDefinition("Death Shock", "Intensity"),
            10,
            new ConfigDescription("Determines the intensity of shocks triggered upon death",
                new AcceptableValueRange<int>(1,100))
        );

        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        _harmony.PatchAll(typeof(Patches.PatchMain));

        SerialController = new PiShockSerialController("COM3");
    }
}
