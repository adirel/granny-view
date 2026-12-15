namespace GrannyView.Core.Editing;

/// <summary>Renders an edited photo at full resolution as JPEG (quality 92), keeping its metadata.</summary>
public interface IEditRenderer
{
    Task RenderAsync(string sourcePath, EditRecipe recipe, string outputPath, CancellationToken ct);
}
