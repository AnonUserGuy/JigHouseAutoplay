using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;

namespace JigHouseAutoplay;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class JigHouseAutoplayPlugin : BaseUnityPlugin
{
    /// <summary>
    /// plugin name within logger
    /// </summary>
    public static readonly string LoggerName = MyPluginInfo.PLUGIN_GUID;

    public static new ManualLogSource Logger;
    public Harmony Harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);

    public static bool inputDown = false;
    public static bool input = false;

    private static ConfigEntry<bool> autoplayEnabled;
    private static ConfigEntry<bool> extraMenuOptionsEnabled;
    private static ConfigEntry<float> birdReleaseTime;
    private static ConfigEntry<float> maidReleaseTime;
    private static ConfigEntry<LogLevel> logSceneIndices;

    private void Awake()
    {
        // Plugin startup logic
        BepInEx.Logging.Logger.Sources.Remove(base.Logger);
        Logger = BepInEx.Logging.Logger.CreateLogSource(LoggerName);
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

        LoadConfigs();

        Harmony.PatchAll();

        if (logSceneIndices.Value != LogLevel.None)
        {
            // Apply hook to log scene loading if enabled in config
            SceneManager.sceneLoaded += delegate (Scene scene, LoadSceneMode mode)
            {
                Logger.Log(logSceneIndices.Value, $"{scene.buildIndex} - {scene.name}");
            };
        }
    }

    private void LoadConfigs()
    {
        autoplayEnabled = Config.Bind("General",
            "AutoplayEnabled",
            true,
            "Perform inputs automatically.");

        extraMenuOptionsEnabled = Config.Bind("General",
            "ExtraMenuOptionsEnabled",
            true,
            "Press number key anywhere to access corresponding scene.\n" +
            "   0 - Title Screen" +
            "   1 - Level Select\n" +
            "   2 - Stage 1 (Ant Game)\n" +
            "   3 - Stage 2 (Maid Game)\n" +
            "   4 - Stage 3 (Bird Game)\n" +
            "   5 - Credits");

        birdReleaseTime = Config.Bind("Timing",
            "BirdReleaseTime",
            0.25f,
            "How long to wait (in beats) before releasing the button in the bird game.");

        maidReleaseTime = Config.Bind("Timing",
            "MaidReleaseTime",
            0.16666667f,
            "How long to wait (in beats) before releasing the button in the maid game.");

        logSceneIndices = Config.Bind("Logging.Modding",
            "LogSceneIndices",
            LogLevel.None,
            "Log level for vanilla scene loading, including scene name + build index. (for locating level and sharedassets files)");
    }

    [HarmonyPatch(typeof(Utils), "GetInputDown")]
    private static class UtilsGetInputDownPatch
    {
        static bool Prefix(ref bool __result)
        {
            if (inputDown)
            {
                __result = true;
                return false; // skip original
            }
            return true; // don't skip original
        }
    }

    [HarmonyPatch(typeof(Utils), "GetInput")]
    private static class UtilsGetInputPatch
    {
        static bool Prefix(ref bool __result)
        {
            if (input)
            {
                __result = true;
                return false; // skip original
            }
            return true; // don't skip original
        }
    }

    [HarmonyPatch(typeof(MenuScript), "Update")]
    private static class MenuScriptUpdatePatch
    {
        static bool Prefix()
        {
            return ExtraMenuOptions();
        }
    }
    [HarmonyPatch(typeof(AnyKey), "Update")]
    private static class AnyKeyUpdatePatch
    {
        static void Postfix()
        {
            ExtraMenuOptions();
        }
    }

    private static bool ExtraMenuOptions()
    {
        if (extraMenuOptionsEnabled.Value)
        {
            for (int i = 0; i < 10 && i < SceneManager.sceneCountInBuildSettings; i++)
            {
                if (Input.GetKeyDown((KeyCode)(i + (int)KeyCode.Alpha0)))
                {
                    SceneManager.LoadScene(i);
                }
            }
            return false; // skip original
        }
        return true; // don't skip original
    }

    // BIRD //
    [HarmonyPatch(typeof(BirdScript), "Update")]
    private static class BirdScriptUpdatePatch
    {
        private static readonly AccessTools.FieldRef<BirdScript, float?> targetRef =
            AccessTools.FieldRefAccess<BirdScript, float?>("target");

        private static float lastInput = float.NegativeInfinity;
        static void Prefix(BirdScript __instance)
        {
            if (!autoplayEnabled.Value || !__instance.isPlayer)
            {
                return;
            }
            if (targetRef(__instance).HasValue && __instance.jukebox.VisualBeats >= targetRef(__instance).Value)
            {
                inputDown = true;
                input = true;
                lastInput = targetRef(__instance).Value;
            }
        }
        static void Postfix(BirdScript __instance)
        {
            inputDown = false;
            if (__instance.jukebox.VisualBeats >= lastInput + birdReleaseTime.Value)
            {
                input = false;
            }
        }
    }

    // MAID //
    [HarmonyPatch(typeof(MaidScript), "Update")]
    private static class MaidScriptUpdatePatch
    {
        private static readonly AccessTools.FieldRef<MaidScript, IList> chopsRef =
            AccessTools.FieldRefAccess<MaidScript, IList>("chops");

        private static bool hasCabbaged = false;
        private static FieldInfo hitField;
        private static FieldInfo beatsField;

        private static readonly HashSet<int> toChop = [];
        private static float lastInput = float.NegativeInfinity;

        static void Prefix(MaidScript __instance)
        {
            if (!autoplayEnabled.Value || chopsRef(__instance).Count < 1)
            {
                toChop.Clear();
                return;
            }
            for (int i = 0; i < chopsRef(__instance).Count; i++)
            {
                object cabbage = chopsRef(__instance)[i];
                if (!hasCabbaged)
                {
                    hasCabbaged = true;
                    hitField = AccessTools.Field(cabbage.GetType(), "hit");
                    beatsField = AccessTools.Field(cabbage.GetType(), "beats");
                }

                if (!(bool)hitField.GetValue(cabbage))
                {
                    toChop.Add(i);
                }
                
                if (toChop.Contains(i) && __instance.jukebox.VisualBeats >= (float)beatsField.GetValue(cabbage))
                {
                    toChop.Remove(i);
                    inputDown = true;
                    input = true;
                    lastInput = (float)beatsField.GetValue(cabbage);
                }
            }
        }
        static void Postfix(MaidScript __instance)
        {
            inputDown = false;
            if (__instance.jukebox.VisualBeats >= lastInput + maidReleaseTime.Value)
            {
                input = false;
            }
        }
    }

    // ANT //
    [HarmonyPatch(typeof(AntScript), "Update")]
    private static class AntScriptUpdatePatch
    {
        private static readonly AccessTools.FieldRef<AntScript, float> marchBeatRef =
            AccessTools.FieldRefAccess<AntScript, float>("marchBeat");

        private static readonly AccessTools.FieldRef<AntScript, Queue<float>> hopsRef =
            AccessTools.FieldRefAccess<AntScript, Queue<float>>("hops");

        private static float raise = float.NegativeInfinity;

        static void Prefix(AntScript __instance)
        {
            if (!autoplayEnabled.Value || !__instance.isPlayer)
            {
                return;
            }
            float marchBeat = marchBeatRef(__instance);
            bool hop = false;
            if (hopsRef(__instance).Count != 0 && marchBeat == hopsRef(__instance).Peek() + 1f)
            {
                hop = true;
                marchBeat += 0.5f;
            }
            if (__instance.jukeboxScript.VisualBeats >= marchBeat)
            {
                inputDown = true;
                input = true;
                if (hop)
                {
                    raise = marchBeat;
                } 
                else
                {
                    raise = marchBeat + 0.5f;
                }
            }
        }
        static void Postfix(AntScript __instance)
        {
            inputDown = false;
            if (__instance.jukeboxScript.VisualBeats >= raise)
            {
                input = false;
            }
        }
    }
}
