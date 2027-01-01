# CS1_CityCheck

A mod for Cities: Skylines 1 that finds what is wrong in a city: missing assets, restless nodes, damaged roads, cut off buildings, missing connections and more. It lists every place, flies to it, and repairs what it can when you say so.

[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865351540)

![CityCheck](workshop/PreviewImage.png)

## What is here

This is the source code of version 1.1.3, the same that comes with the mod on the Workshop.

| Folder | What it holds |
| --- | --- |
| `src/CityCheck` | The mod, in C# 3 |
| `tests` | What checks the mod, run by `test.ps1`. Some of it plays the mod in Unity and needs more than the game |
| `workshop` | What belongs to the Workshop page. `WORKSHOP.txt` has the text of the page |

Almost every file begins by telling what it is for. Good places to start: `Controller.cs` ties the parts together, `Scan.cs`, `RoadChecks.cs` and `BuildingChecks.cs` look through the city, and `Fixes.cs` and `Repairs.cs` put things right.

## Build it

You need the game and the C# compiler from .NET Framework 3.5.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

If the game is not in `C:\Program Files (x86)\Steam`, add `-Game` with the path to the folder `Cities_Skylines`.

To use your own build, close the game and copy `bin\CS1_CityCheck\CS1_CityCheck.dll` to `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\CS1_CityCheck`. Then turn the copy from the Workshop off in Content Manager.

## How it was made

Most of the code was written with AI (Claude).

The ideas come from older mods: Broken Nodes Detector by krzychu124, Network Detective by kian.zarrin and PO AidBox by Nyoko. Their code is not used.

If something here needs credit and does not have it, please open an issue.
