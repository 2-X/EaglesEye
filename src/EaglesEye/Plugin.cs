using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Zorro.Settings;

namespace MrBub.EaglesEye
{
    [BepInPlugin(GUID, ModName, Version)]
    public class EaglesEyePlugin : BaseUnityPlugin
    {
        public const string GUID = "mrbub.eagleseye";
        public const string ModName = "EaglesEye";
        public const string Version = "3.0.0";

        private readonly Harmony _harmony = new Harmony(GUID);

        private void Awake()
        {
            Logger.LogInfo("EaglesEye: Initializing...");
            EaglesEyeFovPatch.Initialize(Config, Logger);
            _harmony.PatchAll();
            Logger.LogInfo("EaglesEye: Loaded successfully.");
        }

        private void OnDestroy()
        {
            _harmony.UnpatchSelf();
            Logger.LogInfo("EaglesEye: Unloaded.");
        }
    }

    [HarmonyPatch(typeof(MainCameraMovement), "GetFov")]
    public class EaglesEyeFovPatch
    {
        private static float currentFov;
        private static float targetZoomFov;
        private static bool isZooming;

        private static ConfigEntry<float>? minZoomFov;
        private static ConfigEntry<float>? scrollSpeed;
        private static ConfigEntry<KeyCode>? holdKey;
        private static ConfigEntry<bool>? showOverlay;
        private static ManualLogSource? Logger;

        public static void Initialize(ConfigFile config, ManualLogSource logger)
        {
            Logger = logger;
            minZoomFov = config.Bind("Zoom", "MinZoomFOV", 10f, "Minimum FOV when fully zoomed in.");
            scrollSpeed = config.Bind("Zoom", "ScrollSpeed", 2f, "How fast to zoom with scroll wheel.");
            holdKey = config.Bind("Zoom", "HoldKey", KeyCode.C, "Key to hold for zoom.");
            showOverlay = config.Bind("Zoom", "ShowBinocularOverlay", true, "Show binocular overlay while zooming.");
        }

        private static bool Prefix(ref float __result)
        {
            FovSetting setting = GameHandler.Instance.SettingsHandler.GetSetting<FovSetting>();
            if (setting == null)
            {
                Logger?.LogError("EaglesEye: Could not find FovSetting! Using fallback FOV 70.");
                __result = 70f;
                return false;
            }

            float num = ((FloatSetting)setting).Value;

            if (Character.localCharacter != null && Character.localCharacter.data.isClimbing)
            {
                ExtraFovSetting climbSetting = GameHandler.Instance.SettingsHandler.GetSetting<ExtraFovSetting>();
                if (climbSetting != null)
                {
                    num += ((FloatSetting)climbSetting).Value;
                }
            }

            if (Input.GetKey(holdKey!.Value))
            {
                if (!isZooming)
                {
                    targetZoomFov = num / 3f;
                    isZooming = true;
                }

                targetZoomFov -= Input.mouseScrollDelta.y * scrollSpeed!.Value;
                targetZoomFov = Mathf.Clamp(targetZoomFov, minZoomFov!.Value, num);
                currentFov += (targetZoomFov - currentFov) / 6f;

                if (showOverlay!.Value && GUIManager.instance != null)
                {
                    GUIManager.instance.EnableBinocularOverlay();
                }
            }
            else
            {
                if (isZooming)
                {
                    targetZoomFov = num;
                    isZooming = false;
                }

                currentFov += (num - currentFov) / 6f;
            }

            __result = currentFov;
            return false;
        }
    }
}
