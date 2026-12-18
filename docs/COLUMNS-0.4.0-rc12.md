# Columns in wide windows (0.4.0-rc12)

Brio's main window used to stretch one column. Now its sections wrap into more columns as the window gets wider.

- **Scene:** the list and its buttons stay in the first column. The sections of the selected item (Appearance, Posing and
  so on) fill the columns beside it, then the space below the list.
- **Portrait Light:** its cards spread the same way. The main buttons stay across the bottom.
- **Undocked entity window:** its sections wrap too.

A column is added for about every 320 pixels, times Dalamud's UI scale, up to six. Each section goes to the shortest
column so far. It stays in that column when you open or close sections; selecting something else or changing the number of
columns lays them out again. The first column keeps its width whatever is selected. Both windows can now be up to 2400
wide (they stopped at 1200).

A window with room for one column looks as before.

## How it works

`ColumnFlow` (PortraitLight.Core) decides the number of columns and the placement. `SectionFlow`
(`src/BrioExtension/Ui`) draws them in an ImGui table and keeps the contents' ids, so a section stays collapsed when the
window changes width. Two Brio controls that measured the whole window now measure their column.

## Evidence

Offline checks cover the placement. Stand-in Scene sections and the real Portrait Light tab were rendered outside the
game at widths from 390 to 1500, including collapsing a section and then narrowing the window. Not tested in game with
Brio's real sections.
