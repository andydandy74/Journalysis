using System.Text.Json;
using Journalysis.Core.Models;
using Journalysis.Core.Parsing;
using Journalysis.Core.Tests.Infrastructure;

namespace Journalysis.Core.Tests.Parsing.JournalLine;

public sealed class AddinDataTests
{
    public static IEnumerable<object[]> Cases =>
        TestCases.Discover(Path.Combine("JournalLine", "AddinData"));

    [Theory]
    [MemberData(nameof(Cases))]
    public void Parse_AddinData_ValidatesExpectedResult(
        string caseName,
        string inputPath,
        string expectedPath)
    {
        Assert.False(string.IsNullOrWhiteSpace(caseName));

        using var expected = JsonDocument.Parse(
            File.ReadAllText(expectedPath));

        var journal = new JournalParser().Parse(inputPath);

        Assert.False(journal.HasParsingErrors);

        var record = Assert.Single(journal.Lines);
        var addinData = Assert.IsType<JournalAddinDataLine>(record);
        var root = expected.RootElement;

        if (root.TryGetProperty("Type", out var typeElement))
        {
            Assert.Equal(
                Enum.Parse<JournalAddinDataType>(typeElement.GetString()!),
                addinData.Type);
        }

        if (root.TryGetProperty("AddInId", out var addInIdElement))
        {
            Assert.Equal(addInIdElement.GetString(), addinData.AddInId);
        }

        if (root.TryGetProperty("LoadTimeSeconds", out var loadTimeElement))
        {
            Assert.Equal<double?>(loadTimeElement.GetDouble(), addinData.LoadTimeSeconds);
        }

        if (root.TryGetProperty("Attributes", out var attributesElement))
        {
            foreach (var attribute in attributesElement.EnumerateObject())
            {
                Assert.True(
                    addinData.Attributes.TryGetValue(attribute.Name, out var actual),
                    $"Attribute '{attribute.Name}' was not parsed.");
                Assert.Equal(attribute.Value.GetString(), actual);
            }
        }
    }
}
