using FluentMigrator;

namespace HaveWeMet;

[Migration(20270120120000)]
public class M049_LongestPulls : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("longest_pull_ms").AsInt64().Nullable();
        this.Alter.Table("encounters").AddColumn("longest_pull_boss").AsInt64().Nullable();
        this.Alter.Table("encounters").AddColumn("longest_pull_hp").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
