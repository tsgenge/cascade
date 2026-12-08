using System.CommandLine;
using CascadeEsdm.EventExtractor.Configuration;
using CascadeEsdm.EventExtractor.Diagnostics;
using CascadeEsdm.EventExtractor.Generation;
using CascadeEsdm.EventExtractor.Scanning;

var sourceRootOption = new Option<string>("--source-root")
{
    Description = "Absolute path to the root directory of the source project.",
    Arity = ArgumentArity.ExactlyOne,
};

var outputDirOption = new Option<string>("--output-dir")
{
    Description = "Absolute path to the directory where the generated events assembly will be written.",
    Arity = ArgumentArity.ExactlyOne,
};

var rootNamespaceOption = new Option<string>("--root-namespace")
{
    Description = "The RootNamespace of the source project (passed from MSBuild $(RootNamespace)).",
    Arity = ArgumentArity.ExactlyOne,
};

var assemblyNameOption = new Option<string?>("--assembly-name")
{
    Description = "Override the generated assembly name. Defaults to stripping a write-model suffix from RootNamespace and appending .Events.",
};

var overwriteOption = new Option<bool>("--overwrite")
{
    Description = "When true, existing generated files are overwritten. When false (default), the .csproj is never overwritten and .cs files are only updated if changed.",
};

var rootCommand = new RootCommand("Extracts IDomainEvent records from a CascadeEsdm WriteModel project into a standalone events assembly.")
{
    sourceRootOption,
    outputDirOption,
    rootNamespaceOption,
    assemblyNameOption,
    overwriteOption,
};

rootCommand.SetAction(parseResult =>
{
    var options = new ExtractorOptions
    {
        SourceRoot = parseResult.GetValue(sourceRootOption)!,
        OutputDir = parseResult.GetValue(outputDirOption)!,
        RootNamespace = parseResult.GetValue(rootNamespaceOption)!,
        AssemblyName = parseResult.GetValue(assemblyNameOption),
        Overwrite = parseResult.GetValue(overwriteOption),
    };

    Run(options);
});

return await rootCommand.Parse(args).InvokeAsync();

static void Run(ExtractorOptions options)
{
    // Single-pass scan for both event files and aggregate roots (avoids redundant file I/O)
    var scanResult = ProjectScanner.Scan(options.SourceRoot);
    var eventFiles = scanResult.EventFiles;
    var aggregateRoots = scanResult.AggregateRoots;

    if (eventFiles.Count == 0)
    {
        ExtractionReport.PrintNoEventsFound(options.SourceRoot);
        return;
    }

    // Build event → aggregate map by scanning all appliers across files
    var eventToAggregateMap = AggregateResolver.BuildEventToAggregateMap(eventFiles);

    var externalEnums = EnumDependencyScanner.FindExternalEnums(options.SourceRoot, eventFiles);

    EventsProjectGenerator.Generate(
        outputDir: options.OutputDir,
        assemblyName: options.ResolvedAssemblyName,
        rootNamespace: options.ResolvedEventsNamespace,
        overwrite: options.Overwrite);

    var namespaceMapper = new NamespaceMapper(
        sourceRootNamespace: options.RootNamespace,
        targetRootNamespace: options.ResolvedEventsNamespace);

    var writer = new EventsSourceWriter(
        outputDir: options.OutputDir,
        namespaceMapper: namespaceMapper,
        overwrite: options.Overwrite,
        eventToAggregateMap: eventToAggregateMap,
        aggregateRoots: aggregateRoots);

    var writtenEventFiles = writer.WriteEventFiles(eventFiles, options.RootNamespace);
    var writtenEnumFiles = writer.WriteExternalEnumFiles(externalEnums, options.ResolvedEventsNamespace);
    var writtenPolyfill = writer.WriteIsExternalInitPolyfill();

    var allWritten = writtenEventFiles
        .Concat(writtenEnumFiles)
        .Append(writtenPolyfill)
        .ToList();

    var removedFiles = writer.RemoveOrphanedFiles(allWritten);

    ExtractionReport.Print(eventFiles, externalEnums, allWritten, removedFiles, options.OutputDir);
}
