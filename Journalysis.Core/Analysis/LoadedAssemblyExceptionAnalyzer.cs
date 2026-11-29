using System;
using System.Collections.Generic;
using System.Linq;
using Journalysis.Core.Models;

namespace Journalysis.Core.Analysis;

/// <summary>
/// Builds and links loaded assemblies and recorded exceptions.
/// </summary>
/// <remarks>
/// Linking prefers the application GUID and falls back to the application name
/// only when a GUID is missing. Both collections are built first so neither
/// cached journal property has to trigger the other during linking.
/// </remarks>
internal static class LoadedAssemblyExceptionAnalyzer
{
    /// <summary>
    /// Builds both collections and correlates each recorded exception with a
    /// loaded assembly.
    /// </summary>
    /// <param name="journal">Parsed journal to analyze.</param>
    /// <returns>The linked assemblies and exceptions.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="journal"/> is <see langword="null"/>.</exception>
    internal static LinkedAnalysisResult Analyze(Journal journal)
    {
        ArgumentNullException.ThrowIfNull(journal);

        var assemblies = LoadedAssemblyAnalyzer.GetLoadedAssemblies(journal);
        var exceptions = RecordedExceptionAnalyzer.GetRecordedExceptions(journal);

        foreach (var exception in exceptions)
        {
            var owner = FindOwner(exception, assemblies);
            if (owner is null)
            {
                continue;
            }

            exception.LoadedAssembly = owner;
            owner.RelatedExceptions.Add(exception);
        }

        return new LinkedAnalysisResult(assemblies, exceptions);
    }

    /// <summary>
    /// Finds the assembly that reported an exception, preferring GUID over name.
    /// </summary>
    private static LoadedAssembly? FindOwner(
        RecordedException exception,
        IReadOnlyList<LoadedAssembly> assemblies)
    {
        var guid = exception.AppGuid;
        if (!string.IsNullOrWhiteSpace(guid))
        {
            var byGuid = assemblies.FirstOrDefault(assembly =>
                string.Equals(assembly.Guid, guid, StringComparison.OrdinalIgnoreCase));

            if (byGuid is not null)
            {
                return byGuid;
            }

            // Name fallback is only safe where the assembly has no GUID that
            // would contradict the exception's GUID.
            return assemblies.FirstOrDefault(assembly =>
                string.IsNullOrWhiteSpace(assembly.Guid) &&
                NamesMatch(assembly.Name, exception.AppName));
        }

        return assemblies.FirstOrDefault(assembly =>
            NamesMatch(assembly.Name, exception.AppName));
    }

    /// <summary>
    /// Compares two application names when both are present.
    /// </summary>
    private static bool NamesMatch(string assemblyName, string? exceptionName) =>
        !string.IsNullOrWhiteSpace(exceptionName) &&
        string.Equals(assemblyName, exceptionName, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// The paired result of a single analysis of assemblies and exceptions.
/// </summary>
/// <param name="Assemblies">Loaded assemblies with correlated exceptions.</param>
/// <param name="Exceptions">Recorded exceptions with correlated assemblies.</param>
internal sealed record LinkedAnalysisResult(
    IReadOnlyList<LoadedAssembly> Assemblies,
    IReadOnlyList<RecordedException> Exceptions);
