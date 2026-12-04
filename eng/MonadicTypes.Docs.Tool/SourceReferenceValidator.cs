using System.Text;

namespace MonadicTypes.Tooling;

/// <summary>
/// Checks that every decision record cited from code opens, and that no two records share a number. A comment that
/// names a record is the reason behind the code it sits on; renaming the record would otherwise orphan the reason
/// silently, because nothing else reads comments.
/// </summary>
internal static class SourceReferenceValidator
{
    private const string Prefix = "docs/adr/";
    private static readonly string[] ScannedRoots = ["src", "tests", "eng"];
    private static readonly string[] ScannedExtensions =
        [".cs", ".csproj", ".props", ".targets", ".sh", ".ps1", ".json", ".editorconfig", ".txt", ".md"];

    /// <summary>Throws when a cited record does not exist or two records share a number.</summary>
    /// <param name="root">Repository root.</param>
    /// <exception cref="InvalidDataException">A cited record is missing or a record number is reused.</exception>
    public static void Validate(string root)
    {
        StringBuilder? problems = null;
        problems = CheckNumbers(root, problems);
        foreach (string scanned in ScannedRoots)
        {
            string directory = Path.Combine(root, scanned);
            if (!Directory.Exists(directory))
            {
                continue;
            }

            foreach (string path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                         .Where(path => IsScanned(root, path)))
            {
                problems = CheckFile(root, path, problems);
            }
        }

        if (problems is not null)
        {
            throw new InvalidDataException(problems.ToString());
        }
    }

    private static StringBuilder? CheckNumbers(string root, StringBuilder? problems)
    {
        string records = Path.Combine(root, "docs", "adr");
        if (!Directory.Exists(records))
        {
            return problems;
        }

        string[] files = Directory.GetFiles(records, "*.md");
        Array.Sort(files, StringComparer.Ordinal);
        string? previous = null;
        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            if (name.Length < 5 || !char.IsAsciiDigit(name[0]) || name[4] is not '-')
            {
                continue;
            }

            string number = name[..4];
            if (string.Equals(number, previous, StringComparison.Ordinal))
            {
                problems ??= new StringBuilder("Decision record references are broken:");
                _ = problems.Append("\n- ADR number ").Append(number).Append(" is used by more than one record");
            }

            previous = number;
        }

        return problems;
    }

    private static bool IsScanned(string root, string path)
    {
        string relative = Path.GetRelativePath(root, path).Replace('\\', '/');
        if (relative.Contains("/bin/", StringComparison.Ordinal)
            || relative.Contains("/obj/", StringComparison.Ordinal)
            || relative.StartsWith("eng/tools/", StringComparison.Ordinal))
        {
            return false;
        }

        string extension = Path.GetExtension(path);
        return ScannedExtensions.Any(scanned => string.Equals(extension, scanned, StringComparison.OrdinalIgnoreCase));
    }

    private static StringBuilder? CheckFile(string root, string path, StringBuilder? problems)
    {
        ReadOnlySpan<char> content = File.ReadAllText(path);
        int offset = 0;
        while (offset < content.Length)
        {
            int found = content[offset..].IndexOf(Prefix, StringComparison.Ordinal);
            if (found < 0)
            {
                break;
            }

            int start = offset + found;
            int end = start + Prefix.Length;
            while (end < content.Length && IsPathCharacter(content[end]))
            {
                end++;
            }

            ReadOnlySpan<char> reference = content[start..end].TrimEnd('.');
            if (reference.EndsWith(".md", StringComparison.Ordinal)
                && !File.Exists(Path.Combine(root, reference.ToString())))
            {
                problems ??= new StringBuilder("Decision record references are broken:");
                _ = problems.Append("\n- ")
                    .Append(Path.GetRelativePath(root, path).Replace('\\', '/'))
                    .Append(" cites ")
                    .Append(reference)
                    .Append(", which does not exist");
            }

            offset = end;
        }

        return problems;
    }

    private static bool IsPathCharacter(char value) =>
        char.IsAsciiLetterOrDigit(value) || value is '-' or '_' or '.' or '/';
}
