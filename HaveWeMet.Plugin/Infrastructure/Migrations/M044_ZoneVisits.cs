using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270111120000)]
public class M044_ZoneVisits : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("zone_visit").AsBoolean().NotNullable().WithDefaultValue(false);
        Alter.Table("encounters").AddColumn("ward").AsInt32().Nullable();
        Alter.Table("encounters").AddColumn("world_id").AsInt32().Nullable();
        Alter.Table("player_encounters").AddColumn("x").AsFloat().Nullable();
        Alter.Table("player_encounters").AddColumn("z").AsFloat().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
