using FluentMigrator;

namespace HaveWeMet;

[Migration(20261205130000)]
public class M009_SocialListDefaultGroups : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Create.Table("social_list_default_groups")
            .WithColumn("social_list_id").AsInt32().NotNullable().ForeignKey("fk_social_list_default_groups_social_lists", "social_lists", "id")
            .WithColumn("category_id").AsInt32().NotNullable().ForeignKey("fk_social_list_default_groups_categories", "categories", "id");

        this.Create.Index("idx_social_list_default_groups_pair").OnTable("social_list_default_groups")
            .OnColumn("social_list_id").Ascending()
            .OnColumn("category_id").Ascending()
            .WithOptions().Unique();

        this.Execute.Sql(@"
            INSERT INTO social_list_default_groups (social_list_id, category_id)
            SELECT id, default_category_id FROM social_lists
            WHERE default_category_id IN (SELECT id FROM categories);");

        this.Execute.Sql("ALTER TABLE social_lists DROP COLUMN default_category_id;");
    }

    public override void Down()
    {
    }

    #endregion
}
