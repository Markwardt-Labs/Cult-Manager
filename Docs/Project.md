# Project

Documentation for this repository's own tooling and workflow.

## Scripts

`Scripts/` holds file-based C# apps (`dotnet run --file Scripts/<Name>.cs`, from the root; without `--file`, the project in the root is run instead). Only what a developer runs by hand is in the folder itself.

- `Scripts/Run.cs` - imports assets and starts the game.
- `Scripts/Reimport.cs` - rebuilds a stale `.godot/` cache.
- `Scripts/Publish.cs` - cuts a release (see Publishing below). A manual, human-only action.
- `Scripts/Generate*.cs` - regenerate the art and sound under `Assets/`.

## Publishing

Run `Scripts/Publish.cs` locally to cut a release:

1. It prompts for the version to publish (e.g. `1.2.3`).
2. It creates the GitHub Release (and its underlying tag) for that version locally via `gh release
   create` - done locally because a repo ruleset blocks the default `GITHUB_TOKEN` from creating tags.
3. It dispatches `build.yml`'s `workflow_dispatch` trigger with the version as input. The workflow
   verifies the dispatcher has Admin permission on the repo, refuses to run from anything but `main`,
   exports and zips Windows and Linux builds via Godot's own export system, and uploads them as
   release assets.
4. It waits for that run to finish, rolling the release/tag back if the workflow fails, so a failed
   publish never leaves one behind. If it can't confirm the run happened at all, it leaves the release
   in place instead, rather than risk deleting one that's still running.

## Workflows

- `.github/workflows/build.yml` - builds, verifies formatting (`dotnet format --verify-no-changes`,
  never applies fixes), and runs tests on every push/PR to `main`; its `publish` job (see Publishing
  above) only runs on `workflow_dispatch`, gated on the dispatcher having Admin permission on the repo
  and the run being on `main`.

## Screenshot tour

Debug builds accept `-- --tour=<folder>`, which walks through the game saving screenshots, for checking visuals on a virtual display. Each check prints `Tour: ok` or `Tour: FAILED`. It ends by deleting its save and closing the window, so `save.json` should be in the folder afterwards.
