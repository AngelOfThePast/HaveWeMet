using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class CategoryRepository : BaseRepository
{
    #region Constructors

    public CategoryRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public IEnumerable<Category>? GetAllCategories()
    {
        Plugin.PluginLog.Verbose("Entering CategoryRepository.GetAllCategories()");
        try
        {
            const string sql = "SELECT * FROM categories";
            var categoryDTOs = this.Connection.Query<CategoryDTO>(sql).ToList();
            return categoryDTOs.Select(d => this.Mapper.Map<Category>(d))
                               .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get all categories.");
            return null;
        }
    }

    public int CreateCategory(Category category)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryRepository.CreateCategory(): {category.Name}");
        try
        {
            var categoryDTO = this.Mapper.Map<CategoryDTO>(category);
            SetCreateTimestamp(categoryDTO);
            const string insertSql = "INSERT INTO categories (name, rank, social_list_id, has_settings, created, updated) VALUES (@name, @rank, @social_list_id, @has_settings, @created, @updated) RETURNING id";

            return this.Connection.ExecuteScalar<int>(insertSql, categoryDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create new category.", category);
            return 0;
        }
    }

    public bool UpdateCategory(Category category)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryRepository.UpdateCategory(): {category.Name}");
        try
        {
            var categoryDTO = this.Mapper.Map<CategoryDTO>(category);
            SetUpdateTimestamp(categoryDTO);
            const string sql = "UPDATE categories SET name = @name, rank = @rank, social_list_id = @social_list_id, has_settings = @has_settings, updated = @updated WHERE id = @id";
            this.Connection.Execute(sql, categoryDTO);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to update category.", category);
            return false;
        }
    }

    public bool DeleteCategory(int category_id)
    {
        Plugin.PluginLog.Verbose($"Entering CategoryRepository.DeleteCategory(): {category_id}");
        try
        {
            const string sql = "DELETE FROM categories WHERE id = @id";
            this.Connection.Execute(sql, new { id = category_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"DeleteCategory: Failed to delete category by id {category_id}.");
            return false;
        }
    }

    public bool SaveCategories(IEnumerable<Category> categories)
    {
        Plugin.PluginLog.Verbose("Entering CategoryRepository.SaveCategories()");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
                    INSERT INTO categories (
                        name,
                        rank,
                        social_list_id,
                        has_settings,
                        created,
                        updated)
                    VALUES (
                        @name,
                        @rank,
                        @social_list_id,
                        @has_settings,
                        @created,
                        @updated)";

            var categoryDTOs = categories.Select(this.Mapper.Map<CategoryDTO>)
                                         .ToList();
            this.Connection.Execute(sql, categoryDTOs, transaction);

            transaction.Commit();

            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to insert categories.");
            transaction.Rollback();
            return false;
        }
    }

    #endregion
}
