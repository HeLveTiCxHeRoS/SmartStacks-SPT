namespace SmartStacks;

public sealed class StackConfiguration
{
    public bool Enabled { get; init; } = true;
    public bool DebugLogging { get; init; }
    public double GlobalMultiplier { get; init; } = 1.0;
    public List<StackCategory> Categories { get; init; } = [];
    public List<StackEntry> CustomItems { get; init; } = [];
}

public sealed class StackCategory
{
    public string Name { get; init; } = "";
    public bool Enabled { get; init; } = true;
    public List<StackEntry> Items { get; init; } = [];
}

public sealed class StackEntry
{
    public string TemplateId { get; init; } = "";
    public string Name { get; init; } = "";
    public bool Enabled { get; init; } = true;
    public int StackSize { get; init; }
}
