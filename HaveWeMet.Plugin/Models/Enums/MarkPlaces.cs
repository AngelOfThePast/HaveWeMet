using System;

namespace HaveWeMet;

[Flags]
public enum MarkPlaces
{
    None = 0,
    Overworld = 1,
    FieldOps = 2,
    Duties = 4,
    HighEndDuties = 8,
    All = Overworld | FieldOps | Duties | HighEndDuties,
}
