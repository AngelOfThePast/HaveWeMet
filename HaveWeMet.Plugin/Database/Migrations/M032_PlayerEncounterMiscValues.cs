using FluentMigrator;

namespace HaveWeMet;

[Migration(20261226120000)]
public class M032_PlayerEncounterMiscValues : FluentMigrator.Migration
{
    #region Fields

    private const int EncounterMiscCount = 4;
    private const int FirstNewEncounterMisc = 3;
    private const int PlayerEncounterMiscCount = 6;

    #endregion

    #region Up and Down

    public override void Up()
    {
        for (var index = FirstNewEncounterMisc; index <= EncounterMiscCount; index++)
        {
            this.Alter.Table("encounters").AddColumn($"misc_int_{index}").AsInt32().Nullable();
        }

        for (var index = 1; index <= PlayerEncounterMiscCount; index++)
        {
            this.Alter.Table("player_encounters").AddColumn($"misc_int_{index}").AsInt32().Nullable();
        }
    }

    public override void Down()
    {
    }

    #endregion
}
