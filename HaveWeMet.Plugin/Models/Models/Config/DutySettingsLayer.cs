using System.Collections.Generic;
using Newtonsoft.Json;

namespace HaveWeMet.Models;

public class DutySettingsLayer
{
    public bool? AddPlayers;
    public bool? AddEncounters;
    public bool? TrackClears;
    public bool? TrackDeaths;
    public List<int>? DefaultCategoryIds;

    [JsonIgnore]
    public bool IsEmpty =>
        AddPlayers == null && AddEncounters == null && TrackClears == null && TrackDeaths == null && DefaultCategoryIds == null;
}
