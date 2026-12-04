#:package Markwardt.ScriptUtilities@0.2.0
#:property TreatWarningsAsErrors=true

// Builds the project, makes sure Godot's asset/UID cache is up to date (a headless launch skips
// the editor's own scan, so a resource loaded before .godot/ is rebuilt fails outright), then
// launches the game. File-based app (dotnet run) - run from the repo root, e.g. `dotnet run --file
// Scripts/Run.cs`.

using Markwardt.ScriptUtilities;

(await Script.Run("dotnet", "build")).Verify();
(await Script.Run("godot", "--headless", "--import")).Verify();
(await Script.Run("godot")).Verify();
