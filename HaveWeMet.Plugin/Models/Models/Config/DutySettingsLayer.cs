using System.Collections.Generic;
using Newtonsoft.Json;

namespace HaveWeMet.Models;

public class DutySettingsLayer
{
    public bool? AddPlayers;
    public bool? AddEncounters;
    public bool? ShowClears;
    public bool? ShowDeaths;
    public List<int>? DefaultCategoryIds;

    [JsonIgnore]
    public bool IsEmpty =>
        AddPlayers == null && AddEncounters == null && ShowClears == null && ShowDeaths == null && DefaultCategoryIds == null;
}
