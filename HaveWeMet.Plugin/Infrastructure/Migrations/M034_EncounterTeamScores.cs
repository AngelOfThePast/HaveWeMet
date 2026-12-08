using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261228120000)]
public class M034_EncounterTeamScores : FluentMigrator.Migration
{
    private const int FirstNewMisc = 5;
    private const int LastNewMisc = 7;

    public override void Up()
    {
        for (var index = FirstNewMisc; index <= LastNewMisc; index++)
            Alter.Table("encounters").AddColumn($"misc_int_{index}").AsInt32().Nullable();
    }

    public override void Down()
    {
    }
}
