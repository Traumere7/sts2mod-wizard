using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using WizardAmnesia = Wizard.Scripts.Cards.Amnesia;

namespace Wizard.Scripts.Utils;

/// <summary>
/// 第四幕「13 种状态牌」固定池（用户 2026-12-18 口径）：
/// Beckon, Burn, Dazed, Debris, Infection, Sadness, Slimed, Soot, Toxic, Void, Wither, Wound + 本 mod 的 WIZARD-AMNESIA。
/// 注意：不是原版 StatusCardPool 的 13 张（原版含着 FRANTIC_ESCAPE；且运行时池会被本 mod Amnesia 加成 14 张）。
/// 不要枚举 StatusCardPool 运行时列表，始终用本表。
/// </summary>
public static class Act4StatusPool
{
    public static List<CardModel> CreateCanonicalCards() =>
    [
        ModelDb.Card<Beckon>(),
        ModelDb.Card<Burn>(),
        ModelDb.Card<Dazed>(),
        ModelDb.Card<Debris>(),
        ModelDb.Card<Infection>(),
        ModelDb.Card<Sadness>(),
        ModelDb.Card<Slimed>(),
        ModelDb.Card<Soot>(),
        ModelDb.Card<Toxic>(),
        ModelDb.Card<MegaCrit.Sts2.Core.Models.Cards.Void>(),
        ModelDb.Card<Wither>(),
        ModelDb.Card<Wound>(),
        ModelDb.Card<WizardAmnesia>(),
    ];
}
