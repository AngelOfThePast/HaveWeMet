using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public sealed record PartyFinderListingView(string? LeaderName, string DutyName, uint DutyIconId, string? Tags, string? Message, PartyFinderTag Flags)
{
    #region Fields

    private const float BoxWidth = 690f;
    private const float Padding = 12f;
    private const float LineGap = 8f;
    private const float DutyIconShare = 1.6f;
    private const uint HighEndDutyIconId = 61832;
    private const float IconGap = 6f;
    private const float OuterRounding = 8f;
    private const float OuterBorder = 2f;
    private const float MessageRounding = 4f;
    private const float MessagePadding = 6f;
    private const int MessageMinLines = 2;
    public const uint RecruitingIconId = 61536;
    private const float TopShadeShare = 0.075f;
    private const float RecruitingIconCrop = 0.11f;
    private const int ChannelCount = 3;
    private const int PanelChannel = 0;
    private const int MessageChannel = 1;
    private const int ContentChannel = 2;
    private const float ConditionSlotShare = 1.15f;
    private const float ConditionSlotGap = 4f;
    private const float ConditionSlotRounding = 3f;
    private const float LanguageGap = 2f;
    private const float LanguageMarkWidthShare = 0.7f;
    private const float LanguageMarkHeight = 2.5f;
    private const float LanguageMarkGap = 2f;
    private const float LanguageShadowOffset = 1.2f;
    private const int LanguageGlowLayers = 2;
    private const float LanguageGlowStep = 1.5f;
    private const float LanguageGlowAlpha = 0.1f;

    #endregion

    #region Properties

    private static Vector4 PanelFill { get; } = new(0.16f, 0.16f, 0.16f, 0.96f);
    private static Vector4 PanelBorder { get; } = new(0.66f, 0.53f, 0.3f, 1f);
    private static Vector4 PanelTopShade { get; } = new(0.3f, 0.3f, 0.3f, 0.96f);
    private static Vector4 LeaderColor { get; } = new(0.9f, 0.88f, 0.82f, 1f);
    private static Vector4 DutyColor { get; } = new(0.55f, 0.8f, 1f, 1f);
    private static Vector4 TagsColor { get; } = new(1f, 0.72f, 0.25f, 1f);
    private static Vector4 MessageFill { get; } = new(0.2f, 0.2f, 0.2f, 1f);
    private static Vector4 MessageBorder { get; } = new(0.42f, 0.42f, 0.42f, 1f);
    private static Vector4 MessageColor { get; } = new(0.72f, 0.7f, 0.65f, 1f);
    private static Vector4 ConditionSlotFill { get; } = new(0.12f, 0.12f, 0.12f, 1f);
    private static Vector4 ConditionSlotBorder { get; } = new(0.3f, 0.3f, 0.3f, 1f);
    private static Vector4 AllowedLanguageColor { get; } = new(0.95f, 0.9f, 0.76f, 1f);
    private static Vector4 OtherLanguageColor { get; } = new(0.42f, 0.4f, 0.35f, 1f);
    private static Vector4 LanguageShadowColor { get; } = new(0.04f, 0.03f, 0.02f, 0.9f);
    private static Vector4 LeaderMarkColor { get; } = new(0.9f, 0.76f, 0.45f, 1f);
    private static Vector2 DefaultShadowDirection { get; } = Vector2.Normalize(new Vector2(1f, 1f));
    private static Vector4 LeaderMarkGlowColor { get; } = new(1f, 0.62f, 0.15f, 1f);

    private static (PartyFinderTag Tag, uint IconId, string Text)[][] ConditionSlots =>
    [
        [(PartyFinderTag.UnrestrictedParty, 60641, Language.PartyFinderUnrestricted)],
        [(PartyFinderTag.MinimumItemLevel, 60642, Language.PartyFinderMinimumItemLevel)],
        [(PartyFinderTag.SilenceEcho, 60647, Language.PartyFinderSilenceEcho)],
        [(PartyFinderTag.GreedOnly, 60645, Language.PartyFinderGreedOnly), (PartyFinderTag.Lootmaster, 60646, Language.PartyFinderLootmaster)],
    ];

    private static ListingLayout Box => new(Plugin.Fonts.PartyFinderBox, 1f, false);

    private static ListingLayout Page => new(Plugin.Fonts.PartyFinderPage, PluginFonts.PartyFinderPageSizeMultiplier, true);

    #endregion

    #region Drawing

    public RightPiece Piece()
    {
        return new(0f, Scaled(Box, BoxWidth), 1f, left => this.Draw(left, Box), PushesRowsBelow: true);
    }

    public void DrawPage() => this.Draw(ImGui.GetCursorPosX(), Page);

    private void Draw(float left, ListingLayout layout)
    {
        var padding = Scaled(layout, Padding);
        var boxWidth = Scaled(layout, BoxWidth);
        ImGui.SetCursorPosX(left);
        var start = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.ChannelsSplit(ChannelCount);
        drawList.ChannelsSetCurrent(ContentChannel);
        ImGui.SetCursorPos(ImGui.GetCursorPos() + new Vector2(padding, padding));
        using (ImRaii.Group())
        {
            this.DrawContent(boxWidth - (padding * 2f), layout);
        }

        var end = new Vector2(start.X + boxWidth, ImGui.GetItemRectMax().Y + padding);
        drawList.ChannelsSetCurrent(PanelChannel);
        DrawPanel(drawList, start, end, layout);
        drawList.ChannelsMerge();
        ImGui.SetCursorScreenPos(new Vector2(start.X, end.Y));
        ImGui.Dummy(new Vector2(boxWidth, 0f));
    }

    private static void DrawPanel(ImDrawListPtr draw_list, Vector2 start, Vector2 end, ListingLayout layout)
    {
        var inset = Scaled(layout, OuterBorder);
        var rounding = Scaled(layout, OuterRounding);
        var top = new Vector2(start.X + inset, start.Y + rounding);
        var bottom = new Vector2(end.X - inset, start.Y + ((end.Y - start.Y) * TopShadeShare));
        var shade = ImGui.GetColorU32(PanelTopShade);
        var fill = ImGui.GetColorU32(PanelFill);
        draw_list.AddRectFilled(start, end, fill, rounding);
        draw_list.AddRectFilled(new Vector2(start.X + inset, start.Y + inset), new Vector2(end.X - inset, top.Y), shade, rounding, ImDrawFlags.RoundCornersTop);
        draw_list.AddRectFilledMultiColor(top, bottom, shade, shade, fill, fill);
        draw_list.AddRect(start, end, ImGui.GetColorU32(PanelBorder), rounding, ImDrawFlags.None, inset);
    }

    private void DrawContent(float inner_width, ListingLayout layout)
    {
        var gap = Scaled(layout, LineGap);
        if (this.LeaderName != null)
        {
            DrawLeader(this.LeaderName, layout);
            ImGui.Dummy(new Vector2(0f, gap));
        }

        this.DrawDuty(layout);
        if (layout.ShowsDetails)
        {
            this.DrawConditionSlots(layout);
        }

        if (this.Tags != null)
        {
            using (layout.Fonts.Tags.Push())
            {
                WrappedText(this.Tags, TagsColor, inner_width);
            }
        }

        if (this.Message != null)
        {
            ImGui.Dummy(new Vector2(0f, gap));
            DrawMessage(this.Message, inner_width, layout);
        }

        if (layout.ShowsDetails && PartyFinderTags.HasLanguages(this.Flags))
        {
            ImGui.Dummy(new Vector2(0f, gap));
            this.DrawLanguages(ImGui.GetCursorPosX() + inner_width, layout);
        }
    }

    private static void DrawLeader(string leader_name, ListingLayout layout)
    {
        using var font = layout.Fonts.Name.Push();
        var start = ImGui.GetCursorPos();
        var iconSize = ImGui.GetTextLineHeight();
        GameIcon.Draw(RecruitingIconId, ImGui.GetCursorScreenPos(), iconSize, RecruitingIconCrop);
        ImGui.Dummy(new Vector2(iconSize, iconSize));
        ImGui.SameLine(0f, Scaled(layout, IconGap));
        ImGui.SetCursorPosY(start.Y + TextCentering.TopForCentredCapitals(iconSize));
        ColoredText(leader_name, LeaderColor);
        ImGui.SetCursorPos(new Vector2(start.X, Math.Max(ImGui.GetCursorPosY(), start.Y + iconSize)));
    }

    private void DrawDuty(ListingLayout layout)
    {
        using var font = layout.Fonts.Text.Push();
        var iconSize = ImGui.GetTextLineHeight() * DutyIconShare;
        var top = ImGui.GetCursorPosY();
        if (this.DutyIconId != 0)
        {
            GameIcon.Draw(this.DutyIconId, ImGui.GetCursorScreenPos(), iconSize);
            ImGui.Dummy(new Vector2(iconSize, iconSize));
            ImGui.SameLine(0f, Scaled(layout, IconGap));
        }

        ImGui.SetCursorPosY(top + TextCentering.TopForCentredCapitals(iconSize));
        ColoredText(this.DutyName, DutyColor);
        ImGui.SetCursorPosY(Math.Max(ImGui.GetCursorPosY(), top + iconSize));
        ImGui.Dummy(Vector2.Zero);
    }

    private void DrawConditionSlots(ListingLayout layout)
    {
        var conditionSlots = ConditionSlots;
        float slotSize;
        using (layout.Fonts.Text.Push())
        {
            slotSize = ImGui.GetTextLineHeight() * ConditionSlotShare;
        }

        var gap = Scaled(layout, ConditionSlotGap);
        var drawList = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        for (var slot = 0; slot < conditionSlots.Length; slot++)
        {
            var min = start + new Vector2(slot * (slotSize + gap), 0f);
            var max = min + new Vector2(slotSize, slotSize);
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(ConditionSlotFill), Scaled(layout, ConditionSlotRounding));
            drawList.AddRect(min, max, ImGui.GetColorU32(ConditionSlotBorder), Scaled(layout, ConditionSlotRounding));
            var condition = conditionSlots[slot].FirstOrDefault(c => this.Flags.HasFlag(c.Tag));
            if (condition.IconId != 0)
            {
                GameIcon.Draw(condition.IconId, min, slotSize);
                if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, max))
                {
                    ImGui.SetTooltip(condition.Text);
                }
            }
        }

        ImGui.Dummy(new Vector2((conditionSlots.Length * (slotSize + gap)) - gap, slotSize));
    }

    private static void DrawMessage(string message, float inner_width, ListingLayout layout)
    {
        using var font = layout.Fonts.Tags.Push();
        var padding = Scaled(layout, MessagePadding);
        var drawList = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        ImGui.SetCursorPos(ImGui.GetCursorPos() + new Vector2(padding, padding));
        WrappedText(message, MessageColor, inner_width - (padding * 2f));

        var minBottom = start.Y + (padding * 2f) + (ImGui.GetTextLineHeightWithSpacing() * MessageMinLines);
        var end = new Vector2(start.X + inner_width, Math.Max(ImGui.GetItemRectMax().Y + padding, minBottom));
        drawList.ChannelsSetCurrent(MessageChannel);
        drawList.AddRectFilled(start, end, ImGui.GetColorU32(MessageFill), Scaled(layout, MessageRounding));
        drawList.AddRect(start, end, ImGui.GetColorU32(MessageBorder), Scaled(layout, MessageRounding));
        drawList.ChannelsSetCurrent(ContentChannel);
        ImGui.SetCursorScreenPos(new Vector2(start.X, end.Y));
        ImGui.Dummy(new Vector2(inner_width, 0f));
    }

    private static void WrappedText(string text, Vector4 color, float wrap_width)
    {
        using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + wrap_width);
        ColoredText(text, color);
    }

    private static void ColoredText(string text, Vector4 color)
    {
        using var textColor = ImRaii.PushColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(text);
    }

    private void DrawLanguages(float right, ListingLayout layout)
    {
        using var font = layout.Fonts.Languages.Push();
        var languages = PartyFinderTags.Languages(this.Flags);
        var gap = Scaled(layout, LanguageGap);
        var languagesWidth = languages.Sum(l => ImGui.CalcTextSize(l.Letter).X) + (gap * (languages.Length - 1));
        var lineHeight = ImGui.GetTextLineHeight();
        var origin = ImGui.GetCursorScreenPos();
        var position = new Vector2(origin.X + (right - ImGui.GetCursorPosX()) - languagesWidth, origin.Y);
        var drawList = ImGui.GetWindowDrawList();
        var light = LightSource(languages, position, gap);
        foreach (var language in languages)
        {
            var letterSize = ImGui.CalcTextSize(language.Letter);
            var center = position + (letterSize / 2f);
            var isLit = light != null && center != light.Value;
            var shadowDirection = isLit ? Vector2.Normalize(center - light!.Value) : DefaultShadowDirection;
            drawList.AddText(position + (shadowDirection * Scaled(layout, LanguageShadowOffset)), ImGui.GetColorU32(LanguageShadowColor), language.Letter);
            drawList.AddText(position, ImGui.GetColorU32(language.IsAllowed ? AllowedLanguageColor : OtherLanguageColor), language.Letter);
            if (language.IsLeaders)
            {
                MarkLeaderLanguage(position, letterSize, layout);
            }

            position.X += letterSize.X + gap;
        }

        ImGui.Dummy(new Vector2(0f, lineHeight + Scaled(layout, LanguageMarkGap + LanguageMarkHeight + (LanguageGlowLayers * LanguageGlowStep))));
    }

    private static void MarkLeaderLanguage(Vector2 letter_position, Vector2 letter_size, ListingLayout layout)
    {
        var drawList = ImGui.GetWindowDrawList();
        var markWidth = letter_size.X * LanguageMarkWidthShare;
        var min = new Vector2(letter_position.X + ((letter_size.X - markWidth) / 2f), letter_position.Y + letter_size.Y + Scaled(layout, LanguageMarkGap));
        var max = min + new Vector2(markWidth, Scaled(layout, LanguageMarkHeight));
        for (var layer = LanguageGlowLayers; layer >= 1; layer--)
        {
            var spread = new Vector2(Scaled(layout, LanguageGlowStep * layer));
            var glow = LeaderMarkGlowColor with { W = LanguageGlowAlpha };
            drawList.AddRectFilled(min - spread, max + spread, ImGui.GetColorU32(glow), spread.X);
        }

        drawList.AddRectFilled(min, max, ImGui.GetColorU32(LeaderMarkColor));
    }

    #endregion

    #region Layout

    private static Vector2? LightSource(PartyFinderLanguage[] languages, Vector2 start, float gap)
    {
        var x = start.X;
        foreach (var language in languages)
        {
            var letterSize = ImGui.CalcTextSize(language.Letter);
            if (language.IsLeaders)
            {
                return new Vector2(x + (letterSize.X / 2f), start.Y + letterSize.Y);
            }

            x += letterSize.X + gap;
        }

        return null;
    }

    private static float Scaled(ListingLayout layout, float unscaled_length)
    {
        return unscaled_length * layout.Size * ImGuiHelpers.GlobalScale;
    }

    #endregion

    #region Loading

    public static PartyFinderListingView? For(Encounter encounter, Player? leader, string duty_name, bool is_high_end)
    {
        var tags = PartyFinderTags.BracketText(encounter.PartyFinderObjective, encounter.PartyFinderTags);
        var message = string.IsNullOrEmpty(encounter.PartyFinderMessage) ? null : encounter.PartyFinderMessage;
        if (tags == null && message == null)
        {
            return null;
        }

        var iconId = is_high_end ? HighEndDutyIconId : DefaultTagCatalog.DutyFinderEntry(encounter.TerritoryTypeId)?.ContentType.ValueNullable?.Icon ?? 0;
        return new PartyFinderListingView(leader?.Name, duty_name, iconId, tags, message, (PartyFinderTag)(encounter.PartyFinderTags ?? 0));
    }

    #endregion

    #region Nested Classes

    private sealed record ListingLayout(PartyFinderFonts Fonts, float Size, bool ShowsDetails);

    #endregion
}
