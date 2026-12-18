using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270128120000)]
public class M057_PasserbySettings : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Execute.Sql("UPDATE configs SET value = '2' WHERE key = 'OverworldEncounters' AND value = '3'");
        Execute.Sql("UPDATE configs SET value = CASE value WHEN '0' THEN '1' ELSE '2' END WHERE key = 'OverworldProximity'");
        Execute.Sql("INSERT OR REPLACE INTO configs (key, value) SELECT 'OverworldAreas', CASE value WHEN '2' THEN '1' ELSE '3' END FROM configs WHERE key = 'OverworldZones'");
        Execute.Sql("DELETE FROM configs WHERE key IN ('OverworldZones', 'HideOverworldWarning', 'OverworldSeenMode')");
    }

    public override void Down()
    {
    }

    #endregion
}
