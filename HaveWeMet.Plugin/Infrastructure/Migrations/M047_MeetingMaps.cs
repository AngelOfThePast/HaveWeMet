using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270114120000)]
public class M047_MeetingMaps : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("player_encounters").AddColumn("map_id").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
