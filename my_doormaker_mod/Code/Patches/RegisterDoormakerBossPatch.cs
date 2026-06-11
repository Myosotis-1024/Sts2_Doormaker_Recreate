using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MyDoormakerBossMod.Encounters;

namespace MyDoormakerBossMod.Patches;

/// <summary>
/// 将自定义 Boss 遭遇注册进游戏遭遇列表，并加入第三幕（Glory）的 Boss 池。
/// </summary>
[HarmonyPatch]
internal static class RegisterDoormakerBossPatch
{
    private static EncounterModel DoormakerEncounter =>
        ModelDb.Encounter<Encounter_DoormakerBoss>();

    /// <summary>使开发者控制台 <c>fight</c> 命令能列出并进入该遭遇。</summary>
    [HarmonyPatch(typeof(ModelDb), "get_AllEncounters")]
    [HarmonyPostfix]
    private static void AppendToAllEncounters(ref IEnumerable<EncounterModel> __result)
    {
        if (__result.Any(e => e.Id == DoormakerEncounter.Id))
        {
            return;
        }

        __result = __result.Append(DoormakerEncounter);
    }

    /// <summary>把 Boss 加入 Glory（第三幕）的普通遭遇表。</summary>
    [HarmonyPatch(typeof(Glory), nameof(Glory.GenerateAllEncounters))]
    [HarmonyPostfix]
    private static void AppendToGloryEncounters(ref IEnumerable<EncounterModel> __result)
    {
        if (__result.Any(e => e.Id == DoormakerEncounter.Id))
        {
            return;
        }

        __result = __result.Append(DoormakerEncounter);
    }

    /// <summary>把 Boss 加入 Glory 的 Boss 发现顺序（可在第三幕 Boss 节点出现）。</summary>
    [HarmonyPatch(typeof(Glory), "get_BossDiscoveryOrder")]
    [HarmonyPostfix]
    private static void AppendToGloryBossOrder(ref IEnumerable<EncounterModel> __result)
    {
        if (__result.Any(e => e.Id == DoormakerEncounter.Id))
        {
            return;
        }

        __result = __result.Append(DoormakerEncounter);
    }
}
