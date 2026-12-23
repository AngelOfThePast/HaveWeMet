using FluentMigrator;

namespace HaveWeMet;

[Migration(20261207120000)]
public class M014_CheckIcon : FluentMigrator.Migration
{
    #region Fields

    private const string CheckIconCode = "61452";

    #endregion

    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql($"""
            UPDATE configs
            SET value = CASE WHEN value = '[]' THEN '[{CheckIconCode}]' ELSE '[{CheckIconCode},' || substr(value, 2) END
            WHERE key = 'Icons' AND value LIKE '[%' AND value NOT LIKE '%{CheckIconCode}%'
            """);
    }

    public override void Down()
    {
    }

    #endregion
}
