using SelfStudyL09.Task4.Example.Generated;

namespace SelfStudyL09.Task4.Example.Runtime;

public static class OrderRuntimeExtensions
{
    public static bool CanReachShipping(this GeneratedOrderRuntime runtime)
    {
        var paid = runtime.Next("Created", "pay");
        var shipped = runtime.Next(paid, "ship");
        return shipped == "Shipped";
    }
}
