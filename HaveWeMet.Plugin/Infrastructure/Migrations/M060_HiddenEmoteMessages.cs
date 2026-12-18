using FluentMigrator;

namespace HaveWeMet;

[Migration(20270131120000)]
public class M060_HiddenEmoteMessages : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Alter.Table("interactions").AddColumn("is_message_hidden").AsBoolean().NotNullable().WithDefaultValue(false);
    }

    public override void Down()
    {
    }

    #endregion
}
