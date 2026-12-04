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
        string[] packageFrameworks = ProjectInfo.ReadPackageFrameworks(Path.Combine(root, "Directory.Build.props"));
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
                    loaded[index] = LoadPackage(projectPath, project, repositoryUrl, defaultFramework, packageFrameworks);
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

    /// <summary>
    /// Reads a package's documented members from its primary framework build and, for a package built for every
    /// runtime framework, adds the members that exist only on a later framework (the .NET 11 union surface),
    /// marked with that framework. Without them a framework-specific member would ship outside the documentation
    /// guard and the API manifest the allocation budgets are keyed by.
    /// </summary>
    /// <param name="projectPath">The project file.</param>
    /// <param name="project">The project's identity and primary framework.</param>
    /// <param name="repositoryUrl">The repository's web address.</param>
    /// <param name="defaultFramework">The framework a project inherits when it names none.</param>
    /// <param name="packageFrameworks">Every framework the runtime packages build for, primary first.</param>
    /// <exception cref="InvalidDataException">A framework's build is missing, or the package documents nothing.</exception>
    private static PackageDocumentation LoadPackage(
        string projectPath,
        ProjectInfo project,
        string repositoryUrl,
        string defaultFramework,
        string[] packageFrameworks)
    {
        List<DocumentedMember> members = ReadBuild(projectPath, project, project.TargetFramework);
        if (string.Equals(project.TargetFramework, defaultFramework, StringComparison.Ordinal))
        {
            HashSet<string> primary = new(members.Count, StringComparer.Ordinal);
            foreach (DocumentedMember member in members)
            {
                _ = primary.Add(member.Id);
            }

            foreach (string framework in packageFrameworks)
            {
                if (string.Equals(framework, project.TargetFramework, StringComparison.Ordinal))
                {
                    continue;
                }

                List<DocumentedMember> later = ReadBuild(projectPath, project, framework);
                for (int index = 0; index < later.Count; index++)
                {
                    if (primary.Add(later[index].Id))
                    {
                        members.Add(later[index] with { OnlyOn = framework });
                    }
                }
            }

            members.Sort(static (left, right) => XmlDocumentationReader.CompareMembers(left, right));
        }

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

    private static List<DocumentedMember> ReadBuild(string projectPath, ProjectInfo project, string framework)
    {
        string output = Path.Combine(
            Path.GetDirectoryName(projectPath)!,
            "bin",
            "Release",
            framework,
            project.AssemblyName);
        string assemblyPath = output + ".dll";
        string xmlPath = output + ".xml";
        return !File.Exists(assemblyPath) || !File.Exists(xmlPath)
            ? throw new InvalidDataException(
                $"No Release assembly and compiler XML pair found for {project.ProjectName} ({framework}).")
            : XmlDocumentationReader.Read(assemblyPath, xmlPath);
    }

    /// <summary>
    /// Fails on any public member whose XML documentation is incomplete: a summary, a param element per parameter, a
    /// typeparam element per type parameter, a returns element for a method that returns a value, and an example
    /// holding code. Every problem is listed at once, so one run shows the whole gap.
    /// </summary>
    /// <exception cref="InvalidDataException">A public member's documentation is incomplete.</exception>
    public void Validate()
    {
        StringBuilder? missing = null;
        foreach (PackageDocumentation package in Packages)
        {
            foreach (DocumentedMember member in package.Members)
            {
                missing = Require(missing, member, member.Summary.Length is not 0, "<summary>");
                foreach (string name in member.ExpectedParameters ?? [])
                {
                    missing = Require(missing, member, Documents(member.Parameters, name), $"<param name=\"{name}\">");
                }

                foreach (string name in member.ExpectedTypeParameters ?? [])
                {
                    missing = Require(
                        missing,
                        member,
                        Documents(member.TypeParameters, name),
                        $"<typeparam name=\"{name}\">");
                }

                missing = Require(missing, member, !member.ExpectsReturns || member.Returns.Length is not 0, "<returns>");
                missing = Require(missing, member, member.ExampleHasCode, "<example> with <code>");
            }
        }

        if (missing is not null)
        {
            throw new InvalidDataException(missing.ToString());
        }
    }

    private static StringBuilder? Require(StringBuilder? missing, DocumentedMember member, bool present, string element)
    {
        if (present)
        {
            return missing;
        }

        missing ??= new StringBuilder("Public API members with incomplete XML documentation:");
        return missing.Append("\n- ").Append(member.Id).Append(": missing ").Append(element);
    }

    private static bool Documents(ApiNamedDocumentation[]? documented, string name) =>
        (documented ?? []).Any(entry =>
            string.Equals(entry.Name, name, StringComparison.Ordinal) && entry.Description.Length is not 0);
}
