# BrushSizeSlider

A Paint.NET 5.2+ plugin that adds a brush size slider to the toolbar, right after the "Brush size" combobox, kept in sync both ways.

- Logarithmic scale from 1 to 2000 (fine control on small sizes), integer values.
- Mouse wheel over the slider: about ±10% per notch; Ctrl + wheel: ±1.
- Stays in sync with the combobox, the ± buttons, the `[` `]` shortcuts, etc.
- Shows and hides together with the combobox depending on the active tool.

## How it works

At startup, Paint.NET instantiates every FileType plugin factory. This plugin provides one that declares **no** file types (so it shows up nowhere in the UI) and uses it to start the injection:

1. wait for the main window to exist;
2. find the toolbar containing the item named `brushSizeComboBox`;
3. insert the slider right after `brushSizeIncButton`;
4. sync the slider with the combobox **text** (Paint.NET takes care of validating the value and updating its internal setting).

No Paint.NET file is modified and no internal type is used: only the public WinForms API and the `brushSizeComboBox` name matter. If an update breaks that, the slider simply doesn't appear (nothing crashes). Log file: `%TEMP%\BrushSizeSlider.log`.

## Building

Requires the .NET 11 SDK and a copy of Paint.NET to reference (by default `..\..\paint.net.5.2.1.portable.x64`, configurable through `PdnDir`):

```
dotnet build src/BrushSizeSlider -c Release -p:PdnDir="C:\Program Files\Paint.NET"
```

## Installing

Copy `BrushSizeSlider.dll` into:

- installed version: `Documents\paint.net App Files\FileTypes\` (survives updates);
- portable version: the `FileTypes\` folder next to `paintdotnet.exe`.

Then restart Paint.NET.
