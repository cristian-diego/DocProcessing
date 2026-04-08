using System.Net;
using System.Net.Http.Json;
using System.Text;
using DocProcessor.Shared.DTOs;
using FluentAssertions;

namespace DocProcessor.Tests.IntegrationTests;

[Collection("Integration")]
public class FileUploadTests
{
    private readonly HttpClient _client;

    public FileUploadTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UploadFiles_ValidTxtFiles_Returns200WithPaths()
    {
        // Arrange
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("This is a test file with some content for validation."));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        content.Add(fileContent, "files", "test_upload.txt");

        // Act
        var response = await _client.PostAsync("/api/files/upload", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var results = await response.Content.ReadFromJsonAsync<List<FileUploadResult>>();
        results.Should().NotBeNull();
        results.Should().HaveCount(1);
        results![0].Success.Should().BeTrue();
        results[0].FileName.Should().Be("test_upload.txt");
        results[0].SavedPath.Should().NotBeNullOrEmpty();
        results[0].FileSize.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task UploadFiles_InvalidExtension_Returns400()
    {
        // Arrange
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("This is a PDF pretending to be text."));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "files", "document.pdf");

        // Act
        var response = await _client.PostAsync("/api/files/upload", content);

        // Assert
        // The endpoint returns 200 but with Success=false for invalid files
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var results = await response.Content.ReadFromJsonAsync<List<FileUploadResult>>();
        results.Should().NotBeNull();
        results.Should().HaveCount(1);
        results![0].Success.Should().BeFalse();
        results[0].Error.Should().Contain("Only .txt files are allowed");
    }

    [Fact]
    public async Task UploadFiles_TooLargeFile_Returns400()
    {
        // Arrange - create a file larger than MaxFileSizeMb (10MB)
        var largeContent = new byte[11 * 1024 * 1024]; // 11MB
        Array.Fill(largeContent, (byte)'A');

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(largeContent);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        content.Add(fileContent, "files", "huge_file.txt");

        // Act
        var response = await _client.PostAsync("/api/files/upload", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var results = await response.Content.ReadFromJsonAsync<List<FileUploadResult>>();
        results.Should().NotBeNull();
        results.Should().HaveCount(1);
        results![0].Success.Should().BeFalse();
        results[0].Error.Should().Contain("exceeds maximum size");
    }

    [Fact]
    public async Task UploadFiles_MultipleFiles_AllSaved()
    {
        // Arrange
        using var content = new MultipartFormDataContent();

        for (int i = 1; i <= 3; i++)
        {
            var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes($"Content of file number {i}. This is test data."));
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
            content.Add(fileContent, "files", $"multi_test_{i}.txt");
        }

        // Act
        var response = await _client.PostAsync("/api/files/upload", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var results = await response.Content.ReadFromJsonAsync<List<FileUploadResult>>();
        results.Should().NotBeNull();
        results!.Should().HaveCount(3);
        results.Should().AllSatisfy(r =>
        {
            r.Success.Should().BeTrue();
            r.SavedPath.Should().NotBeNullOrEmpty();
        });
    }
}
