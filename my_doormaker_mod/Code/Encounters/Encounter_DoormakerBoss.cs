using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MyDoormakerBossMod.Monsters;

namespace MyDoormakerBossMod.Encounters;

/// <summary>
/// 门扉缔造者 Boss 战遭遇战：仅生成一只 <see cref="MyDoormakerBoss"/>。
/// </summary>
public sealed class Encounter_DoormakerBoss : EncounterModel
{
    public override RoomType RoomType => RoomType.Boss;

    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        new[] { ModelDb.Monster<MyDoormakerBoss>() };

    /// <summary>
    /// 返回仅包含一只门扉缔造者 Boss 的生成列表（槽位为 null，使用默认站位）。
    /// </summary>
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        return new List<(MonsterModel, string?)>
        {
            (ModelDb.Monster<MyDoormakerBoss>().ToMutable(), null)
        };
    }
}