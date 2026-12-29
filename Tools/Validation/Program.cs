using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

string root = Path.GetFullPath(args.Length == 0 ? "Assets" : args[0]);
var options = new CSharpParseOptions(LanguageVersion.CSharp6);
int files = 0, errors = 0;
foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
{
    if (file.Contains(Path.DirectorySeparatorChar + "Library" + Path.DirectorySeparatorChar)) continue;
    files++;
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, file);
    foreach (Diagnostic diagnostic in tree.GetDiagnostics())
        if (diagnostic.Severity == DiagnosticSeverity.Error)
        {
            Console.Error.WriteLine(diagnostic);
            errors++;
        }
}
Console.WriteLine($"C# 6 syntax: {files} files, {errors} errors");
return errors == 0 ? 0 : 1;
