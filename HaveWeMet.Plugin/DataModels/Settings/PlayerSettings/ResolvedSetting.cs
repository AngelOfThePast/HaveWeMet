namespace HaveWeMet;

public readonly record struct ResolvedSetting<T>(PlayerConfigType PlayerConfigType, T PropertyValue, int GroupId = 0);
