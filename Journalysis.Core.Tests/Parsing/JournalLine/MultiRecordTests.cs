using System.Text.Json;
using Journalysis.Core.Models;
using Journalysis.Core.Parsing;
using Journalysis.Core.Tests.Infrastructure;

namespace Journalysis.Core.Tests.Parsing.JournalLine;

public sealed class MultiRecordTests
{
    public static IEnumerable<object[]> Cases =>
        TestCases.Discover(Path.Combine("JournalLine", "MultiRecord"));

    [Theory]
    [MemberData(nameof(Cases))]
    public void Parse_TaskDialogResult_ValidatesExpectedResult(
        string caseName,
        string inputPath,
        string expectedPath)
    {
        Assert.False(string.IsNullOrWhiteSpace(caseName));

        using var expected = JsonDocument.Parse(File.ReadAllText(expectedPath));
        var root = expected.RootElement;

        var journal = new JournalParser().Parse(inputPath);

        Assert.False(journal.HasParsingErrors);

        if (root.TryGetProperty("LineCount", out var lineCount))
        {
            Assert.Equal(lineCount.GetInt32(), journal.Lines.Count);
        }

        var dialog = Assert.Single(journal.Lines.OfType<JournalTaskDialogLine>());
        var data = Assert.Single(journal.Lines.OfType<JournalDataLine>());

        AssertStringProperty(root, "Message", dialog.Message);
        AssertStringProperty(root, "DialogId", dialog.DialogId);
        AssertStringProperty(root, "TaskDialogResult", dialog.TaskDialogResult);
        AssertStringProperty(root, "DataKey", data.Key);

        if (root.TryGetProperty("TaskDialogResultLineNumber", out var resultLineNumber))
        {
            Assert.Equal(resultLineNumber.GetInt32(), dialog.TaskDialogResultLine?.Number);
        }

        Assert.Same(data, dialog.TaskDialogResultLine);

        if (root.TryGetProperty("DataValues", out var values))
        {
            var expectedValues = values.EnumerateArray()
                .Select(value => value.GetString())
                .ToArray();
            Assert.Equal(expectedValues, data.Values);
        }
    }

    private static void AssertStringProperty(
        JsonElement root,
        string name,
        string? actual)
    {
        if (!root.TryGetProperty(name, out var element))
        {
            return;
        }

        Assert.Equal(element.GetString(), actual);
    }
}
