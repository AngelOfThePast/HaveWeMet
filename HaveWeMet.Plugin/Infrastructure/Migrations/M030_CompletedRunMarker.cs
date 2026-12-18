using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261224120000)]
public class M030_CompletedRunMarker : FluentMigrator.Migration
{
    #region Fields

    private const int MarkerTagType = 3;
    private const int RunClearedMarker = 5;

    #endregion

    #region Methods

    public override void Up()
    {
        Execute.Sql($"UPDATE tags SET name = 'Completed' WHERE type = {MarkerTagType} AND game_id = {RunClearedMarker} AND is_default = 1 AND name = 'Cleared';");
    }

    public override void Down()
    {
    }

    #endregion
}
