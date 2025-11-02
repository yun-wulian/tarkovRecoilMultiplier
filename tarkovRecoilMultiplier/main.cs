using BepInEx;
using BepInEx.Configuration;
using EFT.Animations;
using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace RecoilReducer
{
    [BepInPlugin("com.yunwulian.recoilreducer", "Recoil Reducer", "1.0.0")]
    public class RecoilReducer : BaseUnityPlugin
    {
        public static ConfigEntry<float> RecoilMultiplier;
        public static string DebugInfo { get; set; } = "等待数据...";

        // 存储原始强度值，避免重复应用倍率
        public static readonly System.Collections.Generic.Dictionary<RecoilProcessBase, float> _originalIntensities =
            new System.Collections.Generic.Dictionary<RecoilProcessBase, float>();

        private void Awake()
        {
            // 创建配置项
            RecoilMultiplier = Config.Bind(
                "General",
                "RecoilMultiplier",
                0.25f,
                "后坐力倍率（0-1为减少，1为原版，大于1为增加）"
            );

            // 应用配置限制
            RecoilMultiplier.Value = Mathf.Clamp(RecoilMultiplier.Value, 0f, 999f);

            Logger.LogInfo($"后坐力插件加载完成，倍率: {RecoilMultiplier.Value}");

            // 应用Harmony补丁
            var harmony = new Harmony("com.yunwulian.recoilreducer");
            harmony.PatchAll();
        }
    }

    [HarmonyPatch(typeof(RecoilProcessBase), "CalculateRecoil")]
    class CalculateRecoilPatch
    {
        static void Prefix(RecoilProcessBase __instance, float deltaTime)
        {
            float multiplier = RecoilReducer.RecoilMultiplier.Value;

            // 如果这是第一次处理这个实例，记录原始强度
            if (!RecoilReducer._originalIntensities.ContainsKey(__instance)||__instance.NeedUpdate)
            {
                RecoilReducer._originalIntensities[__instance] = __instance.Intensity;
            }

            // 获取原始强度并应用当前倍率
            float originalIntensity = RecoilReducer._originalIntensities[__instance];
            __instance.Intensity = originalIntensity * multiplier;

            // 更新调试信息
            RecoilReducer.DebugInfo = $"倍率: {multiplier}\n" +
                                     $"原始强度: {originalIntensity}\n" +
                                     $"当前强度: {__instance.Intensity}";
        }
    }
}