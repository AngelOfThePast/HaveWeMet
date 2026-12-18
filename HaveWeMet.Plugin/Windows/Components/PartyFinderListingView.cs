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
    private static readonly (PartyFinderTag Tag, uint IconId, string Text)[][] ConditionSlots =
    [
        [(PartyFinderTag.UnrestrictedParty, 60641, "Duty Finder Settings: Unrestricted Party")],
        [(PartyFinderTag.MinimumItemLevel, 60642, "Duty Finder Settings: Minimum IL")],
        [(PartyFinderTag.SilenceEcho, 60647, "Duty Finder Settings: Silence Echo")],
        [(PartyFinderTag.GreedOnly, 60645, "Loot Rule: Greed Only"), (PartyFinderTag.Lootmaster, 60646, "Loot Rule: Lootmaster")],
    ];
    private static readonly Vector4 PanelFill = new(0.16f, 0.16f, 0.16f, 0.96f);
    private static readonly Vector4 PanelBorder = new(0.66f, 0.53f, 0.3f, 1f);
    private static readonly Vector4 PanelTopShade = new(0.3f, 0.3f, 0.3f, 0.96f);
    private static readonly Vector4 LeaderColor = new(0.9f, 0.88f, 0.82f, 1f);
    private static readonly Vector4 DutyColor = new(0.55f, 0.8f, 1f, 1f);
    private static readonly Vector4 TagsColor = new(1f, 0.72f, 0.25f, 1f);
    private static readonly Vector4 MessageFill = new(0.2f, 0.2f, 0.2f, 1f);
    private static readonly Vector4 MessageBorder = new(0.42f, 0.42f, 0.42f, 1f);
    private static readonly Vector4 MessageColor = new(0.72f, 0.7f, 0.65f, 1f);
    private static readonly Vector4 ConditionSlotFill = new(0.12f, 0.12f, 0.12f, 1f);
    private static readonly Vector4 ConditionSlotBorder = new(0.3f, 0.3f, 0.3f, 1f);
    private static readonly Vector4 AllowedLanguageColor = new(0.95f, 0.9f, 0.76f, 1f);
    private static readonly Vector4 OtherLanguageColor = new(0.42f, 0.4f, 0.35f, 1f);
    private static readonly Vector4 LanguageShadowColor = new(0.04f, 0.03f, 0.02f, 0.9f);
    private static readonly Vector4 LeaderMarkColor = new(0.9f, 0.76f, 0.45f, 1f);
    private static readonly Vector2 DefaultShadowDirection = Vector2.Normalize(new Vector2(1f, 1f));
    private static readonly Vector4 LeaderMarkGlowColor = new(1f, 0.62f, 0.15f, 1f);

    #endregion

    #region Properties

    private static Layout Box => new(Plugin.Fonts.PartyFinderBox, 1f, false);

    private static Layout Page => new(Plugin.Fonts.PartyFinderPage, PluginFonts.PartyFinderPageSizeMultiplier, true);

    #endregion

    #region Methods

    public static PartyFinderListingView? For(Encounter encounter, Player? leader, string duty_name, bool is_high_end)
    {
        var tags = PartyFinderTags.BracketText(encounter.PartyFinderObjective, encounter.PartyFinderTags);
        var message = string.IsNullOrEmpty(encounter.PartyFinderMessage) ? null : encounter.PartyFinderMessage;
        if (tags == null &&
            message == null)
        {
            return null;
        }

        var iconId = is_high_end ? HighEndDutyIconId : DefaultTagCatalog.ContentFinderCondition(encounter.TerritoryTypeId)?.ContentType.ValueNullable?.Icon ?? 0;
        return new PartyFinderListingView(leader?.Name, duty_name, iconId, tags, message, (PartyFinderTag)(encounter.PartyFinderTags ?? 0));
    }

    public RightPiece Piece()
    {
        return new(0f, Box.Scaled(BoxWidth), 1f, left => this.Draw(left, Box), PushesRowsBelow: true);
    }

    public void DrawPage()
    {
        this.Draw(ImGui.GetCursorPosX(), Page);
    }

    private void Draw(float left, Layout layout)
    {
        var padding = layout.Scaled(Padding);
        var width = layout.Scaled(BoxWidth);
        ImGui.SetCursorPosX(left);
        var start = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.ChannelsSplit(ChannelCount);
        drawList.ChannelsSetCurrent(ContentChannel);
        ImGui.SetCursorPos(ImGui.GetCursorPos() + new Vector2(padding, padding));
        using (ImRaii.Group())
        {
            this.DrawContent(width - (padding * 2f), layout);
        }

        var end = new Vector2(start.X + width, ImGui.GetItemRectMax().Y + padding);
        drawList.ChannelsSetCurrent(PanelChannel);
        drawList.AddRectFilled(start, end, ImGui.GetColorU32(PanelFill), layout.Scaled(OuterRounding));
        DrawTopShade(drawList, start, end, layout);
        drawList.AddRect(start, end, ImGui.GetColorU32(PanelBorder), layout.Scaled(OuterRounding), ImDrawFlags.None, layout.Scaled(OuterBorder));
        drawList.ChannelsMerge();
        ImGui.SetCursorScreenPos(new Vector2(start.X, end.Y));
        ImGui.Dummy(new Vector2(width, 0f));
    }

    private void DrawContent(float inner_width, Layout layout)
    {
        var gap = layout.Scaled(LineGap);
        if (this.LeaderName != null)
        {
            this.DrawLeader(this.LeaderName, inner_width, layout);
            ImGui.Dummy(new Vector2(0f, gap));
        }

        using (layout.Fonts.Text.Push())
        {
            this.DrawDuty(layout);
        }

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
            using (layout.Fonts.Tags.Push())
            {
                this.DrawMessage(inner_width, layout);
            }
        }

        if (layout.ShowsDetails &&
            PartyFinderTags.HasLanguages(this.Flags))
        {
            ImGui.Dummy(new Vector2(0f, gap));
            this.DrawLanguages(ImGui.GetCursorPosX() + inner_width, layout);
        }
    }

    private static void DrawTopShade(ImDrawListPtr draw_list, Vector2 start, Vector2 end, Layout layout)
    {
        var inset = layout.Scaled(OuterBorder);
        var rounding = layout.Scaled(OuterRounding);
        var top = new Vector2(start.X + inset, start.Y + rounding);
        var bottom = new Vector2(end.X - inset, start.Y + ((end.Y - start.Y) * TopShadeShare));
        var shade = ImGui.GetColorU32(PanelTopShade);
        var fill = ImGui.GetColorU32(PanelFill);
        draw_list.AddRectFilled(new Vector2(start.X + inset, start.Y + inset), new Vector2(end.X - inset, top.Y), shade, rounding, ImDrawFlags.RoundCornersTop);
        draw_list.AddRectFilledMultiColor(top, bottom, shade, shade, fill, fill);
    }

    private void DrawLeader(string leader_name, float inner_width, Layout layout)
    {
        var rowLeft = ImGui.GetCursorPosX();
        var top = ImGui.GetCursorPosY();
        float iconSize;
        using (layout.Fonts.Name.Push())
        {
            iconSize = ImGui.GetTextLineHeight();
            Helper.DrawGameIcon(RecruitingIconId, ImGui.GetCursorScreenPos(), iconSize, RecruitingIconCrop);
            ImGui.Dummy(new Vector2(iconSize, iconSize));
            ImGui.SameLine(0f, layout.Scaled(IconGap));
            ImGui.SetCursorPosY(top + TextCentering.TopForCentredCapitals(iconSize));
            ColoredText(leader_name, LeaderColor);
        }

        ImGui.SetCursorPos(new Vector2(rowLeft, Math.Max(ImGui.GetCursorPosY(), top + iconSize)));
    }

    private void DrawLanguages(float right, Layout layout)
    {
        using var font = layout.Fonts.Languages.Push();
        var languages = PartyFinderTags.Languages(this.Flags);
        var gap = layout.Scaled(LanguageGap);
        var width = languages.Sum(l => ImGui.CalcTextSize(l.Letter).X) + (gap * (languages.Length - 1));
        var lineHeight = ImGui.GetTextLineHeight();
        var origin = ImGui.GetCursorScreenPos();
        var position = new Vector2(origin.X + (right - ImGui.GetCursorPosX()) - width, origin.Y);
        var light = LightSource(languages, position, gap);
        foreach (var language in languages)
        {
            var letterSize = ImGui.CalcTextSize(language.Letter);
            DrawShadowedLetter(position, letterSize, language.Letter, language.IsAllowed ? AllowedLanguageColor : OtherLanguageColor, light, layout);
            if (language.IsLeaders)
            {
                MarkLeaderLanguage(position, letterSize, layout);
            }

            position.X += letterSize.X + gap;
        }

        ImGui.Dummy(new Vector2(0f, lineHeight + layout.Scaled(LanguageMarkGap + LanguageMarkHeight + (LanguageGlowLayers * LanguageGlowStep))));
    }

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

    private static void DrawShadowedLetter(Vector2 position, Vector2 letter_size, string letter, Vector4 color, Vector2? light, Layout layout)
    {
        var drawList = ImGui.GetWindowDrawList();
        var center = position + (letter_size / 2f);
        var away = light is { } source &&
                   center != source ? Vector2.Normalize(center - source) : DefaultShadowDirection;
        drawList.AddText(position + (away * layout.Scaled(LanguageShadowOffset)), ImGui.GetColorU32(LanguageShadowColor), letter);
        drawList.AddText(position, ImGui.GetColorU32(color), letter);
    }

    private static void MarkLeaderLanguage(Vector2 letter_position, Vector2 letter_size, Layout layout)
    {
        var drawList = ImGui.GetWindowDrawList();
        var markWidth = letter_size.X * LanguageMarkWidthShare;
        var min = new Vector2(letter_position.X + ((letter_size.X - markWidth) / 2f), letter_position.Y + letter_size.Y + layout.Scaled(LanguageMarkGap));
        var max = min + new Vector2(markWidth, layout.Scaled(LanguageMarkHeight));
        for (var layer = LanguageGlowLayers; layer >= 1; layer--)
        {
            var spread = new Vector2(layout.Scaled(LanguageGlowStep * layer));
            var glow = LeaderMarkGlowColor with { W = LanguageGlowAlpha };
            drawList.AddRectFilled(min - spread, max + spread, ImGui.GetColorU32(glow), spread.X);
        }

        drawList.AddRectFilled(min, max, ImGui.GetColorU32(LeaderMarkColor));
    }

    private void DrawDuty(Layout layout)
    {
        var iconSize = ImGui.GetTextLineHeight() * DutyIconShare;
        var top = ImGui.GetCursorPosY();
        if (this.DutyIconId != 0)
        {
            Helper.DrawGameIcon(this.DutyIconId, ImGui.GetCursorScreenPos(), iconSize);
            ImGui.Dummy(new Vector2(iconSize, iconSize));
            ImGui.SameLine(0f, layout.Scaled(IconGap));
        }

        ImGui.SetCursorPosY(top + TextCentering.TopForCentredCapitals(iconSize));
        ColoredText(this.DutyName, DutyColor);
        ImGui.SetCursorPosY(Math.Max(ImGui.GetCursorPosY(), top + iconSize));
        ImGui.Dummy(Vector2.Zero);
    }

    private void DrawConditionSlots(Layout layout)
    {
        float slotSize;
        using (layout.Fonts.Text.Push())
        {
            slotSize = ImGui.GetTextLineHeight() * ConditionSlotShare;
        }

        var gap = layout.Scaled(ConditionSlotGap);
        var drawList = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        for (var slot = 0; slot < ConditionSlots.Length; slot++)
        {
            var min = start + new Vector2(slot * (slotSize + gap), 0f);
            var max = min + new Vector2(slotSize, slotSize);
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(ConditionSlotFill), layout.Scaled(ConditionSlotRounding));
            drawList.AddRect(min, max, ImGui.GetColorU32(ConditionSlotBorder), layout.Scaled(ConditionSlotRounding));
            if (this.ShownCondition(slot) is not { } condition)
            {
                continue;
            }

            Helper.DrawGameIcon(condition.IconId, min, slotSize);
            if (ImGui.IsWindowHovered() &&
                ImGui.IsMouseHoveringRect(min, max))
            {
                ImGui.SetTooltip(condition.Text);
            }
        }

        ImGui.Dummy(new Vector2((ConditionSlots.Length * (slotSize + gap)) - gap, slotSize));
    }

    private (uint IconId, string Text)? ShownCondition(int slot)
    {
        var flags = this.Flags;
        return ConditionSlots[slot].Where(c => flags.HasFlag(c.Tag))
                                   .Select(c => ((uint IconId, string Text)?)(c.IconId, c.Text))
                                   .FirstOrDefault();
    }

    private void DrawMessage(float inner_width, Layout layout)
    {
        var padding = layout.Scaled(MessagePadding);
        var drawList = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var textLeft = ImGui.GetCursorPosX() + padding;
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPos(new Vector2(textLeft, top + padding));
        WrappedText(this.Message!, MessageColor, inner_width - (padding * 2f));

        var minBottom = start.Y + (padding * 2f) + (ImGui.GetTextLineHeightWithSpacing() * MessageMinLines);
        var end = new Vector2(start.X + inner_width, Math.Max(ImGui.GetItemRectMax().Y + padding, minBottom));
        drawList.ChannelsSetCurrent(MessageChannel);
        drawList.AddRectFilled(start, end, ImGui.GetColorU32(MessageFill), layout.Scaled(MessageRounding));
        drawList.AddRect(start, end, ImGui.GetColorU32(MessageBorder), layout.Scaled(MessageRounding));
        drawList.ChannelsSetCurrent(ContentChannel);
        ImGui.SetCursorScreenPos(new Vector2(start.X, end.Y));
        ImGui.Dummy(new Vector2(inner_width, 0f));
    }

    private static void ColoredText(string text, Vector4 color)
    {
        using var textColor = ImRaii.PushColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(text);
    }

    private static void WrappedText(string text, Vector4 color, float width)
    {
        using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + width);
        ColoredText(text, color);
    }

    #endregion

    #region Nested Classes

    private sealed record Layout(PartyFinderFonts Fonts, float Size, bool ShowsDetails)
    {
        #region Methods

        public float Scaled(float value)
        {
            return value * this.Size * ImGuiHelpers.GlobalScale;
        }

        #endregion
    }

    #endregion
}
