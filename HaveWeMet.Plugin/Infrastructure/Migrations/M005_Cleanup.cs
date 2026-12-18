using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using FluentDapperLite.Extension;
using FluentMigrator;
using Newtonsoft.Json;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20240721120000)]
public class M005_Cleanup: FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Delete.Table("lodestone_lookups");
    }

    public override void Down()
    {
    }

    #endregion
}
