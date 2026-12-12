namespace ColorPicker.Maui.Enums
{
    /// <summary>
    /// Identifies the source of a color selection change so synchronized picker controls can avoid feedback loops.
    /// </summary>
    internal enum SelectionOrigin
    {
        External,
        ColorPanel,
        GradientPanel,
        ActiveGradientStop,
        PalettePanel
    }
}
