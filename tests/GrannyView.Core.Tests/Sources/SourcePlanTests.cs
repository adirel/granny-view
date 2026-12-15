using GrannyView.Core.Sources;

namespace GrannyView.Core.Tests.Sources;

/// <summary>Which reader to use when something new shows up: card files first, the import service otherwise.</summary>
public class SourcePlanTests
{
    [Fact]
    public void NewCardDrive_IsReadFromItsFiles()
    {
        var plan = SourcePlan.Choose(newImportIds: [], presentDrives: ["E:\\"], newDrives: ["E:\\"]);
        Assert.Equal(["E:\\"], plan.Drives);
        Assert.Empty(plan.ImportIds);
    }

    [Fact]
    public void ImportServiceSeesTheCard_ButTheDriveWasAlreadySeen_StillReadsTheFiles()
    {
        // The import service lists the card in a reader as "Camera". Read E:\ instead: it is much faster
        // and thumbnails come from the files.
        var plan = SourcePlan.Choose(newImportIds: ["camera-1"], presentDrives: ["E:\\"], newDrives: []);
        Assert.Equal(["E:\\"], plan.Drives);
        Assert.Empty(plan.ImportIds);
    }

    [Fact]
    public void CameraWithoutADriveLetter_UsesTheImportService()
    {
        var plan = SourcePlan.Choose(newImportIds: ["camera-1"], presentDrives: [], newDrives: []);
        Assert.Empty(plan.Drives);
        Assert.Equal(["camera-1"], plan.ImportIds);
    }

    [Fact]
    public void NothingNew_NothingToRead()
    {
        var plan = SourcePlan.Choose(newImportIds: [], presentDrives: ["E:\\"], newDrives: []);
        Assert.Empty(plan.Drives);
        Assert.Empty(plan.ImportIds);
    }
}
