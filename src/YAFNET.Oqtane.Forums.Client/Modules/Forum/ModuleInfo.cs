using Oqtane.Models;
using Oqtane.Modules;

namespace YAF.OqtaneForums.Modules.Forum;

/// <summary>
/// The definition of the forum module, Oqtane finds it at startup.
/// </summary>
public class ModuleInfo : IModule
{
    /// <inheritdoc />
    public ModuleDefinition ModuleDefinition => new()
    {
        Name = "YAF.NET Forum",
        Description = "Links to the YAF.NET forum of this site",
        Categories = "Common",
        Version = "0.1.0"
    };
}
