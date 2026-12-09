using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace PractiMed.Tests.Integration;

/// <summary>
/// Provider sessions are cookies encrypted with the data protection key ring, so the ring has to
/// survive a restart. These tests drive the real host configuration: one proves a payload protected by
/// one process is readable by a second process pointed at the same key folder, the other proves a key
/// folder that cannot be written does not stop the application from starting.
/// </summary>
public class DataProtectionKeyTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public DataProtectionKeyTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public void AKeyRingOnDiskSurvivesIntoASecondProcess()
    {
        var keysPath = Path.Combine(Path.GetTempPath(), "practimed-keys-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var first = HostWithKeys(keysPath);
            var protector = first.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("provider-session");
            var payload = protector.Protect("provider-42");

            // A second host is the next app-pool process: it must read the key ring from the same folder.
            using var second = HostWithKeys(keysPath);
            var reopened = second.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("provider-session");

            Assert.Equal("provider-42", reopened.Unprotect(payload));
            Assert.True(Directory.EnumerateFiles(keysPath, "*.xml").Any(), "the key ring should be on disk");
        }
        finally
        {
            Delete(keysPath);
        }
    }

    [Fact]
    public void AnUnwritableKeyFolderDoesNotStopStartup()
    {
        var lockedParent = Path.Combine(Path.GetTempPath(), "practimed-locked-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(lockedParent);
        var keysPath = Path.Combine(lockedParent, "keys");

        try
        {
            File.SetUnixFileMode(lockedParent, UnixFileMode.UserRead | UnixFileMode.UserExecute);

            using var host = HostWithKeys(keysPath);

            // The app is up on ephemeral keys: protecting and unprotecting still works within the process.
            var protector = host.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("provider-session");
            Assert.Equal("still-here", protector.Unprotect(protector.Protect("still-here")));
            Assert.False(Directory.Exists(keysPath), "the folder could not have been created");
        }
        finally
        {
            File.SetUnixFileMode(lockedParent, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            Delete(lockedParent);
        }
    }

    private WebApplicationFactory<Program> HostWithKeys(string keysPath) =>
        _factory.WithWebHostBuilder(builder => builder.UseSetting("DataProtection:KeysPath", keysPath));

    private static void Delete(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // A leftover temp folder is not worth failing a test over.
        }
    }
}
