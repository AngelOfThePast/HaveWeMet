using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class CategoryService : CacheService<Category>
{
    #region Fields

    private const string AllGroupsLabel = "All groups";
    private PlayerFilter PlayerCategoryFilter = new();
    private List<string> CategoryNames = [];
    private List<string> CategoryNamesWithBlank = [string.Empty];
    private List<string> CategoryNamesExclDynamic = [string.Empty];
    private List<string> CategoryNamesExclDynamicWithBlank  = [string.Empty];

    #endregion

    #region Constructors

    public CategoryService()
    {
        this.ReloadCategoryCache();
    }

    #endregion

    #region Methods

    public Category? GetCategory(int id)
    {
        return this.Cache.Values.FirstOrDefault(c => c.Id == id);
    }

    public Category? GetSyncedCategory(int social_list_id)
    {
        return this.Cache.Values.FirstOrDefault(c => c.SocialListId == social_list_id);
    }

    public List<Category> GetCategories(bool include_dynamic = true)
    {
        return include_dynamic
                   ? this.Cache.Values.OrderBy(c => c.Rank)
                                      .ToList()
                   : this.Cache.Values.Where(c => c.SocialListId == 0)
                                      .OrderBy(c => c.Rank)
                                      .ToList();
    }

    public Dictionary<int, int> GetCategoryRanks()
    {
        return this.GetSettingsCategories().ToDictionary(c => c.Id, c => c.Rank);
    }

    public List<Category> GetSettingsCategories()
    {
        return this.Cache.Values.Where(c => c.HasSettings)
                                .OrderBy(c => c.Rank)
                                .ToList();
    }

    public List<Category> GetPlainCategories()
    {
        return this.Cache.Values.Where(c => !c.HasSettings)
                                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                                .ToList();
    }

    public List<PlayerConfig> GetSettingsConfigs(IEnumerable<int> category_ids)
    {
        return category_ids.Select(this.GetCategoryById)
                           .OfType<Category>()
                           .Where(c => c.HasSettings)
                           .OrderBy(c => c.Rank)
                           .Select(c => c.PlayerConfig)
                           .ToList();
    }

    public void ReorderSettingsCategories(IReadOnlyList<int> ordered_ids)
    {
        var settings = ordered_ids.Select(this.GetCategoryById)
                                  .OfType<Category>()
                                  .Where(c => c.HasSettings);
        this.ApplyRanks(settings.Concat(this.PlainCategoriesByRank()));
    }

    public void MoveCategoryToSettings(int id)
    {
        var category = this.GetCategoryById(id);
        if (category is not { HasSettings: false })
        {
            return;
        }

        var settings = this.GetSettingsCategories();
        category.HasSettings = true;
        this.ApplyRanks(settings.Append(category)
                                .Concat(this.PlainCategoriesByRank()));
    }

    public void RemoveCategorySettings(int id)
    {
        var category = this.GetCategoryById(id);
        if (category is not { HasSettings: true })
        {
            return;
        }

        PlayerConfigService.DeletePlayerConfigByCategoryId(id);
        category.PlayerConfig = new PlayerConfig(PlayerConfigType.Category);
        category.HasSettings = false;
        this.ApplyRanks(this.GetSettingsCategories().Append(category)
                                                    .Concat(this.PlainCategoriesByRank().Where(c => c.Id != id)));
    }

    private IEnumerable<Category> PlainCategoriesByRank()
    {
        return this.Cache.Values.Where(c => !c.HasSettings)
                                .OrderBy(c => c.Rank)
                                .ToList();
    }

    private void ApplyRanks(IEnumerable<Category> ordered_categories)
    {
        var rank = 1;
        foreach (var category in ordered_categories.ToList())
        {
            category.Rank = rank++;
            this.UpdateCategoryInCacheAndRepository(category);
        }

        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    public PlayerFilter GetCategoryFilters()
    {
        return this.PlayerCategoryFilter;
    }

    public void CreateCategory(string name, int social_list_id = 0)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryService.CreateCategory(): {name}");

        var rank = 1;
        var categories = this.GetCategories();
        if (categories.Count > 0)
        {
            var maxCategory = categories.Aggregate((m, c) => c.Id > m.Id ||
                                                             c.Rank > m.Rank ? c : m);
            rank += maxCategory.Rank;
        }

        var category = new Category
        {
            Rank = rank,
            Name = name,
            SocialListId = social_list_id,
        };

        this.AddCategoryToCacheAndRepository(category);
    }

    public void UpdateCategory(Category category)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryService.UpdateCategory(): {category.Name}");
        this.UpdateCategoryInCacheAndRepository(category);
    }

    public void DeleteCategory(Category category)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering CategoryService.DeleteCategory(): {category.Name}");
        var categories = this.GetCategories();

        var filteredCategories = categories.Where(c => c.Rank > category.Rank)
                                           .ToList();
        foreach (var cat in filteredCategories)
        {
            cat.Rank -= 1;
            this.UpdateCategory(cat);
        }

        this.DeleteCategoryFromCacheAndRepository(category);
    });
    }

    public List<string> GetCategoryNames(bool include_blank = true, bool include_dynamic = true)
    {
        if (include_dynamic)
        {
            return include_blank ? this.CategoryNamesWithBlank : this.CategoryNames;
        }

        return include_blank ? this.CategoryNamesExclDynamicWithBlank : this.CategoryNamesExclDynamic;
    }

    public void RefreshCategories()
    {
        Plugin.PluginLog.Verbose("CategoryService.RefreshCategories()");
        this.ReloadCategoryCache();
    }

    public Category? GetCategoryByName(string name)
    {
        return this.Cache.Values.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? null;
    }

    public Category? GetCategoryById(int category_id)
    {
        this.Cache.TryGetValue(category_id, out var value);
        return value;
    }

    private static void PopulateDerivedFields(Category category)
    {
        if (category.Id == 0)
        {
            category.PlayerConfig = new PlayerConfig(PlayerConfigType.Category);
            return;
        }

        category.PlayerConfig = RepositoryContext.PlayerConfigRepository.GetPlayerConfigByCategoryId(category.Id) ?? new PlayerConfig(PlayerConfigType.Category);
    }

    private void BuildCategoryNames()
    {
        Plugin.PluginLog.Verbose("Entering CategoryService.BuildCategoryNames()");
        var categories = this.GetCategories();
        this.CategoryNames = categories.Select(c => c.Name)
                                       .ToList();
        this.CategoryNamesWithBlank = new List<string> { string.Empty }.Concat(this.CategoryNames)
                                                                       .ToList();
        this.CategoryNamesExclDynamic = categories.Where(c => c.SocialListId == 0)
                                                  .Select(c => c.Name)
                                                  .ToList();
        this.CategoryNamesExclDynamicWithBlank = new List<string> { string.Empty }.Concat(this.CategoryNamesExclDynamic)
                                                                                  .ToList();
    }

    private void BuildCategoryFilters()
    {
        Plugin.PluginLog.Verbose("Entering CategoryService.BuildCategoryFilters()");
        var categoriesByRank = this.GetCategories();
        var totalCategories = categoriesByRank.Count;

        var categoryFilterIds = categoriesByRank.Select(c => c.Id)
                                                .Prepend(0)
                                                .ToList();
        var categoryFilterNames = categoriesByRank.Select(c => c.Name)
                                                  .Prepend(AllGroupsLabel)
                                                  .ToList();

        this.PlayerCategoryFilter = new PlayerFilter
        {
            FilterIds = categoryFilterIds,
            FilterNames = categoryFilterNames,
            TotalFilters = totalCategories,
        };
    }

    private void ReloadCategoryCache()
    {
        this.ExecuteReloadCache(() =>
    {
        var categories = RepositoryContext.CategoryRepository.GetAllCategories();
        if (categories == null)
        {
            this.Cache = new ConcurrentDictionary<int, Category>();
        }

        var collection = new ConcurrentDictionary<int, Category>(categories!.ToDictionary(c => c.Id));

        foreach (var category in collection.Values)
        {
            PopulateDerivedFields(category);
        }

        this.Cache = collection;
        this.BuildCategoryFilters();
        this.BuildCategoryNames();
    });
    }

    private void UpdateCategoryInCacheAndRepository(Category category)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryService.UpdateCategoryInCacheAndRepository(): {category.Name}");

        if (this.Cache.TryGetValue(category.Id, out var existingValue))
        {
            this.Cache.TryUpdate(category.Id, category, existingValue);
        }

        RepositoryContext.CategoryRepository.UpdateCategory(category);
        this.BuildCategoryFilters();
        this.BuildCategoryNames();
        var players = ServiceContext.PlayerCacheService.GetCategoryPlayers(category.Id);
        foreach (var player in players)
        {
            ServiceContext.PlayerCacheService.PopulateDerivedFields(player);
        }
    }

    private void AddCategoryToCacheAndRepository(Category category)
    {
        category.Id = RepositoryContext.CategoryRepository.CreateCategory(category);
        category.PlayerConfig = new PlayerConfig(PlayerConfigType.Category);
        PopulateDerivedFields(category);
        this.Cache.TryAdd(category.Id, category);
        this.BuildCategoryFilters();
        this.BuildCategoryNames();
        ServiceContext.PlayerCacheService.AddCategory(category.Id);
        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        // ServiceContext.PlayerCacheService.LoadPlayers(); // disable for now due to lock contention
    }

    private void DeleteCategoryFromCacheAndRepository(Category category)
    {
        PlayerCategoryService.DeletePlayerCategoryByCategoryId(category.Id);
        PlayerConfigService.DeletePlayerConfigByCategoryId(category.Id);
        RepositoryContext.SocialListRepository.RemoveDefaultCategory(category.Id);
        RepositoryContext.CategoryRepository.DeleteCategory(category.Id);
        var config = ServiceContext.ConfigService.GetConfig();
        config.ClearCategoryIds(category.Id);
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(config);
        this.Cache.TryRemove(category.Id, out _);
        ServiceContext.CategoryService.RefreshCategories();
        ServiceContext.PlayerDataService.ClearCategoryFromPlayers(category.Id);
        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    #endregion
}
