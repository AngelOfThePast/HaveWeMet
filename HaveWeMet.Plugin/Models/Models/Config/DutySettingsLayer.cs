using System.Collections.Generic;
using Newtonsoft.Json;

namespace HaveWeMet;

public class DutySettingsLayer
{
    #region Fields

    public bool? AddPlayers;
    public bool? AddEncounters;
    public bool? ShowClears;
    public bool? ShowDeaths;
    public List<int>? DefaultCategoryIds;
    public bool? UseClearSettings;
    public List<int>? ClearedCategoryIds;
    public List<int>? ClearedTagIds;
    public uint? ClearedDutyColorId;
    public TagIconChoice? ClearedDutyIcon;
    public uint? ClearedPlayerColorId;
    public TagIconChoice?[]? ClearedPlayerIcons;

    #endregion

    #region Properties

    [JsonIgnore]
    public bool IsEmpty =>
        this.AddPlayers == null &&
        this.AddEncounters == null &&
        this.ShowClears == null &&
        this.ShowDeaths == null &&
        this.DefaultCategoryIds == null &&
        this.HasNoClearSettings;

    [JsonIgnore]
    private bool HasNoClearSettings =>
        this.UseClearSettings == null &&
        this.ClearedCategoryIds == null &&
        this.ClearedTagIds == null &&
        this.ClearedDutyColorId == null &&
        this.ClearedDutyIcon == null &&
        this.ClearedPlayerColorId == null &&
        this.ClearedPlayerIcons == null;

    #endregion
}
