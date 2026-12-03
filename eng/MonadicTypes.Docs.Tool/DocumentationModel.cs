using System.Runtime.ExceptionServices;
using System.Text;

namespace MonadicTypes.Tooling;

internal sealed class DocumentationModel
{
    public required List<PackageDocumentation> Packages { get; init; }

    public static DocumentationModel Load(string root)
    {
        string sourceRoot = Path.Combine(root, "src");
        string defaultFramework = ProjectInfo.ReadTargetFramework(Path.Combine(root, "Directory.Build.props"));
        string repositoryUrl = ProjectInfo.ReadRepositoryUrl(Path.Combine(root, "src", "Directory.Build.props"));
        string[] projectPaths = Directory.GetFiles(sourceRoot, "*.csproj", SearchOption.AllDirectories);
        Array.Sort(projectPaths, StringComparer.Ordinal);
        PackageDocumentation?[] loaded = new PackageDocumentation?[projectPaths.Length];
        try
        {
            _ = Parallel.For(0, projectPaths.Length, index =>
            {
                string projectPath = projectPaths[index];
                ProjectInfo project = ProjectInfo.Load(projectPath, defaultFramework);
                if (IsDocumentedProject(project.ProjectName))
                {
                    loaded[index] = LoadPackage(projectPath, project, repositoryUrl);
                }
            });
        }
        catch (AggregateException exception) when (exception.InnerExceptions is [Exception inner])
        {
            ExceptionDispatchInfo.Capture(inner).Throw();
            throw;
        }

        List<PackageDocumentation> packages = new(projectPaths.Length);
        for (int index = 0; index < loaded.Length; index++)
        {
            if (loaded[index] is { } package)
            {
                packages.Add(package);
            }
        }

        packages.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.PackageId, right.PackageId));
        DocumentationModel model = new() { Packages = packages };
        model.Validate();
        return model;
    }

    /// <summary>
    /// Analyzer projects have no consumer-facing API, and a .RoslynX.Y project is the same component
    /// compiled for an older compiler, packed inside its sibling's package rather than on its own.
    /// </summary>
    /// <param name="projectName">Project name to classify.</param>
    internal static bool IsDocumentedProject(string projectName) =>
        !projectName.EndsWith(".Analyzers", StringComparison.Ordinal)
        && !projectName.Contains(".Roslyn", StringComparison.Ordinal);

    private static PackageDocumentation LoadPackage(
        string projectPath,
        ProjectInfo project,
        string repositoryUrl)
    {
        string output = Path.Combine(
            Path.GetDirectoryName(projectPath)!,
            "bin",
            "Release",
            project.TargetFramework,
            project.AssemblyName);
        string assemblyPath = output + ".dll";
        string xmlPath = output + ".xml";
        if (!File.Exists(assemblyPath) || !File.Exists(xmlPath))
        {
            throw new InvalidDataException(
                $"No Release assembly and compiler XML pair found for {project.ProjectName}.");
        }

        List<DocumentedMember> members = XmlDocumentationReader.Read(assemblyPath, xmlPath);
        return members.Count is 0
            ? throw new InvalidDataException($"No public XML-documented members found for {project.ProjectName}.")
            : new PackageDocumentation
            {
                PackageId = project.PackageId,
                ProjectName = project.ProjectName,
                Members = members,
                RepositoryUrl = repositoryUrl,
            };
    }

    public void Validate()
    {
        StringBuilder? missing = null;
        foreach (PackageDocumentation package in Packages)
        {
            foreach (DocumentedMember member in package.Members)
            {
                if (member.Summary.Length is not 0)
                {
                    continue;
                }

                missing ??= new StringBuilder("Public API members missing XML summaries:");
                missing.Append("\n- ").Append(member.Id);
            }
        }

        if (missing is not null)
        {
            throw new InvalidDataException(missing.ToString());
        }
    }

}
