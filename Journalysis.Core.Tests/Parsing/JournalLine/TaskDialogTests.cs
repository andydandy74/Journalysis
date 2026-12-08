using System.Text.Json;
using Journalysis.Core.Models;
using Journalysis.Core.Parsing;
using Journalysis.Core.Tests.Infrastructure;

namespace Journalysis.Core.Tests.Parsing.JournalLine;

public sealed class TaskDialogTests
{
    public static IEnumerable<object[]> Cases =>
        TestCases.Discover(Path.Combine("JournalLine", "TaskDialog"));

    [Theory]
    [MemberData(nameof(Cases))]
    public void Parse_TaskDialog_ValidatesExpectedResult(
        string caseName,
        string inputPath,
        string expectedPath)
    {
        Assert.False(string.IsNullOrWhiteSpace(caseName));

        using var expected = JsonDocument.Parse(
            File.ReadAllText(expectedPath));

        var exceptionName = expected.RootElement
            .TryGetProperty("Exception", out var exceptionElement)
                ? exceptionElement.GetString()
                : null;

        var journal = new JournalParser().Parse(inputPath);

        if (string.Equals(exceptionName, nameof(FormatException),
                          StringComparison.Ordinal))
        {
            var parsingError = Assert.Single(journal.ParsingErrors);
            var errorTaskDialog = Assert.IsType<JournalTaskDialogLine>(
                parsingError.JournalLine);

            AssertExpectedProperties(expected.RootElement, errorTaskDialog);
            return;
        }

        Assert.False(journal.HasParsingErrors);

        // One record proves pass 1 merged the continuation lines.
        var record = Assert.Single(journal.Lines);
        var taskDialog = Assert.IsType<JournalTaskDialogLine>(record);

        AssertExpectedProperties(expected.RootElement, taskDialog);
    }

    private static void AssertExpectedProperties(
        JsonElement root,
        JournalTaskDialogLine taskDialog)
    {
        AssertStringProperty(root, "RawText", taskDialog.RawText);
        AssertStringProperty(root, "Message", taskDialog.Message);
        AssertStringProperty(root, "DialogId", taskDialog.DialogId);
        AssertStringProperty(root, "DefaultButton", taskDialog.DefaultButton);

        if (root.TryGetProperty("CommonButtons", out var buttonsElement))
        {
            var expectedButtons = new List<JournalTaskDialogCommonButton>();
            foreach (var button in buttonsElement.EnumerateArray())
            {
                expectedButtons.Add(Enum.Parse<JournalTaskDialogCommonButton>(
                    button.GetString()!));
            }

            Assert.Equal(expectedButtons, taskDialog.CommonButtons);
        }

        if (root.TryGetProperty("CommandLinks", out var linksElement))
        {
            var expectedLinks = new List<JournalTaskDialogCommandLink>();
            foreach (var link in linksElement.EnumerateArray())
            {
                expectedLinks.Add(new JournalTaskDialogCommandLink(
                    link.GetProperty("Id").GetString()!,
                    link.GetProperty("Text").GetString()!));
            }

            Assert.Equal(expectedLinks, taskDialog.CommandLinks);
        }

        if (root.TryGetProperty("CustomButtons", out var customButtonsElement))
        {
            var expectedCustomButtons = new List<JournalTaskDialogCustomButton>();
            foreach (var button in customButtonsElement.EnumerateArray())
            {
                expectedCustomButtons.Add(new JournalTaskDialogCustomButton(
                    button.GetProperty("Id").GetString()!,
                    button.GetProperty("Text").GetString()!));
            }

            Assert.Equal(expectedCustomButtons, taskDialog.CustomButtons);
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

        if (element.ValueKind == JsonValueKind.Null)
        {
            Assert.Null(actual);
        }
        else
        {
            Assert.Equal(element.GetString(), actual);
        }
    }
}
