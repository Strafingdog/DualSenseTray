using System.IO;
using DualSenseTray.Platform;

namespace DualSenseTray.Tests.Platform;

[Collection("AppLog")]
public class AppLogTests
{
    [Fact]
    public void Write_KeepsTheUsernameOut()
    {
        string dir = Path.Combine(Path.GetTempPath(), "DualSenseTrayTests", Guid.NewGuid().ToString("N"));
        using (AppLog.RedirectTo(dir))
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            AppLog.Write($@"could not save {profile}\AppData\Roaming\DualSenseTray\settings.json");
        }
        string text = File.ReadAllText(Path.Combine(dir, "app.log"));
        Directory.Delete(dir, recursive: true);

        Assert.Contains(@"%USERPROFILE%\AppData\Roaming", text);
        Assert.DoesNotContain(Environment.UserName + @"\AppData", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LogLivesInLocalAppData_NotTheRoamingProfile() =>
        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppLog.DefaultFolder);
}
