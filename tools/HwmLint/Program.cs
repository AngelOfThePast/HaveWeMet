namespace HwmLint;

public static class Program
{
    #region Methods

    public static async Task<int> Main(string[] args)
    {
        return await Linter.Run(args);
    }

    #endregion
}
