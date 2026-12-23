using FluentMigrator;

namespace HaveWeMet;

[Migration(20270115120000)]
public class M048_HuntLabels : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up() => this.Alter.Table("encounters").AddColumn("hunt_label").AsString().Nullable();

    public override void Down()
    {
    }

    #endregion
}
