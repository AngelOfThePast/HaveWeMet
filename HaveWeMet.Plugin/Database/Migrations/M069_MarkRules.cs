using FluentMigrator;

namespace HaveWeMet;

[Migration(20270209120000)]
public class M069_MarkRules : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_mark");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_mark_placement");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_color");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_use_color");
    }

    public override void Down()
    {
    }

    #endregion
}
