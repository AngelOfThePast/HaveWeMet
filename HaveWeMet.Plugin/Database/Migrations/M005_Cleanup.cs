using FluentMigrator;

namespace HaveWeMet;

[Migration(20240721120000)]
public class M005_Cleanup: FluentMigrator.Migration
{
    #region Up and Down

    public override void Up() => this.Delete.Table("lodestone_lookups");

    public override void Down()
    {
    }

    #endregion
}
