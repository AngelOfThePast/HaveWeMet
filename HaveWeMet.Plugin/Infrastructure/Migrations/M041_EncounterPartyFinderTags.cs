using FluentMigrator;

namespace HaveWeMet;

[Migration(20270104120000)]
public class M041_EncounterPartyFinderTags : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("party_finder_tags").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
