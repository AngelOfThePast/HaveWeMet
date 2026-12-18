using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261227120000)]
public class M033_PvpTagColor : FluentMigrator.Migration
{
    #region Fields

    private const int DutyTagType = 2;
    private const int OldDutyColor = 41;
    private const int PvpDutyColor = 539;
    private const string PvpTerritoryIds = "431, 554, 729, 791, 888, 1032, 1033, 1034, 1058, 1059, 1060, 1116, 1117, 1138, 1139, 1273, 1293, 1294, 1313, 1357, 1358";

    #endregion

    #region Methods

    public override void Up()
    {
        Execute.Sql($"UPDATE tags SET color = {PvpDutyColor} WHERE type = {DutyTagType} AND game_id IN ({PvpTerritoryIds}) AND is_default = 1 AND color = {OldDutyColor};");
    }

    public override void Down()
    {
    }

    #endregion
}
