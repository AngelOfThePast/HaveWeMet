using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261211120000)]
public class M018_YourCharacter : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("your_content_id").AsInt64().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
