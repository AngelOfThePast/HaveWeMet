using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270121120000)]
public class M050_LongestPullNumbers : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("longest_pull_number").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
