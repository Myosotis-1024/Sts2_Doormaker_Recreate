using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace MyDoormakerBossMod.Powers;

/// <summary>
/// 门扉缔造者阶段负面效果的公共基类：持续 1 层计数，在携带者所属阵营回合结束时递减并移除。
/// </summary>
public abstract class DoormakerTurnDebuffPower : PowerModel
{
    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>在携带者参与的本回合结束时减少层数（层数归零后 Power 自动移除）。</summary>
    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(base.Owner))
        {
            return;
        }

        Flash();
        await PowerCmd.Decrement(this);
    }

    /// <summary>仅对由该 Power 持有者打出的牌生效。</summary>
    protected bool IsOwnersCardPlay(CardPlay cardPlay) =>
        cardPlay.Card.Owner.Creature == base.Owner;
}
