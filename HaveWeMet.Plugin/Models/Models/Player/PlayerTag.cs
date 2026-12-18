namespace HaveWeMet.Models;

public class PlayerTag
{
    #region Properties

    public int Id { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    public int PlayerId { get; set; }

    public int TagId { get; set; }

    #endregion
}
