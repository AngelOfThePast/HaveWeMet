namespace HwmLint;

public class FileContext
{
    #region Properties

    public Document Source { get; }

    public CompilationUnitSyntax Root { get; }

    public SemanticModel Model { get; }

    public SourceText Text { get; }

    public string RelativePath { get; }

    public Linter Owner { get; }

    #endregion

    #region Constructors

    public FileContext(Document source_document, CompilationUnitSyntax root, SemanticModel model, SourceText text, string relative_path, Linter owner)
    {
        this.Source = source_document;
        this.Root = root;
        this.Model = model;
        this.Text = text;
        this.RelativePath = relative_path;
        this.Owner = owner;
    }

    #endregion

    #region Methods

    public int LineOf(int position)
    {
        return this.Text.Lines.GetLineFromPosition(position).LineNumber + 1;
    }

    public string NewLine()
    {
        if (this.Text.ToString().Contains("\r\n"))
        {
            return "\r\n";
        }
        return "\n";
    }

    #endregion
}
