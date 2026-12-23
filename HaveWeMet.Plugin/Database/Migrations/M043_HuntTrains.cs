using FluentMigrator;

namespace HaveWeMet;

[Migration(20270110120000)]
public class M043_HuntTrains : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("hunt_train").AsBoolean().NotNullable().WithDefaultValue(false);

        this.Create.Table("hunt_train_marks")
            .WithColumn("id").AsInt32().PrimaryKey().Identity()
            .WithColumn("encounter_id").AsInt32().NotNullable().ForeignKey("fk_hunt_train_marks_encounters", "encounters", "id")
            .WithColumn("mark_id").AsInt32().NotNullable()
            .WithColumn("territory_type_id").AsInt32().NotNullable()
            .WithColumn("x").AsFloat().NotNullable()
            .WithColumn("z").AsFloat().NotNullable()
            .WithColumn("started").AsInt64().NotNullable()
            .WithColumn("ended").AsInt64().NotNullable();

        this.Create.Index("idx_hunt_train_marks_encounter_id").OnTable("hunt_train_marks").OnColumn("encounter_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
