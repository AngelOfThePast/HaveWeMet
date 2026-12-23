using System.Collections.Generic;
using Newtonsoft.Json;

namespace HaveWeMet;

public class DutySettingsLayer
{
    #region Properties

    public bool? AddPlayers { get; set; }

    public bool? AddEncounters { get; set; }

    public bool? ShowClears { get; set; }

    public bool? ShowDeaths { get; set; }

    public List<int>? DefaultCategoryIds { get; set; }

    public bool? UseClearSettings { get; set; }

    public List<int>? ClearedCategoryIds { get; set; }

    public List<int>? ClearedTagIds { get; set; }

    public uint? ClearedDutyColorId { get; set; }

    public TagIconChoice? ClearedDutyIcon { get; set; }

    public uint? ClearedPlayerColorId { get; set; }

    public TagIconChoice?[]? ClearedPlayerIcons { get; set; }

    [JsonIgnore] public bool IsEmpty => this.AddPlayers == null && this.AddEncounters == null && this.ShowClears == null && this.ShowDeaths == null && this.DefaultCategoryIds == null && this.HasNoClearSettings;

    [JsonIgnore] private bool HasNoClearSettings => this.HasNoClearIds && this.ClearedDutyColorId == null && this.ClearedDutyIcon == null && this.ClearedPlayerColorId == null && this.ClearedPlayerIcons == null;

    [JsonIgnore] private bool HasNoClearIds => this.UseClearSettings == null && this.ClearedCategoryIds == null && this.ClearedTagIds == null;

    #endregion
}
