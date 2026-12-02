using System.Text;
using DentalClinic.Domain.Common;
using DentalClinic.Infrastructure.Identity;
using DentalClinic.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DentalClinic.Tests.Unit;

public sealed class FileStorageSecurityTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"dcms-test-uploads-{Guid.NewGuid():N}");
    private readonly LocalSecureFileStorageService _service;

    public FileStorageSecurityTests()
    {
        var options = Options.Create(new StorageSettings
        {
            UploadsRootPath = _tempRoot,
            MaxFileSizeBytes = 1024 * 1024
        });
        _service = new LocalSecureFileStorageService(options, new FakeHostEnvironment(_tempRoot));
    }

    [Fact]
    public async Task SaveValidatedFileAsync_ShouldAcceptValidPngMagicBytes()
    {
        byte[] pngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
        await using var stream = new MemoryStream(pngBytes);

        var result = await _service.SaveValidatedFileAsync(stream, "../../evil-name.png", "image/png", pngBytes.Length);

        result.StoredFileName.Should().EndWith(".png");
        result.StoredFileName.Should().NotContain("evil-name");
        result.ContentType.Should().Be("image/png");
        File.Exists(Path.Combine(_tempRoot, result.StoredFileName)).Should().BeTrue();
    }

    [Fact]
    public async Task SaveValidatedFileAsync_ShouldRejectSpoofedExeInsidePng()
    {
        var fakePng = Encoding.ASCII.GetBytes("MZ_THIS_IS_NOT_A_PNG_FILE");
        await using var stream = new MemoryStream(fakePng);

        var act = async () => await _service.SaveValidatedFileAsync(stream, "xray.png", "image/png", fakePng.Length);
        await act.Should().ThrowAsync<BusinessRuleException>().Where(ex => ex.Code == "invalid_file_signature");
    }

    [Fact]
    public async Task SaveValidatedFileAsync_ShouldRejectDisallowedExtension()
    {
        var bytes = Encoding.ASCII.GetBytes("<%Response.Write(\"shell\")%>");
        await using var stream = new MemoryStream(bytes);

        var act = async () => await _service.SaveValidatedFileAsync(stream, "shell.aspx", "text/plain", bytes.Length);
        await act.Should().ThrowAsync<BusinessRuleException>().Where(ex => ex.Code == "invalid_file_extension");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private sealed class FakeHostEnvironment(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "DentalClinic.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
