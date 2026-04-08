using DocProcessor.Api.Services;
using FluentAssertions;

namespace DocProcessor.Tests.UnitTests;

public class DocumentAnalyzerTests : IDisposable
{
    private readonly DocumentAnalyzer _analyzer = new();
    private readonly string _tempDir;

    public DocumentAnalyzerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AnalyzerTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task Analyze_CountsWordsCorrectly()
    {
        // Arrange
        var filePath = CreateTempFile("Hello world this is a test file");

        // Act
        var result = await _analyzer.AnalyzeAsync(filePath);

        // Assert
        result.WordCount.Should().Be(7);
    }

    [Fact]
    public async Task Analyze_CountsLinesCorrectly()
    {
        // Arrange
        var content = "Line one\nLine two\nLine three\nLine four";
        var filePath = CreateTempFile(content);

        // Act
        var result = await _analyzer.AnalyzeAsync(filePath);

        // Assert
        result.LineCount.Should().Be(4);
    }

    [Fact]
    public async Task Analyze_CountsCharactersCorrectly()
    {
        // Arrange
        var content = "Hello";
        var filePath = CreateTempFile(content);

        // Act
        var result = await _analyzer.AnalyzeAsync(filePath);

        // Assert
        result.CharacterCount.Should().Be(5);
    }

    [Fact]
    public async Task Analyze_FindsMostFrequentWords()
    {
        // Arrange
        var content = "apple banana apple cherry apple banana apple cherry cherry banana apple";
        var filePath = CreateTempFile(content);

        // Act
        var result = await _analyzer.AnalyzeAsync(filePath);

        // Assert
        result.MostFrequentWords.Should().NotBeEmpty();
        result.MostFrequentWords[0].Word.Should().Be("apple");
        result.MostFrequentWords[0].Count.Should().Be(5);
    }

    [Fact]
    public async Task Analyze_ExcludesStopWords()
    {
        // Arrange - "the", "is", "a", "and" are all stop words
        var content = "the quick brown fox is a very fast and agile animal the fox jumps";
        var filePath = CreateTempFile(content);

        // Act
        var result = await _analyzer.AnalyzeAsync(filePath);

        // Assert - stop words should not appear in most frequent words
        var frequentWordTexts = result.MostFrequentWords.Select(w => w.Word.ToLowerInvariant()).ToList();
        frequentWordTexts.Should().NotContain("the");
        frequentWordTexts.Should().NotContain("is");
        frequentWordTexts.Should().NotContain("a");
        frequentWordTexts.Should().NotContain("and");

        // "fox" appears twice and should be in the list
        frequentWordTexts.Should().Contain("fox");
    }

    [Fact]
    public async Task Analyze_HandlesEmptyFile()
    {
        // Arrange
        var filePath = CreateTempFile(string.Empty);

        // Act
        var result = await _analyzer.AnalyzeAsync(filePath);

        // Assert
        result.WordCount.Should().Be(0);
        result.LineCount.Should().Be(0);
        result.CharacterCount.Should().Be(0);
        result.MostFrequentWords.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_HandlesUnicodeContent()
    {
        // Arrange
        var content = "Bonjour le monde\nHallo Welt\n你好世界\nこんにちは世界\n안녕하세요";
        var filePath = CreateTempFile(content);

        // Act
        var result = await _analyzer.AnalyzeAsync(filePath);

        // Assert
        result.LineCount.Should().Be(5);
        result.WordCount.Should().BeGreaterThan(0);
        result.CharacterCount.Should().BeGreaterThan(0);
        result.FileName.Should().EndWith(".txt");
    }

    private string CreateTempFile(string content)
    {
        var filePath = Path.Combine(_tempDir, $"test_{Guid.NewGuid():N}.txt");
        File.WriteAllText(filePath, content);
        return filePath;
    }
}
