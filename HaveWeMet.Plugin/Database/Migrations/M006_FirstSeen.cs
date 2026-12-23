using FluentMigrator;

namespace HaveWeMet;

[Migration(20240723120000)]
public class M006_FirstSeen: FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("players")
            .AddColumn("first_seen").AsInt64().NotNullable().WithDefaultValue(0);
        this.Execute.Sql(@"
            UPDATE players
            SET first_seen = created
            WHERE seen_count > 0;
        ");
    }

    public override void Down()
    {
    }

    #endregion
}
