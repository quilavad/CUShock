using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using HarmonyLib;
using UnityEngine;

namespace CUShock.Patches
{
    [HarmonyPatch]
    internal static class PatchMain
    {
        internal enum Source
        {
            PainSustained,
            PainIncrease,
            Defib,
            Death
        }

        //internal static int fuCount = 0;
        internal static float nextInterval = 0;
        internal static float lastPain = 0;
        // if cumalative pain is on, prevents pain increase from stacking with its own pain sustained
        internal static int painSustainedAdjustment = 0;
        internal static SortedList<float, (int intensity, Source source)> queue = new SortedList<float, (int, Source)>();

        public static void Trigger(Source source, int intensity, int duration)
        {
            float durationEnd = Time.time + duration / 1000f;
            
            int attempts = 5;
            while (queue.ContainsKey(durationEnd))
            {
                durationEnd += UnityEngine.Random.Range(0.1f, 1f) *  duration / 1000f;
                if (--attempts <= 0)
                {
                    Plugin.Logger.LogError("?????? why is the queue this dense");
                }
            }
            queue.Add(durationEnd, (intensity, source));
            int newIntensity = Plugin.CumalativeIntensity.Value ? Math.Min(queue.Values.Sum(e => e.intensity),100) : queue.Values.Max(e => e.intensity);
            //Plugin.Logger.LogInfo($"CT: ({Time.time}) DQE: ({queue.Keys[0]})");
            int newDuration = (int)((queue.Keys[0] - Time.time) * 1000f);
            Operate("shock", newIntensity, newDuration);
            Plugin.Logger.LogInfo($"Enqueued shock: {newIntensity}% for {newDuration}ms");
        }

        public static void Operate(string op, int intensity, int duration)
        {
            switch (Plugin.APIMode.Value)
            {
                case "serial":
                    new Thread(() => {
                        Plugin.SerialController.Trigger(Plugin.ShockerID.Value, op, intensity, duration);
                    }).Start();
                    break;
                case "web":
                    int opInt = op switch
                    {
                        "shock" => 0,
                        "vibrate" => 1,
                        "beep" => 2,
                        _ => -1
                    };
                    new Thread(() => {
                        PiShockWebController.Trigger(Plugin.APIKey.Value, Plugin.ShockerID.Value, opInt, intensity, duration);
                    }).Start();
                    break;
                default:
                    Plugin.Logger.LogError("Invalid API Mode; must be \"serial\" or \"web\"");
                    break;
            }
        }

        [HarmonyPostfix]
        //[HarmonyPatch(typeof(Body), "FixedUpdate")]
        [HarmonyPatch(typeof(Body), "HandleBody")]
        private static void update(Body __instance)
        {
            bool dequeued = false;
            while (queue.Count > 0 && queue.Keys[0] <= Time.time)
            {
                if (queue.Values[0].source == Source.PainIncrease || queue.Values[0].source == Source.Defib)
                {
                    painSustainedAdjustment += queue.Values[0].intensity;
                }
                queue.RemoveAt(0);
                dequeued = true;
            }
            
            if (dequeued && queue.Count > 0)
            {
                int intensity = Plugin.CumalativeIntensity.Value ? Math.Min(queue.Values.Sum(e => e.intensity),100) : queue.Values.Max(e => e.intensity);
                int duration = (int)((queue.Keys[0] - Time.time) * 1000f);
                Operate("shock", intensity, duration);
                Plugin.Logger.LogInfo($"Dequeued shock: {intensity}% for {duration}ms");
            }
        

            //if (++fuCount % (int)(Plugin.PainSustainedInterval.Value / Time.fixedDeltaTime / 1000) == 0)
            if (nextInterval <= Time.time)
            {
                nextInterval = Time.time + Plugin.PainSustainedInterval.Value / 1000f;
                //Plugin.Logger.LogInfo($"Next interval: {nextInterval}");

                if (Plugin.PainSustainedEnabled.Value && __instance.alive)
                {
                    float intensity = 1;
                    if (!__instance.conscious)
                    {
                        if (Plugin.PainSustainedUnconsciousEnabled.Value)
                        {
                            intensity *= Plugin.PainSustainedUnconsciousMult.Value;
                        }
                        else
                        {
                            return;
                        }
                    }
                    float pain = (int)__instance.averagePain;
                    int minT = Plugin.PainSustainedMinThreshold.Value;
                    if (pain >= minT)
                    {
                        int maxT = Plugin.PainSustainedMaxThreshold.Value;
                        if (pain >= maxT)
                        {
                            intensity *= Plugin.PainSustainedMaxIntensity.Value;
                        }
                        else
                        {
                            float t = (pain - minT)/(maxT - minT);
                            intensity = Plugin.PainSustainedMinIntensity.Value + (int)(t * (Plugin.PainSustainedMaxIntensity.Value - Plugin.PainSustainedMinIntensity.Value));
                        }
                        if (Plugin.CumalativeIntensity.Value)
                        {
                            intensity += painSustainedAdjustment;
                        }
                        if (intensity > 0)
                        {
                            int duration = Plugin.PainSustainedDuration.Value;
                            Plugin.Logger.LogInfo($"{pain} sustained pain. Triggering shock: {(int)intensity}% for {duration}ms");
                            Trigger(Source.PainSustained, (int)intensity, duration);
                        }
                    }
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Body), "HandleBody")]
        private static void painIncrease(Body __instance)
        {
            if (Plugin.PainIncreaseEnabled.Value && __instance.alive)
            {
                float intensity = 1;
                if (!__instance.conscious)
                {
                    if (Plugin.PainIncreaseUnconsciousEnabled.Value)
                    {
                        intensity *= Plugin.PainIncreaseUnconsciousMult.Value;
                    }
                    else
                    {
                        return;
                    }
                }
                float painDiff = __instance.averagePain - lastPain;
                int minT = Plugin.PainIncreaseMinThreshold.Value;
                if (painDiff >= minT)
                {
                    int maxT = Plugin.PainIncreaseMaxThreshold.Value;
                    if (painDiff >= maxT)
                    {
                        intensity *= Plugin.PainIncreaseMaxIntensity.Value;
                    }
                    else
                    {
                        float t = (painDiff - minT)/(maxT - minT);
                        intensity = Plugin.PainIncreaseMinIntensity.Value + (int)(t * (Plugin.PainIncreaseMaxIntensity.Value - Plugin.PainIncreaseMinIntensity.Value));
                    }
                    painSustainedAdjustment -= (int)intensity;
                    int duration = Plugin.PainIncreaseDuration.Value;
                    Plugin.Logger.LogInfo($"{painDiff} increase in pain. Triggering shock: {(int)intensity}% for {duration}ms");
                    Trigger(Source.PainIncrease, (int)intensity, duration);
                }

                lastPain = __instance.averagePain;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Item), nameof(Item.Defibrillate))]
        private static void defib()
        {
            if (Plugin.DefibEnabled.Value)
            {
                int intensity = Plugin.DefibIntensity.Value;
                painSustainedAdjustment -= intensity;
                int duration = Plugin.DefibDuration.Value;
                Plugin.Logger.LogInfo($"Defib used. Triggering shock: {intensity}% for {duration}ms");
                Trigger(Source.Defib, intensity, duration);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerCamera), "HandleDeathScreen")]
        private static void deathPre(out bool __state, bool ___didDeathScreen)
        {
            __state = ___didDeathScreen;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerCamera), "HandleDeathScreen")]
        private static void deathPost(bool __state, bool ___didDeathScreen)
        {
            if (!__state && ___didDeathScreen && Plugin.DeathEnabled.Value)
            {
                queue.Clear();
                painSustainedAdjustment = 0;
                int intensity = Plugin.DeathIntensity.Value;
                int duration = Plugin.DeathDuration.Value;
                Plugin.Logger.LogInfo($"Player died. Triggering shock: {intensity}% for {duration}ms");
                Trigger(Source.Death, intensity, duration);
            }
        }
    }
}