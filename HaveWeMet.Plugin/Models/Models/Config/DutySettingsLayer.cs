using System.Collections.Generic;
using Newtonsoft.Json;

namespace HaveWeMet.Models;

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
        AddPlayers == null && AddEncounters == null && ShowClears == null && ShowDeaths == null && DefaultCategoryIds == null && HasNoClearSettings;

    [JsonIgnore]
    private bool HasNoClearSettings =>
        UseClearSettings == null && ClearedCategoryIds == null && ClearedTagIds == null && ClearedDutyColorId == null
        && ClearedDutyIcon == null && ClearedPlayerColorId == null && ClearedPlayerIcons == null;

    #endregion
}
