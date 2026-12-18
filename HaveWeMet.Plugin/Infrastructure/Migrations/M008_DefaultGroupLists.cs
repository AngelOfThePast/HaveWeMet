using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261205120000)]
public class M008_DefaultGroupLists : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Execute.Sql(@"
            UPDATE configs
            SET value = json_set(
                json_remove(value, '$.DefaultCategoryId'),
                '$.DefaultCategoryIds',
                CASE WHEN json_extract(value, '$.DefaultCategoryId') > 0
                     THEN json_array(json_extract(value, '$.DefaultCategoryId'))
                     ELSE json_array()
                END)
            WHERE key IN ('Overworld', 'Content', 'HighEndContent')
              AND json_valid(value)
              AND json_type(value, '$.DefaultCategoryId') IS NOT NULL;");
    }

    public override void Down()
    {
    }

    #endregion
}
