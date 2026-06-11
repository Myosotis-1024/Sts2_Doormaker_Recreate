using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace MyDoormakerBossMod.Powers;

/// <summary>
/// 狠瞪：本回合内禁止通过卡牌/遗物等方式额外抽牌；回合开始时的正常抽牌（fromHandDraw）不受影响。
/// 实现方式与原版 <see cref="MegaCrit.Sts2.Core.Models.Powers.NoDrawPower"/> 相同。
/// </summary>
public sealed class GlarePower : DoormakerTurnDebuffPower
{
    public override bool ShouldDraw(Player player, bool fromHandDraw)
    {
        // 回合初的正常抽牌仍允许
        if (fromHandDraw)
        {
            return true;
        }

        if (player != base.Owner.Player)
        {
            return true;
        }

        Flash();
        return false;
    }
}
