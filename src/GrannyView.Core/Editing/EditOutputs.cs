namespace GrannyView.Core.Editing;

public enum EditSaveMode
{
    /// <summary>"Save": only the edited version is kept in the sync folder.</summary>
    Replace,

    /// <summary>"Save copy": the original plus <c>name_edited.jpg</c>.</summary>
    Copy,
}

/// <summary>Which save buttons are offered and what the edited file is called (design §6.5).</summary>
public static class EditOutputs
{
    private static readonly IReadOnlyList<EditSaveMode> Both = [EditSaveMode.Replace, EditSaveMode.Copy];
    private static readonly IReadOnlyList<EditSaveMode> CopyOnly = [EditSaveMode.Copy];

    /// <summary>Non-JPEG originals (HEIC, PNG, RAW) are never replaced, so no image data is lost.</summary>
    public static IReadOnlyList<EditSaveMode> AllowedModes(string fileName) =>
        Photos.PhotoFormats.IsJpeg(fileName) ? Both : CopyOnly;

    public static string EditedFileName(string fileName) => Path.GetFileNameWithoutExtension(fileName) + "_edited.jpg";
}
