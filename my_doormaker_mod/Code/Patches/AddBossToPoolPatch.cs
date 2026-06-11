using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MyDoormakerBossMod.Encounters;

namespace MyDoormakerBossMod.Patches;

/// <summary>
/// 将自定义 Act 3 Boss 遭遇添加到 Boss 池中。
///
/// 提示：如果实际反编译代码中的类名或方法名与这里不一致，请根据注释调整 TargetMethod() 中的类型/方法名称。
/// </summary>
public static class AddBossToPoolPatch
{
    private static Encounter_DoormakerBoss CreateDoormakerBossEncounter() => new();

    // 该补丁在当前游戏版本中无法可靠定位目标方法，因此暂时禁用。
    // 避免 PatchAll 时因 TargetMethod() 返回 null 而触发 HarmonyException。
    private static class EncounterManager_InitializeActEncounters_Patch
    {
        private static MethodBase? TargetMethod()
        {
            // 备选类名：如果实际反编译代码中叫 EncounterPool、EncounterManager、BossEncounterManager
            // 请在这里补充或替换类型全名。
            var type = AccessTools.TypeByName("MegaCrit.Sts2.Core.EncounterManager")
                       ?? AccessTools.TypeByName("MegaCrit.Sts2.Core.EncounterPool")
                       ?? AccessTools.TypeByName("MegaCrit.Sts2.Core.Managers.EncounterManager");
            return type == null ? null : AccessTools.Method(type, "InitializeActEncounters");
        }

        [HarmonyPostfix]
        private static void Postfix(object __instance, int actIndex, IList<EncounterModel>? __result = null)
        {
            if (actIndex != 3)
            {
                return;
            }

            var bossList = __result ?? FindBossList(__instance);
            if (bossList == null)
            {
                return;
            }

                if (bossList.Any(e => e?.GetType() == typeof(Encounter_DoormakerBoss)))
                {
                    return;
                }

                bossList.Add(CreateDoormakerBossEncounter());
        }
    }

    // 该补丁在当前游戏版本中无法可靠定位目标方法，因此暂时禁用。
    // 避免 PatchAll 时因 TargetMethod() 返回 null 而触发 HarmonyException。
    private static class ActData_CreateBossList_Patch
    {
        private static MethodBase? TargetMethod()
        {
            // 备选类型：实际反编译代码中可能为 ActData、ActEncounterData 或 BossPoolData。
            var type = AccessTools.TypeByName("MegaCrit.Sts2.Core.ActData")
                       ?? AccessTools.TypeByName("MegaCrit.Sts2.Core.Models.ActData")
                       ?? AccessTools.TypeByName("MegaCrit.Sts2.Core.ActEncounterData");
            return type == null ? null : AccessTools.Method(type, "CreateBossList");
        }

        [HarmonyPostfix]
        private static void Postfix(int actIndex, IList<EncounterModel>? __result)
        {
            if (actIndex != 3 || __result == null)
            {
                return;
            }

            if (__result.Any(e => e?.GetType() == typeof(Encounter_DoormakerBoss)))
            {
                return;
            }

            __result.Add(CreateDoormakerBossEncounter());
        }
    }

    private static IList<EncounterModel>? FindBossList(object instance)
    {
        if (instance == null)
        {
            return null;
        }

        var candidateFieldNames = new[]
        {
            "_bossEncounters",
            "bossEncounters",
            "BossList",
            "BossEncounters",
            "bossList"
        };

        foreach (var fieldName in candidateFieldNames)
        {
            var field = AccessTools.Field(instance.GetType(), fieldName);
            if (field?.GetValue(instance) is IList<EncounterModel> list)
            {
                return list;
            }
        }

        return null;
    }
}
