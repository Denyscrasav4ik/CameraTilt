using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using System.Runtime.CompilerServices;

namespace CameraTilt
{
    [BepInPlugin("denyscrasav4ik.thedumbfactory.cameratilt", "Camera Tilt", "1.0.1")]
    public class TiltPlugin : BaseUnityPlugin
    {
        internal static ConfigEntry<float>? TiltMultiplier;
        internal static ConfigEntry<float>? MaxTilt;
        internal static ConfigEntry<float>? SmoothingSpeed;

        private void Awake()
        {
            TiltMultiplier = Config.Bind(
                "Movement",
                "TiltMultiplier",
                -0.5f,
                "How much the camera tilts based on speed. Negative leans into the turn, positive leans away."
            );

            MaxTilt = Config.Bind(
                "Movement",
                "MaxTilt",
                15f,
                "The maximum angle in degrees the screen can tilt. Prevents the camera from spinning upside down."
            );

            SmoothingSpeed = Config.Bind(
                "Movement",
                "SmoothingSpeed",
                8f,
                "How fast the camera transitions to the target tilt. Lower values feel floatier, higher values snap instantly."
            );

            Harmony harmony = new Harmony("denyscrasav4ik.thedumbfactory.cameratilt");
            harmony.PatchAll();
        }
    }

    [HarmonyPatch(typeof(PlayerEntity), "VirtualUpdate")]
    public class PlayerTiltPatch
    {
        private static readonly ConditionalWeakTable<PlayerEntity, StrongBox<float>> currentTilts = new();

        static void Postfix(PlayerEntity __instance)
        {
            bool isSpinning = Traverse.Create(__instance).Field("playerSpinning").GetValue<bool>();
            if (isSpinning) return;

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0) return;

            Vector3 realVelocity = __instance.Velocity / deltaTime;

            float sideSpeed = Vector3.Dot(realVelocity, __instance.transform.right);
            float targetTilt = Mathf.Clamp(
                sideSpeed * TiltPlugin.TiltMultiplier!.Value,
                -TiltPlugin.MaxTilt!.Value,
                TiltPlugin.MaxTilt.Value
            );

            StrongBox<float> tiltBox = currentTilts.GetOrCreateValue(__instance);
            tiltBox.Value = Mathf.Lerp(tiltBox.Value, targetTilt, deltaTime * TiltPlugin.SmoothingSpeed!.Value);

            float baseRotation = __instance.Flipped ? 180f : 0f;
            __instance.SetBaseRotation(baseRotation + tiltBox.Value);
        }
    }

    public class StrongBox<T>
    {
        public T Value;

        public StrongBox()
        {
            Value = default!;
        }

        public StrongBox(T value)
        {
            Value = value;
        }
    }
}
