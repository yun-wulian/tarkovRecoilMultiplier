using BepInEx;
using BepInEx.Configuration;
using EFT.Animations;
using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Windows;

namespace RecoilReducer
{
    [BepInPlugin("com.yunwulian.recoilreducer", "Recoil Reducer", "1.0.0")]
    public class RecoilReducer : BaseUnityPlugin
    {
        public static ConfigEntry<float> RecoilMultiplier;
        public static string DebugInfo { get; set; } = "等待数据...";

        private void Awake()
        {
            // 创建配置项
            RecoilMultiplier = Config.Bind(
                "General",
                "RecoilMultiplier",
                0.25f,
                "后坐力倍率（大于0）"
            );

            // 应用配置限制
            RecoilMultiplier.Value = Mathf.Clamp(RecoilMultiplier.Value, 0f, 999f);

            Logger.LogInfo($"后坐力插件加载完成，倍率: {RecoilMultiplier.Value}");

            // 应用Harmony补丁
            var harmony = new Harmony("com.yunwulian.recoilreducer");
            harmony.PatchAll();

        }

    }

    // 第一个补丁：修改GetRecoil函数
    [HarmonyPatch(typeof(RecoilProcessBase), "GetRecoil")]
    class RecoilPatch
    {
        static void Postfix(ref Vector3 __result, bool useOffset)
        {
            try
            {
                float multiplier = RecoilReducer.RecoilMultiplier.Value;
                Vector3 original = __result;

                // 应用倍率
                __result *= multiplier;

            }
            catch (Exception e)
            {
                RecoilReducer.DebugInfo = $"GetRecoil补丁错误: {e.Message}";
            }
        }
    }

    // 第二个补丁：修改镜头上跳函数
    [HarmonyPatch(typeof(NewRotationRecoilProcess), "CalculateRecoil")]
    class RotationRecoilPatch
    {
        static void Prefix(NewRotationRecoilProcess __instance, float deltaTime)
        {
            try
            {
                // 存储原始值用于调试
                Vector3 originalCurrent = __instance.Current;
                Vector3 originalVelocity = __instance.Velocity;
            }
            catch (Exception e)
            {
                RecoilReducer.DebugInfo = $"CalculateRecoil前缀错误: {e.Message}";
            }
        }

        static void Postfix(NewRotationRecoilProcess __instance)
        {
            try
            {
                float multiplier = RecoilReducer.RecoilMultiplier.Value;

                // 应用倍率到关键变量
                // 修改Current值 - 这是直接影响镜头上跳的变量
                Vector3 originalCurrent = __instance.Current;
                __instance.Current *= multiplier;

                // 同时修改Velocity以确保运动连贯性
                Vector3 originalVelocity = __instance.Velocity;
                __instance.Velocity *= multiplier;

                // 如果需要，也可以修改其他相关变量
                // 例如PreviousCurrent以确保动画流畅
                var previousCurrentField = AccessTools.Field(typeof(NewRotationRecoilProcess), "PreviousCurrent");
                if (previousCurrentField != null)
                {
                    Vector3 previousCurrent = (Vector3)previousCurrentField.GetValue(__instance);
                    previousCurrentField.SetValue(__instance, previousCurrent * multiplier);
                }
            }
            catch (Exception e)
            {
                RecoilReducer.DebugInfo = $"CalculateRecoil后缀错误: {e.Message}";
            }
        }
    }
}