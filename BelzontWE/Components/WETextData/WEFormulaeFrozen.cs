using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Runtime enableable tag: formulae eval skipped while enabled (PSL). Non-serializable.
    /// Unfreeze = disable; freeze after successful eval when update-group buffer is non-empty (later tasks).
    /// </summary>
    public struct WEFormulaeFrozen : IComponentData, IEnableableComponent
    {
    }
}
