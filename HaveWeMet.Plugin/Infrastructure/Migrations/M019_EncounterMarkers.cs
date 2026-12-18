using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261212120000)]
public class M019_EncounterMarkers : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("player_encounters").AddColumn("marker_ids").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
