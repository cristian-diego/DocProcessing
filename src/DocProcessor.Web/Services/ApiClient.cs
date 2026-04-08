using System.Net.Http.Headers;
using DocProcessor.Shared.DTOs;
using Microsoft.AspNetCore.Components.Forms;

namespace DocProcessor.Web.Services;

public sealed class ApiClient
{
    private readonly HttpClient _httpClient;

    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<ProcessResponse>> GetProcessListAsync()
    {
        var result = await _httpClient.GetFromJsonAsync<List<ProcessResponse>>("process/list");
        return result ?? [];
    }

    public async Task<ProcessResponse?> GetProcessAsync(Guid id)
    {
        return await _httpClient.GetFromJsonAsync<ProcessResponse>($"process/status/{id}");
    }

    public async Task<ProcessResponse?> GetProcessStatusAsync(Guid id)
    {
        return await _httpClient.GetFromJsonAsync<ProcessResponse>($"process/status/{id}");
    }

    public async Task<ProcessResults?> GetProcessResultsAsync(Guid id)
    {
        return await _httpClient.GetFromJsonAsync<ProcessResults>($"process/results/{id}");
    }

    public async Task<ProcessResponse?> StartProcessAsync(StartProcessRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("process/start", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProcessResponse>();
    }

    public async Task<bool> StopProcessAsync(Guid id)
    {
        var response = await _httpClient.PostAsync($"process/stop/{id}", null);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> PauseProcessAsync(Guid id)
    {
        var response = await _httpClient.PostAsync($"process/pause/{id}", null);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> ResumeProcessAsync(Guid id)
    {
        var response = await _httpClient.PostAsync($"process/resume/{id}", null);
        return response.IsSuccessStatusCode;
    }

    public async Task<List<FileUploadResult>> UploadFilesAsync(IReadOnlyList<IBrowserFile> files)
    {
        using var content = new MultipartFormDataContent();

        foreach (var file in files)
        {
            var stream = file.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024);
            var streamContent = new StreamContent(stream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            content.Add(streamContent, "files", file.Name);
        }

        var response = await _httpClient.PostAsync("api/files/upload", content);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<List<FileUploadResult>>();
        return result ?? [];
    }
}
