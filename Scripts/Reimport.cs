#:package Markwardt.ScriptUtilities@0.2.0
#:property TreatWarningsAsErrors=true

// Clears Godot's imported-asset and shader caches and forces a full reimport. Run this if the
// local .godot/ cache ever looks stale or corrupted. File-based app (dotnet run) - run from the
// repo root, e.g. `dotnet run --file Scripts/Reimport.cs`.

using Markwardt.ScriptUtilities;

Script.Delete(".godot/imported");
Script.Delete(".godot/shader_cache");
(await Script.Run("godot", "--headless", "--import")).Verify();
