using FluentMigrator;

namespace HaveWeMet;

[Migration(20261206180000)]
public class M013_ListIcons : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE player_config RENAME COLUMN player_list_icon TO player_list_icons");
        this.Execute.Sql("UPDATE player_config SET player_list_icons = ''");
    }

    public override void Down()
    {
        this.Execute.Sql("ALTER TABLE player_config RENAME COLUMN player_list_icons TO player_list_icon");
    }

    #endregion
}
