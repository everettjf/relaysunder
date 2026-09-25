// Program.cs — 运行 Roslyn 架构边界与违规夹具检查。
// 学习顺序：tests/README.md → tests/ArchitectureChecks/ArchitectureChecks.csproj → 当前入口。
// 使用方式：运行项目并传入仓库根目录；先检查规则夹具，再检查 Debug 和 Production 的语义边界。
// 阅读入口：文件中的顶层执行流程。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Xml.Linq;

var root=Path.GetFullPath(args.FirstOrDefault()??Path.Combine(AppContext.BaseDirectory,"../../../../../"));
var platform=((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
var references=platform.Select(p=>MetadataReference.CreateFromFile(p)).ToList();
var version=XDocument.Load(Path.Combine(root,"RA7.csproj")).Root!.Attribute("Sdk")!.Value.Split('/')[1];
var packages=Environment.GetEnvironmentVariable("NUGET_PACKAGES")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".nuget","packages");
var godot=Path.Combine(packages,"godotsharp",version,"lib","net8.0","GodotSharp.dll");
if(!File.Exists(godot))throw new FileNotFoundException("Build RA7.csproj first to restore its Godot references.",godot);
references.Add(MetadataReference.CreateFromFile(godot));
var options=new CSharpParseOptions(LanguageVersion.Latest,preprocessorSymbols:new[]{"DIAGNOSTICS"});
SyntaxTree Parse(string path,string source)=>CSharpSyntaxTree.ParseText(source,options,path:path.Replace('\\','/'));
string Layer(string path)
{
    path=path.Replace('\\','/');
    if(path.Contains("Scripts/Core/")||path.Contains("Scripts/Simulation/")||path.EndsWith("Scripts/Simulation.cs"))return "Domain";
    if(path.EndsWith("Scripts/Main.cs")||path.Contains("Scripts/Presentation/"))return "Presentation";
    foreach(var layer in new[]{"Application","Infrastructure","Diagnostics","Replay","Bootstrap"})
        if(path.Contains("Scripts/"+layer+"/"))return layer;
    return "External";
}
string Owner(ISymbol symbol)
{
    if(symbol is IAliasSymbol alias)symbol=alias.Target;
    if(symbol is INamedTypeSymbol type)
    {
        if(type.Name=="Simulation"&&type.ContainingNamespace.ToDisplayString()=="SignalFront")return "Domain";
        if(type.Name=="Main"&&type.ContainingNamespace.ToDisplayString()=="SignalFront")return "Presentation";
    }
    return symbol.DeclaringSyntaxReferences.Select(r=>Layer(r.SyntaxTree.FilePath)).FirstOrDefault()??"External";
}
bool IsGodotNode(ISymbol symbol)
{
    var type=symbol as INamedTypeSymbol??symbol.ContainingType;
    for(;type!=null;type=type.BaseType)
        if(type.Name=="Node"&&type.ContainingNamespace.ToDisplayString()=="Godot")return true;
    return false;
}
List<string> Check(IEnumerable<SyntaxTree> input,bool requireResolved=false)
{
    var trees=input.ToArray();
    var compilation=CSharpCompilation.Create("BoundaryInspection",trees,references,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    var errors=new HashSet<string>();
    if(requireResolved)
        foreach(var diagnostic in compilation.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error))
            errors.Add("Unresolved compilation: "+diagnostic);

    foreach(var tree in trees)
    {
        string from=Layer(tree.FilePath);
        if(from is not ("Domain" or "Application" or "Infrastructure" or "Replay"))continue;
        var model=compilation.GetSemanticModel(tree,ignoreAccessibility:true);
        foreach(var name in tree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>())
        {
            var info=model.GetSymbolInfo(name);
            var symbols=info.Symbol is {} found?new[]{found}:info.CandidateSymbols.ToArray();
            foreach(var symbol in symbols)
            {
                if(symbol is INamespaceSymbol||symbol is IAliasSymbol {Target:INamespaceSymbol})continue;
                string to=Owner(symbol);
                bool illegal=from=="Domain"&&(to is "Application" or "Infrastructure" or "Presentation" or "Diagnostics" or "Replay" or "Bootstrap");
                illegal|=(from is "Application" or "Infrastructure" or "Replay")&&to=="Presentation";
                illegal|=from=="Application"&&to=="Infrastructure";
                illegal|=symbol.Name=="MutableUnits"&&symbol.ContainingType?.Name=="Simulation"&&
                    from!="Domain"&&!tree.FilePath.Replace('\\','/').Contains("Scripts/Application/Training/");
                illegal|=(from is "Application" or "Domain")&&IsGodotNode(symbol);
                var api=(symbol as INamedTypeSymbol??symbol.ContainingType)?.ToDisplayString();
                illegal|=from=="Domain"&&(api is "System.IO.File" or "System.IO.Directory" or "System.Net.Http.HttpClient" or "System.Net.HttpListener" or "Godot.GD" or "Godot.ResourceLoader");
                if(illegal)errors.Add($"{tree.FilePath}:{name.GetLocation().GetLineSpan().StartLinePosition.Line+1}: {from} references {symbol.ToDisplayString()} ({to})");
            }
        }
    }
    return errors.Order().ToList();
}
// Regression fixtures check semantic resolution, including aliases, qualified names and partial types.
var fixtures=new[]{
    ("alias transport", "Scripts/Core/Bad.cs", "using X=SignalFront.Codec; namespace SignalFront; class Rule { void Run(){X.Save();} }", "Scripts/Infrastructure/Codec.cs", "namespace SignalFront; class Codec { public static void Save(){} }",true),
    ("application transport", "Scripts/Application/Bad.cs", "namespace SignalFront; class Runner { Codec codec=new(); }", "Scripts/Infrastructure/Codec.cs", "namespace SignalFront; class Codec {}",true),
    ("qualified UI", "Scripts/Application/Bad.cs", "namespace SignalFront; class Runner { SignalFront.Main view=null!; }", "Scripts/Presentation/View.cs", "namespace SignalFront; partial class Main {}",true),
    ("domain orchestration", "Scripts/Simulation/Bad.cs", "namespace SignalFront; class Rule { Runner runner=null!; }", "Scripts/Application/Runner.cs", "namespace SignalFront; class Runner {}",true),
    ("UI control alias", "Scripts/Application/Bad.cs", "using C=Godot.Control; class Runner { C view=null!; }", "External.cs", "",true),
    ("filesystem alias", "Scripts/Core/Bad.cs", "using F=System.IO.File; class Rule { bool Read()=>F.Exists(\"x\"); }", "External.cs", "",true),
    ("domain Node", "Scripts/Core/Bad.cs", "class Rule { Godot.Node node=null!; }", "External.cs", "",true),
    ("ordinary Label member", "Scripts/Application/Good.cs", "namespace SignalFront; record Candidate(string Label);", "Scripts/Core/Good.cs", "namespace SignalFront; record Value(int Count);",false),
    ("allowed domain query", "Scripts/Application/Good.cs", "namespace SignalFront; class Runner { Value Read()=>new(1); }", "Scripts/Core/Good.cs", "namespace SignalFront; record Value(int Count);",false)
};
foreach(var (label,path,source,otherPath,otherSource,expected) in fixtures)
    if((Check(new[]{Parse(path,source),Parse(otherPath,otherSource)}).Count>0)!=expected)throw new Exception("Boundary fixture failed: "+label+"\n"+string.Join("\n",Check(new[]{Parse(path,source),Parse(otherPath,otherSource)})));
Console.WriteLine($"ARCHITECTURE_RULE_TESTS_OK {fixtures.Length}");
foreach(bool diagnostics in new[]{true,false})
{
    var parseOptions=new CSharpParseOptions(LanguageVersion.Latest,
        preprocessorSymbols:diagnostics?new[]{"DIAGNOSTICS"}:Array.Empty<string>());
    var sources=Directory.EnumerateFiles(Path.Combine(root,"Scripts"),"*.cs",SearchOption.AllDirectories)
        .Where(p=>diagnostics?!p.EndsWith("ProductionStartup.cs"):!p.Replace('\\','/').Contains("/Diagnostics/"))
        .Select(p=>CSharpSyntaxTree.ParseText(File.ReadAllText(p),parseOptions,path:Path.GetRelativePath(root,p).Replace('\\','/'))).ToArray();
    var violations=Check(sources,requireResolved:true);
    foreach(var violation in violations)Console.Error.WriteLine(violation);
    if(violations.Count>0)return 1;
    Console.WriteLine($"ARCHITECTURE_SEMANTIC_OK {(diagnostics?"Debug":"Production")} {sources.Length} C# sources; resolved symbols and layer dependencies");
}
return 0;
