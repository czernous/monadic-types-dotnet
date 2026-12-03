using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace MonadicTypes.Tooling;

internal static class Pack
{
    private const int PackageCount = 12;
    private const int SymbolPackageCount = 10;
    private const ulong AnalyzerLower8 = 0x72657A796C616E61;
    private const ulong AsciiLowerMask8 = 0x2020202020202020;
    private static readonly SearchValues<byte> AnalyzerStarts = SearchValues.Create("Aa"u8);
    private static readonly SearchValues<byte> XmlWhitespace = SearchValues.Create(" \t\r\n"u8);

    /// <summary>
    /// Every runtime package ships one library per target framework, and every Roslyn component one
    /// build per supported compiler generation; see Directory.Build.props and Directory.Packages.props.
    /// </summary>
    internal static readonly string[] RuntimeFrameworks = ["net10.0", "net11.0"];
    internal static readonly string[] RoslynVersions = ["5.0", "5.12"];
    private static readonly string DotNetHost =
        Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";

    public static int Run(ReadOnlySpan<string> args)
    {
        if (args is not ([] or [_] or [_, _]))
        {
            Console.Error.WriteLine("Usage: mt-pack [version] [output]");
            return 2;
        }

        string version = args is [var suppliedVersion, ..] ? suppliedVersion : "0.1.0-dev";
        if (!SemanticVersion.IsValid(version))
        {
            Console.Error.WriteLine($"Invalid semantic version: {version}");
            return 2;
        }

        string repositoryRoot = FindRepositoryRoot(Environment.CurrentDirectory);
        string output = ResolveOutput(repositoryRoot, args is [_, var suppliedOutput] ? suppliedOutput : null);
        ResetDirectory(output);
        int exitCode = RunPack(repositoryRoot, output, version);
        return exitCode != 0 ? exitCode : VerifyPackages(output, version);
    }

    private static int VerifyPackages(string output, string version)
    {
        int packageCount = 0;
        int symbolCount = 0;
        foreach (string file in Directory.EnumerateFiles(output, "*.*nupkg", SearchOption.TopDirectoryOnly))
        {
            string extension = Path.GetExtension(file);
            if (string.Equals(extension, ".nupkg", StringComparison.Ordinal))
            {
                packageCount++;
            }
            else if (string.Equals(extension, ".snupkg", StringComparison.Ordinal))
            {
                symbolCount++;
            }
        }

        if (packageCount != PackageCount || symbolCount != SymbolPackageCount)
        {
            return Fail(string.Create(
                CultureInfo.InvariantCulture,
                $"Expected {PackageCount} packages and {SymbolPackageCount} symbol packages; found {packageCount} and {symbolCount}."));
        }

        for (int index = 0; index < PackageCount; index++)
        {
            string packageId = GetPackageId(index);
            string package = BuildPackagePath(output, packageId, version);
            if (!File.Exists(package))
            {
                return Fail($"Missing package: {package}");
            }

            int exitCode = VerifyPackage(package, packageId);
            if (exitCode != 0)
            {
                return exitCode;
            }
        }

        Console.WriteLine($"Verified {PackageCount} packages and symbol packages for {version}.");
        return 0;
    }

    private static string GetPackageId(int index) => index switch
    {
        0 => "MonadicTypes.NET",
        1 => "MonadicTypes.NET.Errors",
        2 => "MonadicTypes.NET.Async",
        3 => "MonadicTypes.NET.Collections",
        4 => "MonadicTypes.NET.Linq",
        5 => "MonadicTypes.NET.Effects",
        6 => "MonadicTypes.NET.Diagnostics",
        7 => "MonadicTypes.NET.AspNetCore",
        8 => "MonadicTypes.NET.AspNetCore.OpenApi",
        9 => "MonadicTypes.NET.Generators",
        10 => "MonadicTypes.NET.Testing",
        11 => "MonadicTypes.NET.Analyzers",
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };

    private static string BuildPackagePath(string output, string packageId, string version)
    {
        const string Extension = ".nupkg";
        bool needsSeparator = !Path.EndsInDirectorySeparator(output);
        int length = output.Length + packageId.Length + version.Length + Extension.Length
            + (needsSeparator ? 2 : 1);
        return string.Create(
            length,
            (Output: output, PackageId: packageId, Version: version, NeedsSeparator: needsSeparator),
            static (destination, state) =>
            {
                int offset = 0;
                state.Output.CopyTo(destination);
                offset += state.Output.Length;
                if (state.NeedsSeparator)
                {
                    destination[offset++] = Path.DirectorySeparatorChar;
                }

                state.PackageId.CopyTo(destination[offset..]);
                offset += state.PackageId.Length;
                destination[offset++] = '.';
                state.Version.CopyTo(destination[offset..]);
                offset += state.Version.Length;
                Extension.CopyTo(destination[offset..]);
            });
    }

    internal static int VerifyPackage(string package, string packageId)
    {
        using ZipArchive archive = ZipFile.OpenRead(package);
        int requiredResult = RequireEntry(archive, packageId, "README.md");
        if (requiredResult is 0)
        {
            requiredResult = RequireEntry(archive, packageId, "LICENSE");
        }

        if (requiredResult is 0)
        {
            requiredResult = RequireEntry(archive, packageId, "NOTICE");
        }

        if (requiredResult is 0)
        {
            requiredResult = VerifyDependencies(archive, packageId);
        }

        return requiredResult is not 0
            ? requiredResult
            : packageId switch
            {
                "MonadicTypes.NET.Generators" => VerifyAnalyzerPackage(archive, packageId, "MonadicTypes.Generators"),
                "MonadicTypes.NET.Analyzers" => VerifyAnalyzerPackage(archive, packageId, "MonadicTypes.Analyzers"),
                "MonadicTypes.NET.AspNetCore.OpenApi" => VerifyOpenApi(archive, packageId),
                _ => VerifyRuntimeAssembly(archive, packageId),
            };
    }

    /// <summary>
    /// The package boundaries in <c language="text">AGENTS.md</c>, as the dependencies each package's nuspec may
    /// name: a package that may depend on nothing. The compiled reference rule in the architecture suite checks
    /// what an assembly loads; this checks what NuGet pulls into a consumer's graph, which a stray
    /// <c language="text">PackageReference</c> changes without touching the compiled references.
    /// </summary>
    private static readonly string[] NoDependencies = [];
    private static readonly string[] CoreOnly = ["MonadicTypes.NET"];
    private static readonly string[] ErrorsAndCore = ["MonadicTypes.NET", "MonadicTypes.NET.Errors"];
    private static readonly string[] OpenApiDependencies =
    [
        "MonadicTypes.NET",
        "MonadicTypes.NET.Errors",
        "MonadicTypes.NET.AspNetCore",
        "Microsoft.AspNetCore.OpenApi",
        "Microsoft.OpenApi",
    ];

    private static string[] AllowedDependencies(string packageId) => packageId switch
    {
        "MonadicTypes.NET" or "MonadicTypes.NET.Generators" or "MonadicTypes.NET.Analyzers" => NoDependencies,
        "MonadicTypes.NET.Errors" or "MonadicTypes.NET.Async" or "MonadicTypes.NET.Collections"
            or "MonadicTypes.NET.Linq" or "MonadicTypes.NET.Effects" or "MonadicTypes.NET.Testing" => CoreOnly,
        "MonadicTypes.NET.Diagnostics" or "MonadicTypes.NET.AspNetCore" => ErrorsAndCore,
        "MonadicTypes.NET.AspNetCore.OpenApi" => OpenApiDependencies,
        _ => throw new ArgumentOutOfRangeException(nameof(packageId)),
    };

    private static int VerifyDependencies(ZipArchive archive, string packageId)
    {
        if (archive.GetEntry($"{packageId}.nuspec") is not { } entry)
        {
            return Fail($"{packageId} does not contain its Nuspec.");
        }

        using Stream stream = entry.Open();
        using MemoryStream copy = new();
        stream.CopyTo(copy);
        return FindUnlistedDependency(copy.GetBuffer().AsSpan(0, checked((int)copy.Length)), packageId) is { } unlisted
            ? Fail($"{packageId} depends on {unlisted}, which its package boundary does not allow.")
            : 0;
    }

    /// <summary>
    /// The first dependency, in any target-framework group of <paramref name="nuspec"/>, that the package
    /// boundary of <paramref name="packageId"/> does not allow; <see langword="null"/> when every one is allowed.
    /// </summary>
    /// <param name="nuspec">The nuspec's UTF-8 bytes.</param>
    /// <param name="packageId">The package whose boundary the dependencies are checked against.</param>
    /// <returns>The first disallowed dependency id, or <see langword="null"/>.</returns>
    internal static string? FindUnlistedDependency(ReadOnlySpan<byte> nuspec, string packageId)
    {
        string[] allowed = AllowedDependencies(packageId);
        ReadOnlySpan<byte> marker = "<dependency"u8;
        while (nuspec.IndexOf(marker) is >= 0 and var markerOffset)
        {
            nuspec = nuspec[(markerOffset + marker.Length)..];
            int tagEnd = nuspec.IndexOf((byte)'>');
            if (tagEnd < 0)
            {
                return "an unterminated dependency element";
            }

            // "<dependencies>" shares the marker and carries no id.
            ReadOnlySpan<byte> id = ReadXmlAttribute(nuspec[..tagEnd], "id"u8);
            if (!id.IsEmpty && !IsAllowed(allowed, id))
            {
                return Encoding.UTF8.GetString(id);
            }

            nuspec = nuspec[(tagEnd + 1)..];
        }

        return null;
    }

    private static bool IsAllowed(string[] allowed, ReadOnlySpan<byte> id)
    {
        foreach (string candidate in allowed)
        {
            if (Ascii.Equals(id, candidate))
            {
                return true;
            }
        }

        return false;
    }

    private static int VerifyAnalyzerPackage(ZipArchive archive, string packageId, string assembly)
    {
        string? missing = RoslynVersions.FirstOrDefault(roslyn =>
            archive.GetEntry($"analyzers/dotnet/roslyn{roslyn}/cs/{assembly}.dll") is null
            || archive.GetEntry($"analyzers/dotnet/roslyn{roslyn}/cs/{assembly}.pdb") is null);
        return missing switch
        {
            not null => Fail($"{packageId} does not contain its Roslyn {missing} analyzer assembly and portable PDB."),
            _ when archive.Entries.Any(static entry => entry.FullName.StartsWith("lib/", StringComparison.Ordinal)) =>
                Fail($"{packageId} exposes an unintended runtime library."),
            _ => VerifyNoUnversionedAnalyzers(archive, packageId),
        };
    }

    /// <summary>
    /// A compiler loads an unversioned analyzers/dotnet/cs asset alongside the versioned folder it
    /// selects, so a stray copy would run twice or against the wrong Roslyn.
    /// </summary>
    /// <param name="archive">Package archive to inspect.</param>
    /// <param name="packageId">Package identifier used in the failure message.</param>
    private static int VerifyNoUnversionedAnalyzers(ZipArchive archive, string packageId)
    {
        ZipArchiveEntry? stray = archive.Entries.FirstOrDefault(static entry =>
            entry.FullName.StartsWith("analyzers/dotnet/cs/", StringComparison.Ordinal));
        return stray is null
            ? 0
            : Fail($"{packageId} contains an analyzer outside a Roslyn-versioned folder: {stray.FullName}");
    }

    private static int VerifyOpenApi(ZipArchive archive, string packageId)
    {
        int assemblyResult = VerifyRuntimeAssembly(archive, packageId);
        if (assemblyResult != 0)
        {
            return assemblyResult;
        }

        string? missing = RoslynVersions.FirstOrDefault(roslyn =>
            archive.GetEntry($"analyzers/dotnet/roslyn{roslyn}/cs/MonadicTypes.AspNetCore.OpenApi.Analyzers.dll") is null);
        if (missing is not null)
        {
            return Fail($"{packageId} does not contain its Roslyn {missing} analyzer.");
        }

        if (archive.GetEntry("buildTransitive/MonadicTypes.NET.AspNetCore.OpenApi.targets") is null)
        {
            return Fail($"{packageId} does not contain its reflection-boundary target.");
        }

        int unversioned = VerifyNoUnversionedAnalyzers(archive, packageId);
        if (unversioned != 0)
        {
            return unversioned;
        }

        if (archive.Entries.Any(static entry => entry.FullName.EndsWith(
            "Microsoft.AspNetCore.OpenApi.SourceGenerators.dll",
            StringComparison.Ordinal)))
        {
            return Fail($"{packageId} contains the opt-in Microsoft XML-comment generator.");
        }

        if (archive.GetEntry($"{packageId}.nuspec") is not { } nuspec)
        {
            return Fail($"{packageId} does not contain its Nuspec.");
        }

        using Stream stream = nuspec.Open();
        return HasOpenApiAnalyzerExclusion(stream, RuntimeFrameworks.Length)
            ? 0
            : Fail($"{packageId} does not exclude the Microsoft XML-comment analyzer transitively.");
    }

    /// <summary>
    /// Each target framework's dependency group names Microsoft.AspNetCore.OpenApi separately, and
    /// every one of them must exclude the analyzer; one group missing it reintroduces the generator.
    /// </summary>
    /// <param name="stream">Nuspec content to read.</param>
    /// <param name="expectedDependencies">Number of target-framework dependency groups that must each exclude the analyzer.</param>
    internal static bool HasOpenApiAnalyzerExclusion(Stream stream, int expectedDependencies)
    {
        const int InitialCapacity = 4096;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(InitialCapacity);
        int length = 0;
        try
        {
            while (true)
            {
                if (length == buffer.Length)
                {
                    byte[] larger = ArrayPool<byte>.Shared.Rent(checked(buffer.Length * 2));
                    buffer.AsSpan(0, length).CopyTo(larger);
                    ArrayPool<byte>.Shared.Return(buffer);
                    buffer = larger;
                }

                int read = stream.Read(buffer, length, buffer.Length - length);
                if (read == 0)
                {
                    break;
                }

                length += read;
            }

            ReadOnlySpan<byte> xml = buffer.AsSpan(0, length);
            ReadOnlySpan<byte> marker = "<dependency"u8;
            int excluded = 0;
            while (xml.IndexOf(marker) is >= 0 and var markerOffset)
            {
                xml = xml[(markerOffset + marker.Length)..];
                int tagEnd = xml.IndexOf((byte)'>');
                if (tagEnd < 0)
                {
                    return false;
                }

                ReadOnlySpan<byte> tag = xml[..tagEnd];
                ReadOnlySpan<byte> id = ReadXmlAttribute(tag, "id"u8);
                if (id.SequenceEqual("Microsoft.AspNetCore.OpenApi"u8))
                {
                    if (!ContainsAnalyzersIgnoreCase(ReadXmlAttribute(tag, "exclude"u8)))
                    {
                        return false;
                    }

                    excluded++;
                }

                xml = xml[(tagEnd + 1)..];
            }

            return excluded == expectedDependencies;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    internal static ReadOnlySpan<byte> ReadXmlAttribute(
        ReadOnlySpan<byte> tag,
        ReadOnlySpan<byte> name)
    {
        while (tag.IndexOf(name) is >= 0 and var nameOffset)
        {
            bool validStart = nameOffset is 0 || XmlWhitespace.Contains(tag[nameOffset - 1]);
            tag = tag[(nameOffset + name.Length)..];
            int next = tag.IndexOfAnyExcept(XmlWhitespace);
            if (validStart && next >= 0 && tag[next] is (byte)'=')
            {
                ReadOnlySpan<byte> value = tag[(next + 1)..];
                int start = value.IndexOfAnyExcept(XmlWhitespace);
                value = start < 0 ? [] : value[start..];
                if (value is not [(byte)'\"' or (byte)'\'', ..])
                {
                    return [];
                }

                byte quote = value[0];
                value = value[1..];
                int end = value.IndexOf(quote);
                return end < 0 ? [] : value[..end];
            }
        }

        return [];
    }

    internal static bool ContainsAnalyzersIgnoreCase(ReadOnlySpan<byte> value)
    {
        const int Length = 9;
        while (value.Length >= Length)
        {
            int offset = value.IndexOfAny(AnalyzerStarts);
            if (offset < 0 || value.Length - offset < Length)
            {
                return false;
            }

            ReadOnlySpan<byte> candidate = value[offset..];
            ulong lower8 = BinaryPrimitives.ReadUInt64LittleEndian(candidate) | AsciiLowerMask8;
            bool completeToken = (offset is 0 || IsAssetSeparator(value[offset - 1]))
                && (candidate.Length == Length || IsAssetSeparator(candidate[Length]));
            if (completeToken
                && lower8 == AnalyzerLower8
                && (candidate[8] | 0x20) == 's')
            {
                return true;
            }

            value = candidate[1..];
        }

        return false;
    }

    private static bool IsAssetSeparator(byte value) => value is
        (byte)';' or (byte)',' or (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n';

    private static int VerifyRuntimeAssembly(ZipArchive archive, string packageId)
    {
        string assembly = packageId switch
        {
            "MonadicTypes.NET" => "MonadicTypes",
            "MonadicTypes.NET.Errors" => "MonadicTypes.Errors",
            "MonadicTypes.NET.Async" => "MonadicTypes.Async",
            "MonadicTypes.NET.Collections" => "MonadicTypes.Collections",
            "MonadicTypes.NET.Linq" => "MonadicTypes.Linq",
            "MonadicTypes.NET.Effects" => "MonadicTypes.Effects",
            "MonadicTypes.NET.Diagnostics" => "MonadicTypes.Diagnostics",
            "MonadicTypes.NET.AspNetCore" => "MonadicTypes.AspNetCore",
            "MonadicTypes.NET.AspNetCore.OpenApi" => "MonadicTypes.AspNetCore.OpenApi",
            "MonadicTypes.NET.Testing" => "MonadicTypes.Testing",
            _ => throw new ArgumentOutOfRangeException(nameof(packageId)),
        };
        string? missing = RuntimeFrameworks.FirstOrDefault(framework =>
            archive.GetEntry($"lib/{framework}/{assembly}.dll") is null);
        return missing is null
            ? 0
            : Fail($"{packageId} does not contain lib/{missing}/{assembly}.dll.");
    }

    private static int RequireEntry(ZipArchive archive, string packageId, string required) =>
        archive.GetEntry(required) is null
            ? Fail($"{packageId} does not contain {required}.")
            : 0;

    private static string ResolveOutput(string repositoryRoot, string? suppliedOutput)
    {
        string artifacts = Path.GetFullPath(Path.Combine(repositoryRoot, "artifacts"));
        string output = Path.GetFullPath(Path.Combine(repositoryRoot, suppliedOutput ?? "artifacts/packages"));
        StringComparison comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        return !output.StartsWith(artifacts, comparison)
            || output.Length <= artifacts.Length
            || !IsDirectorySeparator(output[artifacts.Length])
            ? throw new ArgumentException(
                "Package output must be under the repository artifacts directory.",
                nameof(suppliedOutput))
            : output;
    }

    private static bool IsDirectorySeparator(char value) =>
        value is '/' || (OperatingSystem.IsWindows() && value is '\\');

    private static void ResetDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }

        Directory.CreateDirectory(path);
    }

    private static int RunPack(
        string repositoryRoot,
        string output,
        string version)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = DotNetHost,
                WorkingDirectory = repositoryRoot,
                UseShellExecute = false,
            },
        };
        process.StartInfo.ArgumentList.Add("msbuild");
        process.StartInfo.ArgumentList.Add("eng/Pack.proj");
        process.StartInfo.ArgumentList.Add("-t:Pack");
        process.StartInfo.ArgumentList.Add("-m");
        process.StartInfo.ArgumentList.Add("-nr:false");
        process.StartInfo.ArgumentList.Add("-p:Configuration=Release");
        process.StartInfo.ArgumentList.Add($"-p:PackageOutputPath={output}");
        process.StartInfo.ArgumentList.Add($"-p:Version={version}");

        _ = process.Start();
        process.WaitForExit();
        return process.ExitCode;
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }

    private static string FindRepositoryRoot(string startPath)
    {
        if (File.Exists(Path.Combine(startPath, "MonadicTypes.slnx")))
        {
            return startPath;
        }

        for (DirectoryInfo? directory = new(startPath); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MonadicTypes.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Could not locate the repository root.");
    }
}
