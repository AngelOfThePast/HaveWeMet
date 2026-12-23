using FluentMigrator;

namespace HaveWeMet;

[Migration(20270128120000)]
public class M057_PasserbySettings : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("UPDATE configs SET value = '2' WHERE key = 'OverworldEncounters' AND value = '3'");
        this.Execute.Sql("UPDATE configs SET value = CASE value WHEN '0' THEN '1' ELSE '2' END WHERE key = 'OverworldProximity'");
        this.Execute.Sql("INSERT OR REPLACE INTO configs (key, value) SELECT 'OverworldAreas', CASE value WHEN '2' THEN '1' ELSE '3' END FROM configs WHERE key = 'OverworldZones'");
        this.Execute.Sql("DELETE FROM configs WHERE key IN ('OverworldZones', 'HideOverworldWarning', 'OverworldSeenMode')");
    }

    public override void Down()
    {
    }

    #endregion
}
