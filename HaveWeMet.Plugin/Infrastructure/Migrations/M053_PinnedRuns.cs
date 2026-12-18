using FluentMigrator;

namespace HaveWeMet;

[Migration(20270124120000)]
public class M053_PinnedRuns : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Alter.Table("players").AddColumn("pinned_encounter_id").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
