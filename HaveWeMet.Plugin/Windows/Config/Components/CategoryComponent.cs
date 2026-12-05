using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Enums;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class CategoryComponent : ConfigViewComponent
{
    private string CategoryInput = string.Empty;
    private Tuple<ActionRequest, Category>? CategoryToDelete;
    private const string ManageTabLabel = "Manage";
    private const string SaveLabel = "Save";
    private const string SaveTooltip = "Saving group settings updates every player in this group who uses them. Players with a custom setting that now matches the group go back to using it.";
    private PlayerConfig? WorkingGroupConfig;
    private int WorkingGroupId = -1;
    private bool HasUnsavedGroupChanges;
    private int SelectedCategoryIndex;
    private readonly PillTabs Tabs = new("CategoryTabs");
    private readonly PillTabs OverrideTabs = new("CategoryOverrideTabs");

    public override void Draw()
    {
        var categories = ServiceContext.CategoryService.GetCategories();
        var tabs = new List<PillTab> { new(ManageTabLabel, () => DrawCategoryManagementTab(categories)) };
        if (categories.Count > 0)
            tabs.Add(new PillTab(Language.Settings, () => DrawEditCategoriesTab(categories)));

        Tabs.Draw(tabs);
    }

    private void DrawEditCategoriesTab(IReadOnlyList<Category> categories)
    {
        var categoryNames = categories.Select(category => category.Name).ToList();
        Helper.Combo(Language.SelectCategory, ref SelectedCategoryIndex, categoryNames, 250);
        if (SelectedCategoryIndex >= 0 && SelectedCategoryIndex < categories.Count)
            DrawTabBar(categories[SelectedCategoryIndex]);
    }

    private void DrawTabBar(Category category)
    {
        ImGuiHelpers.ScaledDummy(3f);
        ImGuiHelpers.ScaledIndent(6f);
        if (WorkingGroupId != category.Id)
        {
            WorkingGroupId = category.Id;
            WorkingGroupConfig = null;
            HasUnsavedGroupChanges = false;
        }

        if (WorkingGroupConfig == null || !HasUnsavedGroupChanges)
            WorkingGroupConfig = category.PlayerConfig.Clone();

        WorkingGroupConfig.PlayerConfigType = PlayerConfigType.Category;
        var drawnConfig = PlayerConfigComponent.DrawCategoryConfigTabs(OverrideTabs, WorkingGroupConfig, () => DrawSaveGroupButton(category));
        if (!drawnConfig.IsChanged)
            return;

        drawnConfig.IsChanged = false;
        HasUnsavedGroupChanges = true;
    }

    private void DrawSaveGroupButton(Category category)
    {
        if (Helper.FooterButton(SaveLabel, SaveTooltip, HasUnsavedGroupChanges))
            SaveGroupSettings(category);
    }

    private void SaveGroupSettings(Category category)
    {
        if (WorkingGroupConfig == null)
            return;

        category.PlayerConfig = WorkingGroupConfig.Clone();
        PlayerConfigService.UpdateCategoryConfig(category.Id, category.PlayerConfig);
        PlayerConfigService.PruneRedundantPlayerOverrides();
        ServiceContext.PlayerDataService.RefreshAllPlayers();
        NotifyConfigChanged();
        HasUnsavedGroupChanges = false;
    }

    private void DrawCategoryManagementTab(IEnumerable<Category> categories)
    {
        DrawNewCategoryInput();
        DrawCategories(categories);
    }

    private void DrawCategories(IEnumerable<Category> categories)
    {
        ImGuiHelpers.ScaledDummy(1f);
        foreach (var category in categories)
            DrawCategoryItem(category);
    }

    private void DrawCategoryItem(Category category)
    {
        DrawAndHandleEditInput(category);
        DrawAndHandleDeleteIcon(category);
        DrawAndHandleResetIcon(category);
        DrawAndHandleRankIcons(category);
    }

    private void DrawAndHandleEditInput(Category category)
    {
        var name = category.Name;
        ImGui.SetNextItemWidth(240f * ImGuiHelpers.GlobalScale);
        if (ImGui.InputText($"###EditCategoryInput{category.Id}", ref name, 50))
        {
            category.Name = name;
            ServiceContext.CategoryService.UpdateCategory(category);
            NotifyConfigChanged();
        }
    }

    private void DrawAndHandleDeleteIcon(Category category)
    {
        if (category.IsDynamicCategory())
            return;

        ImGui.SameLine();
        Helper.Confirm(category, FontAwesomeIcon.Trash, Language.ConfirmDelete, ref CategoryToDelete);
        if (CategoryToDelete?.Item1 == ActionRequest.Confirmed)
        {
            ServiceContext.CategoryService.DeleteCategory(CategoryToDelete.Item2);
            CategoryToDelete = null;
            NotifyConfigChanged();
        }
        else if (CategoryToDelete?.Item1 == ActionRequest.None)
        {
            CategoryToDelete = null;
        }
    }

    private void DrawAndHandleResetIcon(Category category)
    {
        if (!category.IsDynamicCategory())
            return;

        ImGui.SameLine();
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            ImGui.TextUnformatted(FontAwesomeIcon.Redo.ToIconString());
        }

        if (ImGui.IsItemClicked())
            SocialListService.ResetCategoryName(category);

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(string.Format(Language.ResetCategoryTooltip, SocialListService.GetCategoryName(category)));
    }

    private void DrawAndHandleRankIcons(Category category)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            DrawAndHandleRankUp(category);
            DrawAndHandleRankDown(category);
        }
    }

    private void DrawAndHandleRankUp(Category category)
    {
        if (!ServiceContext.CategoryService.IsMinRankCategory(category))
        {
            ImGui.SameLine();
            ImGui.TextUnformatted(FontAwesomeIcon.ArrowUp.ToIconString());
            if (ImGui.IsItemClicked())
            {
                ServiceContext.CategoryService.IncreaseCategoryRank(category.Id);
                NotifyConfigChanged();
            }
        }
    }

    private void DrawAndHandleRankDown(Category category)
    {
        if (!ServiceContext.CategoryService.IsMaxRankCategory(category))
        {
            ImGui.SameLine();
            ImGui.TextUnformatted(FontAwesomeIcon.ArrowDown.ToIconString());
            if (ImGui.IsItemClicked())
            {
                ServiceContext.CategoryService.DecreaseCategoryRank(category.Id);
                NotifyConfigChanged();
            }
        }
    }

    private void DrawNewCategoryInput()
    {
        ImGui.SetNextItemWidth(240f * ImGuiHelpers.GlobalScale);
        ImGui.InputTextWithHint("###AddCategoryInput", Language.NewCategoryHint, ref CategoryInput, 20);
        DrawAndHandleAddIcon();
    }

    private void DrawAndHandleAddIcon()
    {
        ImGui.SameLine();
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            ImGui.TextUnformatted(FontAwesomeIcon.Plus.ToIconString());
            if (ImGui.IsItemClicked() && !string.IsNullOrEmpty(CategoryInput))
            {
                ServiceContext.CategoryService.CreateCategory(CategoryInput);
                CategoryInput = string.Empty;
                NotifyConfigChanged();
            }
        }
    }
}
