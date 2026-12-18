using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261205130000)]
public class M009_SocialListDefaultGroups : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Create.Table("social_list_default_groups")
            .WithColumn("social_list_id").AsInt32().NotNullable().ForeignKey("fk_social_list_default_groups_social_lists", "social_lists", "id")
            .WithColumn("category_id").AsInt32().NotNullable().ForeignKey("fk_social_list_default_groups_categories", "categories", "id");

        Create.Index("idx_social_list_default_groups_pair").OnTable("social_list_default_groups")
            .OnColumn("social_list_id").Ascending()
            .OnColumn("category_id").Ascending()
            .WithOptions().Unique();

        Execute.Sql(@"
            INSERT INTO social_list_default_groups (social_list_id, category_id)
            SELECT id, default_category_id FROM social_lists
            WHERE default_category_id IN (SELECT id FROM categories);");

        Execute.Sql("ALTER TABLE social_lists DROP COLUMN default_category_id;");
    }

    public override void Down()
    {
    }

    #endregion
}
