using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using FluentDapperLite.Extension;
using FluentMigrator;
using Newtonsoft.Json;

namespace HaveWeMet;

[Migration(20240721120000)]
public class M005_Cleanup: FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Delete.Table("lodestone_lookups");
    }

    public override void Down()
    {
    }

    #endregion
}
