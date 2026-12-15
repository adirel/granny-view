using GrannyView.Core.Photos;
using GrannyView.Core.Sources;
using Microsoft.UI.Xaml.Media.Imaging;

namespace GrannyView.Services;

/// <summary>One connected card or camera and its new photos, as shown in the grid.</summary>
public sealed class ImportSession
{
    public ImportSession(IImportSource source, PhotoCatalog catalog)
    {
        Source = source;
        Catalog = catalog;
    }

    public IImportSource Source { get; }
    public PhotoCatalog Catalog { get; }

    /// <summary>Thumbnails already decoded, by photo id (kept while the session lives).</summary>
    public Dictionary<string, BitmapImage> Thumbnails { get; } = new();
}
