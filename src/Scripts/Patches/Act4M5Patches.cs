using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;
using Wizard.Scripts.Acts;

namespace Wizard.Scripts.Patches;

/// <summary>
/// Backroom 商店的乱码文本：长度 3–7 的随机可显示 ASCII（0x21–0x7E，无空格），
/// 用 entry 的 Id + 用途(price/name) 做确定性种子 → 同一商品反复 UpdateVisual 不乱跳，
/// 不会污染真实 Cost / 卡牌 Title / 模型名称。
/// </summary>
internal static class Act4ShopText
{
    public static bool IsBackroomEntry(MerchantEntry entry) =>
        entry.Player.RunState.Act is Backroom;

    public static bool InBackroom()
    {
        RunManager? manager = RunManager.Instance;
        return manager != null && Act4Flow.GetState(manager)?.Act is Backroom;
    }

    public static string Gibberish(MerchantEntry entry, string purpose)
    {
        ulong state = 14695981039346656037UL;
        void Mix(ulong v)
        {
            state ^= v;
            state *= 1099511628211UL;
        }

        Mix(entry.Id ?? 0u);
        Mix((ulong)entry.GetHashCode());
        foreach (char c in entry.GetType().Name) Mix(c);
        foreach (char c in purpose) Mix(c);

        ulong Next()
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        int length = 3 + (int)(Next() % 5UL); // 3..7
        char[] chars = new char[length];
        const string pool = "!\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ^_`abcdefghijklmnopqrstuvwxyz|~";
        // printable ASCII (0x21–0x7E)、无空格；为避免 MegaLabel/RichText 把方括号当 BBCode，剔除了 [ \ ] { }。
        for (int i = 0; i < length; i++)
        {
            chars[i] = pool[(int)(Next() % (ulong)pool.Length)];
        }

        return new string(chars);
    }
}

/// <summary>休息处 Header 从默认的「下一步该做什么」改成 Backroom 专属文案（仅 Backroom）。</summary>
[HarmonyPatch(typeof(NRestSiteRoom), "_Ready")]
internal static class Act4RestSiteHeaderPatch
{
    [HarmonyPostfix]
    private static void Postfix(NRestSiteRoom __instance)
    {
        IRunState? state = Traverse.Create(__instance).Field("_runState").GetValue<IRunState>();
        if (state?.Act is not Backroom)
        {
            return;
        }

        MegaLabel? header = __instance.GetNodeOrNull<MegaLabel>("%Header");
        if (header == null)
        {
            return;
        }

        header.SetTextAutoSize(new LocString("acts", "WIZARD-BACKROOM.restSitePrompt").GetFormattedText());
        // Header 是 MegaLabel（Label 子类，不解析 BBCode）；[red] 会原样显示。
        // 改成实例主题色 override，把整句染成 game 的 StsColors.red（FF5555）。
        header.AddThemeColorOverride("font_color", new Color("FF5555"));
    }
}

/// <summary>商店：商人沉默 —— 任意随机台词都改成 "......."（只在 Backroom）。</summary>
[HarmonyPatch(typeof(NMerchantDialogue), "ShowRandom")]
internal static class Act4MerchantDialoguePatch
{
    [HarmonyPostfix]
    private static void Postfix(NMerchantDialogue __instance)
    {
        if (!Act4ShopText.InBackroom())
        {
            return;
        }

        MegaRichTextLabel? label = Traverse.Create(__instance).Field("_label").GetValue<MegaRichTextLabel>();
        if (label != null)
        {
            label.Text = ".......";
        }
    }
}

/// <summary>商店：商人语音全部静音（merchant_welcome / thank_yous / disappointment / passive）。</summary>
[HarmonyPatch(typeof(SfxCmd), "Play", new[] { typeof(string), typeof(float) })]
internal static class Act4MerchantSfxPatch
{
    [HarmonyPrefix]
    private static bool Prefix(string sfx)
    {
        return !(Act4ShopText.InBackroom()
            && sfx.StartsWith("event:/sfx/npcs/merchant/", StringComparison.Ordinal));
    }
}

/// <summary>各商品价格标签的乱码显示（只改标签文本；真实 Cost/EnoughGold/扣款不动）。</summary>
internal static class Act4ShopPriceDisplay
{
    private static readonly FieldInfo CostLabelField =
        AccessTools.Field(typeof(NMerchantSlot), "_costLabel")!;

    public static void Apply(NMerchantSlot slot)
    {
        MerchantEntry? entry = slot.Entry;
        if (entry == null || !entry.IsStocked || !Act4ShopText.IsBackroomEntry(entry))
        {
            return;
        }

        if (CostLabelField.GetValue(slot) is MegaLabel label)
        {
            label.SetTextAutoSize(Act4ShopText.Gibberish(entry, "price"));
        }
    }
}

[HarmonyPatch(typeof(NMerchantCard), "UpdateVisual")]
internal static class Act4ShopCardPricePatch
{
    [HarmonyPostfix]
    private static void Postfix(NMerchantCard __instance) => Act4ShopPriceDisplay.Apply(__instance);
}

[HarmonyPatch(typeof(NMerchantRelic), "UpdateVisual")]
internal static class Act4ShopRelicPricePatch
{
    [HarmonyPostfix]
    private static void Postfix(NMerchantRelic __instance) => Act4ShopPriceDisplay.Apply(__instance);
}

[HarmonyPatch(typeof(NMerchantPotion), "UpdateVisual")]
internal static class Act4ShopPotionPricePatch
{
    [HarmonyPostfix]
    private static void Postfix(NMerchantPotion __instance) => Act4ShopPriceDisplay.Apply(__instance);
}

[HarmonyPatch(typeof(NMerchantCardRemoval), "UpdateVisual")]
internal static class Act4ShopCardRemovalPricePatch
{
    [HarmonyPostfix]
    private static void Postfix(NMerchantCardRemoval __instance) => Act4ShopPriceDisplay.Apply(__instance);
}

/// <summary>
/// 商店卡牌标题乱码：只对位于 NMerchantCard 内的 NCard 生效（NCard.UpdateTitleLabel postfix）。
/// 购买后进牌组的是原 CardModel.Title，不受影响。
/// </summary>
[HarmonyPatch(typeof(NCard), "UpdateTitleLabel")]
internal static class Act4ShopCardTitlePatch
{
    [HarmonyPostfix]
    private static void Postfix(NCard __instance)
    {
        Node? node = __instance.GetParent();
        NMerchantCard? cardSlot = null;
        while (node != null)
        {
            if (node is NMerchantCard merchantCard)
            {
                cardSlot = merchantCard;
                break;
            }

            node = node.GetParent();
        }

        if (cardSlot?.Entry is not MerchantEntry entry || !Act4ShopText.IsBackroomEntry(entry))
        {
            return;
        }

        MegaLabel? title = Traverse.Create(__instance).Field("_titleLabel").GetValue<MegaLabel>();
        title?.SetTextAutoSize(Act4ShopText.Gibberish(entry, "name"));
    }
}

/// <summary>
/// 商店卡牌的描述文本也乱码：NCard.UpdateVisuals 的 postfix，仅对位于 NMerchantCard 内的 NCard。
/// 不改 Model.GetDescriptionForPile；购买后进牌组的牌仍然正常。
/// </summary>
[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
internal static class Act4ShopCardDescriptionPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCard __instance)
    {
        Node? node = __instance.GetParent();
        NMerchantCard? cardSlot = null;
        while (node != null)
        {
            if (node is NMerchantCard merchantCard)
            {
                cardSlot = merchantCard;
                break;
            }

            node = node.GetParent();
        }

        if (cardSlot?.Entry is not MerchantEntry entry || !Act4ShopText.IsBackroomEntry(entry))
        {
            return;
        }

        MegaRichTextLabel? description =
            Traverse.Create(__instance).Field("_descriptionLabel").GetValue<MegaRichTextLabel>();
        description?.SetTextAutoSize(
            "[center]" + Act4ShopText.Gibberish(entry, "description") + "[/center]");
    }
}

/// <summary>商店卡牌悬停解释（关键字/状态说明）也乱码：prefixed 替换 HoverTips 的 Title + Description。</summary>
[HarmonyPatch(typeof(NMerchantCard), "CreateHoverTip")]
internal static class Act4ShopCardTooltipPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NMerchantCard __instance)
    {
        if (__instance.Entry is not MerchantCardEntry entry
            || entry.CreationResult is not { } creationResult
            || !Act4ShopText.IsBackroomEntry(entry))
        {
            return true;
        }

        List<IHoverTip> tips = creationResult.Card.HoverTips
            .Select((tip, index) => Act4ShopTooltipText.GibberishTip(tip, entry, index))
            .ToList();

        NHoverTipSet? set = NHoverTipSet.CreateAndShow(__instance, tips);
        set?.SetAlignment(Act4ShopTooltipText.GetHitboxRect(__instance), HoverTip.GetHoverTipAlignment(__instance));
        set?.SetFollowOwner();
        return false;
    }
}

/// <summary>遗物/药水在商店悬停里显示的名字乱码（只替换 hover tip 的 Title，不改模型）。</summary>
internal static class Act4ShopTooltipText
{
    private static readonly PropertyInfo HoverTitleProperty =
        typeof(HoverTip).GetProperty("Title", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;

    private static readonly PropertyInfo HoverDescriptionProperty =
        typeof(HoverTip).GetProperty("Description", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;

    private static readonly MethodInfo HitboxRectMethod =
        typeof(NMerchantSlot).GetMethod("GetHoveredHitboxGlobalRect",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

    internal static Rect2 GetHitboxRect(NMerchantSlot slot) =>
        (Rect2)HitboxRectMethod.Invoke(slot, null)!;

    internal static IHoverTip GibberishTip(IHoverTip tip, MerchantEntry entry, int index)
    {
        if (tip is not HoverTip hoverTip)
        {
            return tip;
        }

        object boxed = hoverTip;
        if (!string.IsNullOrEmpty(hoverTip.Title))
        {
            HoverTitleProperty.SetValue(boxed, Act4ShopText.Gibberish(entry, $"tip_title_{index}"));
        }

        if (!string.IsNullOrEmpty(hoverTip.Description))
        {
            HoverDescriptionProperty.SetValue(boxed, Act4ShopText.Gibberish(entry, $"tip_desc_{index}"));
        }

        return (HoverTip)boxed;
    }

    /// <summary>把每条 HoverTip 的 Title 和 Description 都替换为乱码；首条 Title 用商品名同一套 seed。</summary>
    public static void ShowWithGibberishText(NMerchantSlot slot, IEnumerable<IHoverTip> hoverTips, MerchantEntry entry)
    {
        List<IHoverTip> tips = [];
        int index = 0;
        foreach (IHoverTip tip in hoverTips)
        {
            tips.Add(GibberishTip(tip, entry, index++));
        }

        if (tips.Count > 0 && tips[0] is HoverTip first && first.Title != null)
        {
            object boxed = first;
            HoverTitleProperty.SetValue(boxed, Act4ShopText.Gibberish(entry, "name"));
            tips[0] = (HoverTip)boxed;
        }

        NHoverTipSet? set = NHoverTipSet.CreateAndShow(slot, tips);
        set?.SetGlobalPosition(slot.GlobalPosition);
        if (set != null)
        {
            bool alignLeft = slot.GlobalPosition.X > slot.GetViewport().GetVisibleRect().Size.X * 0.5f;
            Rect2 rect = (Rect2)HitboxRectMethod.Invoke(slot, null)!;
            set.SetAlignment(rect, alignLeft ? HoverTipAlignment.Left : HoverTipAlignment.Right);
            set.SetFollowOwner();
        }
    }
}

[HarmonyPatch(typeof(NMerchantRelic), "CreateHoverTip")]
internal static class Act4ShopRelicTooltipPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NMerchantRelic __instance)
    {
        if (__instance.Entry is not MerchantRelicEntry entry
            || entry.Model is not { } model
            || !Act4ShopText.IsBackroomEntry(entry))
        {
            return true;
        }

        Act4ShopTooltipText.ShowWithGibberishText(__instance, model.HoverTips, entry);
        return false;
    }
}

[HarmonyPatch(typeof(NMerchantPotion), "CreateHoverTip")]
internal static class Act4ShopPotionTooltipPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NMerchantPotion __instance)
    {
        if (__instance.Entry is not MerchantPotionEntry entry
            || entry.Model is not { } model
            || !Act4ShopText.IsBackroomEntry(entry))
        {
            return true;
        }

        Act4ShopTooltipText.ShowWithGibberishText(__instance, model.HoverTips, entry);
        return false;
    }
}

/// <summary>
/// 商店删牌服务的悬停说明也乱码：NMerchantCardRemoval.CreateHoverTip 是 Title/Description 两个
/// LocString 直接 new HoverTip(title, description)；这里 prefix 构造同样两个 LocString 的 tip
/// 再用统一乱码 helper 显示（保留 Amount 占位符，避免 LocString 格式化异常）。
/// </summary>
[HarmonyPatch(typeof(NMerchantCardRemoval), "CreateHoverTip")]
internal static class Act4ShopCardRemovalTooltipPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NMerchantCardRemoval __instance)
    {
        if (__instance.Entry is not MerchantCardRemovalEntry entry
            || !Act4ShopText.IsBackroomEntry(entry))
        {
            return true;
        }

        PropertyInfo? titleProperty = typeof(NMerchantCardRemoval).GetProperty(
            "Title", BindingFlags.Instance | BindingFlags.NonPublic);
        PropertyInfo? descriptionProperty = typeof(NMerchantCardRemoval).GetProperty(
            "Description", BindingFlags.Instance | BindingFlags.NonPublic);
        LocString? title = titleProperty?.GetValue(__instance) as LocString;
        LocString? description = descriptionProperty?.GetValue(__instance) as LocString;
        if (title == null || description == null)
        {
            return true;
        }

        description.Add("Amount", MerchantCardRemovalEntry.PriceIncrease);
        HoverTip tip = new HoverTip(title, description);
        Act4ShopTooltipText.ShowWithGibberishText(__instance, new IHoverTip[] { tip }, entry);
        return false;
    }
}

/// <summary>
/// 第一只 Boss（Doormaker，BossMapPoint）也要有标准 Boss 房奖励：金币 + 药水判定 + 3 选 1 卡牌，无 Boss 遗物。
/// 原版 RewardsSet.WithRewardsFromRoom 在「最后一幕」对所有 Boss 房都抑制默认奖励（双 Boss 机制）。
/// 仅对 Backroom 的 BossMapPoint（第一 Boss，且存在 SecondBossMapPoint）补一次 GenerateRewardsFor；
/// 第二 Boss（VariantDemise）仍走原版空奖励→继续→胜利。
/// </summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Rewards.RewardsSet), nameof(MegaCrit.Sts2.Core.Rewards.RewardsSet.WithRewardsFromRoom))]
internal static class Act4FirstBossRewardsPatch
{
    [HarmonyPostfix]
    private static void Postfix(MegaCrit.Sts2.Core.Rewards.RewardsSet __instance, MegaCrit.Sts2.Core.Rooms.AbstractRoom room)
    {
        if (room.RoomType != MegaCrit.Sts2.Core.Rooms.RoomType.Boss)
        {
            return;
        }

        Player player = __instance.Player;
        IRunState state = player.RunState;
        if (state.Act is not Backroom
            || state.CurrentMapPoint != state.Map.BossMapPoint
            || state.Map.SecondBossMapPoint == null)
        {
            return;
        }

        // 正常路径 / 其他 hook 已经给过金币（标准 Boss 奖励）→ 不重复给。
        if (__instance.Rewards.OfType<MegaCrit.Sts2.Core.Rewards.GoldReward>().Any())
        {
            return;
        }

        MethodInfo? generate = AccessTools.Method(typeof(MegaCrit.Sts2.Core.Rewards.RewardsSet), "GenerateRewardsFor");
        if (generate?.Invoke(__instance, new object[] { player, room }) is List<MegaCrit.Sts2.Core.Rewards.Reward> rewards)
        {
            __instance.Rewards.AddRange(rewards);
        }
    }
}
