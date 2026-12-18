using FluentMigrator;

namespace HaveWeMet;

[Migration(20261218120000)]
public class M024_MergeHighEndSettings : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Execute.Sql("DELETE FROM configs WHERE key = 'HighEndContent';");
    }

    public override void Down()
    {
    }

    #endregion
}
