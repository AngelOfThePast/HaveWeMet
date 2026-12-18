using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261225120000)]
public class M031_ForkedTowerIcon : FluentMigrator.Migration
{
    #region Fields

    private const int CriticalEngagementTagType = 4;
    private const string ForkedTowerIds = "48, 64, 65";
    private const int RaidEventIcon = 63912;
    private const int OccultCrescentIcon = 61851;

    #endregion

    #region Methods

    public override void Up()
    {
        Execute.Sql($"UPDATE tags SET icon_id = {OccultCrescentIcon} WHERE type = {CriticalEngagementTagType} AND game_id IN ({ForkedTowerIds}) AND is_default = 1 AND icon_id = {RaidEventIcon};");
    }

    public override void Down()
    {
    }

    #endregion
}
