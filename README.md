# .NET MAUI: a SearchHandler keeps its light colors after a change to dark

Repro for https://github.com/dotnet/maui/issues/42428.

An `AppThemeBinding` on a `SearchHandler` sets the right color once and never follows a theme change. The same binding on a `SearchBar` does.

Needs only the .NET SDK 11.0.100 ([global.json](global.json)): no workload, device or emulator. Uses Microsoft.Maui.Controls 11.0.20. All code is in [Program.cs](Program.cs). It checks the property values, not the pixels on a device.

```sh
dotnet run -c Release
```

```text
MAUI 11.0.20, .NET 11.0.0
bug: SearchHandler.TextColor | light = #000000 | after the change to dark = #000000
bug: SearchHandler.PlaceholderColor | light = #000000 | after the change to dark = #000000
bug: SearchHandler.BackgroundColor | light = #FFFFFF | after the change to dark = #FFFFFF
control: SearchBar.TextColor | light = #000000 | after the change to dark = #FFFFFF
control: SearchBar.PlaceholderColor | light = #000000 | after the change to dark = #FFFFFF
control: SearchBar.BackgroundColor | light = #FFFFFF | after the change to dark = #000000
workaround: SearchHandler.TextColor | light = #000000 | after the change to dark = #FFFFFF
```

- **Bug:** the `bug` lines should change like the `control` lines.
- **Regression:** 8.0.14 follows the theme, 8.0.20 doesn't. Try `dotnet run -c Release -p:MauiVersion=8.0.14 -- bug`.
- **Workaround:** set the colors in `Application.RequestedThemeChanged` (`WorkaroundPage` in Program.cs).
- **Possible fix:** [fix.patch](fix.patch), against dotnet/maui [`c508a27`](https://github.com/dotnet/maui/tree/c508a27bf47b0b5cdc63922c63e92fb812dc8183) (`main` on 2026-12-24), with tests.

The [workflow](.github/workflows/repro.yml) runs `bug`, `control`, `workaround` and the two .NET 8 versions. It is green only when the bug shows and the control is clean.
