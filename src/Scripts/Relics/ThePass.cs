using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using Wizard.Scripts.Pools;

namespace Wizard.Scripts.Relics;

/// <summary>
/// 通行证 / ThePass —— 第四幕前置事件的**无效果事件遗物**。
/// `RelicRarity.Event` ⇒ 不进随机遗物池；只能由事件发放。
/// 持有它（多人时全员持有）才会在建筑师事件后进入 ACT IV：Backroom。
/// </summary>
[Pool(typeof(WizardRelicPool))]
public class ThePass : ArcaneRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
}
