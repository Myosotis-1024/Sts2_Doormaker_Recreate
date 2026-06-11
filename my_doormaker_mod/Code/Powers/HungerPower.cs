using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace MyDoormakerBossMod.Powers;

/// <summary>
/// 饥饿：持有者每打出一张牌，该牌在打出后被消耗（Exhaust）。
/// </summary>
public sealed class HungerPower : DoormakerTurnDebuffPower
{
    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsOwnersCardPlay(cardPlay))
        {
            return;
        }

        CardModel card = cardPlay.Card;

        // 已在消耗堆或不在战斗中的牌无需处理
        if (card.Pile?.Type == PileType.Exhaust)
        {
            return;
        }

        Flash();
        await CardCmd.Exhaust(choiceContext, card);
    }
}
