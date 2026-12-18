using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270101120000)]
public class M038_PlayerEncounterTiers : FluentMigrator.Migration
{
    #region Fields

    private const int FirstNewMisc = 9;
    private const int LastNewMisc = 10;

    #endregion

    #region Methods

    public override void Up()
    {
        for (var index = FirstNewMisc; index <= LastNewMisc; index++)
        {
            Alter.Table("player_encounters").AddColumn($"misc_int_{index}").AsInt32().Nullable();
        }
    }

    public override void Down()
    {
    }

    #endregion
}
