public class ResourceChangedSignal
{
    public readonly Resource Source;
    public readonly string Resource;
    public readonly int CurrentValue;
    public readonly int MaxValue;

    public ResourceChangedSignal(Resource source, string resource, int currentValue, int maxValue)
    {
        Source = source;
        Resource = resource;
        CurrentValue = currentValue;
        MaxValue = maxValue;
    }
}