using GrannyView.Core.Editing;

namespace GrannyView.Core.Tests.Fakes;

public sealed class FakeEditRenderer : IEditRenderer
{
    public bool Fail { get; set; }

    public Task RenderAsync(string sourcePath, EditRecipe recipe, string outputPath, CancellationToken ct)
    {
        if (Fail) throw new IOException("render failed");
        File.WriteAllText(outputPath, "EDITED");
        return Task.CompletedTask;
    }
}
