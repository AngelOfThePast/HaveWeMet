using FluentMigrator;

namespace HaveWeMet;

[Migration(20270111120000)]
public class M044_ZoneVisits : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("zone_visit").AsBoolean().NotNullable().WithDefaultValue(false);
        this.Alter.Table("encounters").AddColumn("ward").AsInt32().Nullable();
        this.Alter.Table("encounters").AddColumn("world_id").AsInt32().Nullable();
        this.Alter.Table("player_encounters").AddColumn("x").AsFloat().Nullable();
        this.Alter.Table("player_encounters").AddColumn("z").AsFloat().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
