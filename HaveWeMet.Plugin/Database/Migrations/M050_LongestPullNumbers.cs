using FluentMigrator;

namespace HaveWeMet;

[Migration(20270121120000)]
public class M050_LongestPullNumbers : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up() => this.Alter.Table("encounters").AddColumn("longest_pull_number").AsInt32().Nullable();

    public override void Down()
    {
    }

    #endregion
}
