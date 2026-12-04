using System.Xml;

namespace MonadicTypes.Tooling;

internal sealed class ProjectInfo
{
    public required string ProjectName { get; init; }
    public required string PackageId { get; init; }
    public required string AssemblyName { get; init; }
    public required string TargetFramework { get; init; }

    public static string ReadTargetFramework(string path)
    {
        using XmlReader reader = XmlReader.Create(
            path,
            new XmlReaderSettings { IgnoreComments = true, IgnoreWhitespace = true });
        while (reader.Read())
        {
            if (reader.NodeType is XmlNodeType.Element && string.Equals(reader.Name, "TargetFramework", StringComparison.Ordinal))
            {
                return reader.ReadElementContentAsString();
            }
        }

        throw new InvalidDataException($"TargetFramework is not defined in {path}.");
    }

    /// <summary>
    /// The target frameworks every runtime package builds for, from <c language="xml">MonadicTypesTargetFrameworks</c>,
    /// in declared order; empty when the property is absent.
    /// </summary>
    /// <param name="path">The repository's root Directory.Build.props.</param>
    /// <returns>The frameworks, for example net10.0 then net11.0.</returns>
    public static string[] ReadPackageFrameworks(string path)
    {
        using XmlReader reader = XmlReader.Create(
            path,
            new XmlReaderSettings { IgnoreComments = true, IgnoreWhitespace = true });
        while (reader.Read())
        {
            if (reader.NodeType is XmlNodeType.Element
                && string.Equals(reader.Name, "MonadicTypesTargetFrameworks", StringComparison.Ordinal))
            {
                return reader.ReadElementContentAsString().Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }
        }

        return [];
    }

    public static string ReadRepositoryUrl(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidDataException($"Repository metadata was not found: {path}");
        }

        using XmlReader reader = XmlReader.Create(path, new XmlReaderSettings { IgnoreComments = true, IgnoreWhitespace = true });
        while (reader.Read())
        {
            if (reader.NodeType is XmlNodeType.Element && string.Equals(reader.Name, "RepositoryUrl", StringComparison.Ordinal))
            {
                string value = reader.ReadElementContentAsString().TrimEnd('/');
                return value.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? value[..^4] : value;
            }
        }

        throw new InvalidDataException($"RepositoryUrl is not defined in {path}.");
    }

    public static ProjectInfo Load(string path, string defaultTargetFramework = "net10.0")
    {
        string projectName = Path.GetFileNameWithoutExtension(path);
        string? packageId = null;
        string? assemblyName = null;
        string? targetFramework = null;
        using XmlReader reader = XmlReader.Create(path, new XmlReaderSettings { IgnoreComments = true, IgnoreWhitespace = true });
        while (!reader.EOF)
        {
            if (reader.NodeType is XmlNodeType.Element && IsProjectProperty(reader.Name))
            {
                string property = reader.Name;
                string value = reader.ReadElementContentAsString();
                switch (property)
                {
                    case "PackageId":
                        packageId = value;
                        break;
                    case "AssemblyName":
                        assemblyName = value;
                        break;
                    default:
                        targetFramework = value;
                        break;
                }

                continue;
            }

            _ = reader.Read();
        }

        return new ProjectInfo
        {
            ProjectName = projectName,
            PackageId = packageId ?? projectName,
            AssemblyName = assemblyName ?? projectName,
            TargetFramework = targetFramework ?? defaultTargetFramework,
        };
    }

    private static bool IsProjectProperty(string name) =>
        string.Equals(name, "PackageId", StringComparison.Ordinal)
        || string.Equals(name, "AssemblyName", StringComparison.Ordinal)
        || string.Equals(name, "TargetFramework", StringComparison.Ordinal);
}
