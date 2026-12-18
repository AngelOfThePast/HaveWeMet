using FluentMigrator;

namespace HaveWeMet;

[Migration(20261205150000)]
public class M011_GroupSettingsFlag : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Alter.Table("categories")
            .AddColumn("has_settings").AsBoolean().NotNullable().WithDefaultValue(false);

        this.Execute.Sql("UPDATE categories SET has_settings = 1");
    }

    public override void Down()
    {
        this.Delete.Column("has_settings").FromTable("categories");
    }

    #endregion
}
