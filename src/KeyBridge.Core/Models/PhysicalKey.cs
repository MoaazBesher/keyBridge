namespace KeyBridge.Core.Models;

/// <summary>
/// Represents a physical key press on a standard keyboard using its Windows virtual-key code and Shift state.
/// </summary>
public readonly record struct PhysicalKey(ushort VirtualKey, bool Shift);
