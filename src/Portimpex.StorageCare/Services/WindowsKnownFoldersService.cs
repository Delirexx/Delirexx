namespace Portimpex.StorageCare.Services;

public sealed class WindowsKnownFoldersService
{
    public string UserProfile { get; }
    public string Desktop { get; }
    public string Documents { get; }
    public string Pictures { get; }
    public string Downloads { get; }
    public string Videos { get; }
    public string Music { get; }

    public WindowsKnownFoldersService(string? userProfile = null)
    {
        UserProfile = userProfile ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        Documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        Videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        Music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
        Downloads = Path.Combine(UserProfile, "Downloads");
    }

    public IEnumerable<string> ProtectedUserFolders()
    {
        foreach (var folder in new[] { Desktop, Documents, Pictures, Videos, Music })
        {
            if (!string.IsNullOrWhiteSpace(folder)) yield return folder;
        }
    }
}
