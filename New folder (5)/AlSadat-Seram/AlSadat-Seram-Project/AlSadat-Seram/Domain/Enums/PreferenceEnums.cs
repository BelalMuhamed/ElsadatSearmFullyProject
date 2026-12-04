namespace Domain.Enums;

/// <summary>The interface theme (screen 7, contract M1 §1.5). Stored as <c>tinyint</c>: never renumber.</summary>
public enum ThemePreference : byte
{
    /// <summary>Dark, the default.</summary>
    Dark = 1,

    /// <summary>Light.</summary>
    Light = 2,

    /// <summary>Follows the device.</summary>
    System = 3
}

/// <summary>How numbers are written (screen 7). Stored as <c>tinyint</c>: never renumber.</summary>
public enum DigitStyle : byte
{
    /// <summary>٠١٢٣, the default.</summary>
    Arabic = 1,

    /// <summary>0123.</summary>
    Latin = 2
}
