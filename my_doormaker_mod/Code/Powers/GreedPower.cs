using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace MyDoormakerBossMod.Powers;

/// <summary>
/// 贪婪：持有者每打出一张牌，在已支付费用后再失去 1 点当前能量。
/// </summary>
public sealed class GreedPower : DoormakerTurnDebuffPower
{
    private const decimal ExtraEnergyLoss = 1m;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsOwnersCardPlay(cardPlay))
        {
            return;
        }

        Player? player = base.Owner.Player;
        if (player == null)
        {
            return;
        }

        Flash();
        await PlayerCmd.LoseEnergy(ExtraEnergyLoss, player);
    }
}
