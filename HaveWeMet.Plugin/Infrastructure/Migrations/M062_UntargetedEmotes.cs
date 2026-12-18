using FluentMigrator;

namespace HaveWeMet;

[Migration(20270202120000)]
public class M062_UntargetedEmotes : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Alter.Table("interactions").AddColumn("is_untargeted").AsBoolean().NotNullable().WithDefaultValue(false);
    }

    public override void Down()
    {
    }

    #endregion
}
