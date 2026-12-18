using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261205150000)]
public class M011_GroupSettingsFlag : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("categories")
            .AddColumn("has_settings").AsBoolean().NotNullable().WithDefaultValue(false);

        Execute.Sql("UPDATE categories SET has_settings = 1");
    }

    public override void Down()
    {
        Delete.Column("has_settings").FromTable("categories");
    }

    #endregion
}
