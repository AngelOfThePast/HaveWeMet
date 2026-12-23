using FluentMigrator;

namespace HaveWeMet;

[Migration(20270208120000)]
public class M068_NameplateMarks : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE players DROP COLUMN last_alert_sent");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_custom_title");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_show_in_overworld");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_show_in_content");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_show_in_high_end_content");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_use_color_if_dead");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN nameplate_title_type");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN alert_name_change");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN alert_world_transfer");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN alert_proximity");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN alert_format_include_category");
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN alert_format_include_custom_title");
        this.Execute.Sql("ALTER TABLE player_config ADD COLUMN nameplate_mark TEXT NOT NULL DEFAULT ''");
        this.Execute.Sql("ALTER TABLE player_config ADD COLUMN nameplate_mark_placement TEXT NOT NULL DEFAULT ''");
    }

    public override void Down()
    {
    }

    #endregion
}
