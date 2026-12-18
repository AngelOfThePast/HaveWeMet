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

    public Category? GetCategory(int id) =>
        this.Cache.Values.FirstOrDefault(cat => cat.Id == id);

    public Category? GetSyncedCategory(int socialListId) =>
        this.Cache.Values.FirstOrDefault(cat => cat.SocialListId == socialListId);

    public List<Category> GetCategories(bool includeDynamic = true)
    {
        return includeDynamic
                   ? this.Cache.Values.OrderBy(cat => cat.Rank).ToList()
                   : this.Cache.Values.Where(cat => cat.SocialListId == 0).OrderBy(cat => cat.Rank).ToList();
    }

    public Dictionary<int, int> GetCategoryRanks() =>
        this.GetSettingsCategories().ToDictionary(cat => cat.Id, cat => cat.Rank);

    public List<Category> GetSettingsCategories() =>
        this.Cache.Values.Where(cat => cat.HasSettings).OrderBy(cat => cat.Rank).ToList();

    public List<Category> GetPlainCategories() =>
        this.Cache.Values.Where(cat => !cat.HasSettings).OrderBy(cat => cat.Name, StringComparer.OrdinalIgnoreCase).ToList();

    public List<PlayerConfig> GetSettingsConfigs(IEnumerable<int> categoryIds) =>
        categoryIds.Select(this.GetCategoryById)
            .OfType<Category>()
            .Where(cat => cat.HasSettings)
            .OrderBy(cat => cat.Rank)
            .Select(cat => cat.PlayerConfig)
            .ToList();

    public void ReorderSettingsCategories(IReadOnlyList<int> orderedIds)
    {
        var settings = orderedIds.Select(this.GetCategoryById).OfType<Category>().Where(cat => cat.HasSettings);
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
        this.ApplyRanks(settings.Append(category).Concat(this.PlainCategoriesByRank()));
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
        this.ApplyRanks(this.GetSettingsCategories().Append(category).Concat(this.PlainCategoriesByRank().Where(cat => cat.Id != id)));
    }

    private IEnumerable<Category> PlainCategoriesByRank() =>
        this.Cache.Values.Where(cat => !cat.HasSettings).OrderBy(cat => cat.Rank).ToList();

    private void ApplyRanks(IEnumerable<Category> orderedCategories)
    {
        var rank = 1;
        foreach (var category in orderedCategories.ToList())
        {
            category.Rank = rank++;
            this.UpdateCategoryInCacheAndRepository(category);
        }

        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    public PlayerFilter GetCategoryFilters() =>
        this.PlayerCategoryFilter;

    public void CreateCategory(string name, int socialListId = 0)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryService.CreateCategory(): {name}");

        var rank = 1;
        var categories = this.GetCategories();
        if (categories.Count > 0)
        {
            var maxCategory = categories.Aggregate((max, cat) => cat.Id > max.Id || cat.Rank > max.Rank ? cat : max);
            rank += maxCategory.Rank;
        }

        var category = new Category
        {
            Rank = rank,
            Name = name,
            SocialListId = socialListId,
        };

        this.AddCategoryToCacheAndRepository(category);
    }

    public void UpdateCategory(Category category)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryService.UpdateCategory(): {category.Name}");
        this.UpdateCategoryInCacheAndRepository(category);
    }

    public void DeleteCategory(Category category) => Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering CategoryService.DeleteCategory(): {category.Name}");
        var categories = this.GetCategories();

        var filteredCategories = categories.Where(cat => cat.Rank > category.Rank).ToList();
        foreach (var cat in filteredCategories)
        {
            cat.Rank -= 1;
            this.UpdateCategory(cat);
        }

        this.DeleteCategoryFromCacheAndRepository(category);
    });

    public List<string> GetCategoryNames(bool includeBlank = true, bool includeDynamic = true)
    {
        if (includeDynamic)
        {
            return includeBlank ? this.CategoryNamesWithBlank : this.CategoryNames;
        }

        return includeBlank ? this.CategoryNamesExclDynamicWithBlank : this.CategoryNamesExclDynamic;
    }

    public void RefreshCategories()
    {
        Plugin.PluginLog.Verbose("CategoryService.RefreshCategories()");
        this.ReloadCategoryCache();
    }

    public Category? GetCategoryByName(string name) =>
        this.Cache.Values.FirstOrDefault(category => category.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? null;

    public Category? GetCategoryById(int categoryId)
    {
        this.Cache.TryGetValue(categoryId, out var value);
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
        this.CategoryNames = categories.Select(cat => cat.Name).ToList();
        this.CategoryNamesWithBlank = new List<string> { string.Empty }.Concat(this.CategoryNames).ToList();
        this.CategoryNamesExclDynamic = categories.Where(cat => cat.SocialListId == 0).Select(cat => cat.Name).ToList();
        this.CategoryNamesExclDynamicWithBlank = new List<string> { string.Empty }.Concat(this.CategoryNamesExclDynamic).ToList();
    }

    private void BuildCategoryFilters()
    {
        Plugin.PluginLog.Verbose("Entering CategoryService.BuildCategoryFilters()");
        var categoriesByRank = this.GetCategories();
        var totalCategories = categoriesByRank.Count;

        var categoryFilterIds = categoriesByRank.Select(category => category.Id).Prepend(0).ToList();
        var categoryFilterNames = categoriesByRank.Select(category => category.Name).Prepend(AllGroupsLabel).ToList();

        this.PlayerCategoryFilter = new PlayerFilter
        {
            FilterIds = categoryFilterIds,
            FilterNames = categoryFilterNames,
            TotalFilters = totalCategories,
        };
    }

    private void ReloadCategoryCache() => this.ExecuteReloadCache(() =>
    {
        var categories = RepositoryContext.CategoryRepository.GetAllCategories();
        if (categories == null)
        {
            this.Cache = new ConcurrentDictionary<int, Category>();
        }

        var collection = new ConcurrentDictionary<int, Category>(categories!.ToDictionary(cat => cat.Id));

        foreach (var category in collection.Values)
        {
            PopulateDerivedFields(category);
        }

        this.Cache = collection;
        this.BuildCategoryFilters();
        this.BuildCategoryNames();
    });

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
