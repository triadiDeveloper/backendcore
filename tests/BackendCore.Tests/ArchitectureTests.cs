using System.Xml.Linq;
using BackendCore.Domain.Organization;
using BackendCore.Application.Organization;

namespace BackendCore.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Domain_and_application_assemblies_have_no_outer_dependencies()
    {
        var domain = typeof(Company).Assembly.GetReferencedAssemblies().Select(x => x.Name!).ToArray();
        var app = typeof(CompanyService).Assembly.GetReferencedAssemblies().Select(x => x.Name!).ToArray();
        Assert.DoesNotContain(domain, x => x.StartsWith("BackendCore.", StringComparison.Ordinal));
        foreach (var reference in domain.Concat(app))
        {
            Assert.DoesNotContain("EntityFrameworkCore", reference);
            Assert.DoesNotContain("AspNetCore", reference);
            Assert.DoesNotContain("OData", reference);
            Assert.DoesNotContain("Infrastructure", reference);
            Assert.DoesNotContain("EnterpriseApi", reference);
        }
    }

    [Fact]
    public void Project_graph_has_no_cycles_or_library_to_host_reference()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "BackendCore.slnx"))) root = root.Parent;
        Assert.NotNull(root);
        var projects = new[] { "src", "hosts", "workers" }.SelectMany(folder =>
            Directory.GetFiles(Path.Combine(root.FullName, folder), "*.csproj", SearchOption.AllDirectories)).ToArray();
        var graph = projects.ToDictionary(Path.GetFullPath, p => XDocument.Load(p).Descendants("ProjectReference")
            .Select(r => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(p)!, r.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar))))
            .ToArray());
        foreach (var project in graph.Keys)
        {
            if (project.Contains($"{Path.DirectorySeparatorChar}src{Path.DirectorySeparatorChar}"))
                Assert.DoesNotContain(graph[project], p => p.Contains($"{Path.DirectorySeparatorChar}hosts{Path.DirectorySeparatorChar}"));
            Visit(project, new HashSet<string>());
        }
        void Visit(string project, HashSet<string> path)
        {
            Assert.True(path.Add(project), $"Cyclic dependency: {project}");
            foreach (var reference in graph[project]) Visit(reference, path);
            path.Remove(project);
        }
    }
}
