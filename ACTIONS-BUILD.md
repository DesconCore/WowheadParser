# Build WowheadParser on GitHub (GitHub Actions)

GitHub lends a Windows computer, compiles WowheadParser there
(`WowHeadParser\WowHeadParser.csproj`, .NET Framework 4.7.2,
Release, Any CPU), packages the ready-to-use program
(`WowHeadParser.exe`, `WowHeadParser.exe.config` and
`Newtonsoft.Json.dll`) into one zip, and gives it back to
download. Nothing is compiled on your PC and Visual Studio is
not needed to get a fresh build.

## What is in this change

- `.github/workflows/build-wowheadparser.yml` — the workflow.
- `ACTIONS-BUILD.md` — this file.
- `README.md` — build badge plus a note about this workflow.

## Option 1: build and download (artifact)

1. On GitHub, open the repository > **Actions** tab >
   **Build WowheadParser** > **Run workflow**.
2. Leave the **tag** field empty and press **Run workflow**.
3. Wait for the run to finish green, open it and download the
   **WowheadParser-package** artifact at the bottom of the run
   page. Inside it is `WowheadParser-<date>-<commit>.zip` plus a
   `.sha256.txt` checksum file.
4. Extract the `WowheadParser` folder anywhere and run
   `WowHeadParser.exe`. Generated SQL is saved in the `SQL`
   folder beside the exe.

The artifact is kept for **30 days**, then GitHub deletes it.
Downloading an artifact requires being logged in to GitHub
(a free account is enough), even in a public repository.

## Option 2: publish a Release

Either:

- Run the workflow manually and fill in the **tag** field, for
  example `v1.0.0`; or
- Push a version tag such as `v1.0.0` to the repository.

The build then also creates a GitHub **Release** with that tag
and attaches `WowheadParser-<tag>.zip` (plus its checksum), so
anyone can download the ready-made program from the
repository's **Releases** page — no GitHub login needed for
release downloads. Running it again with the same tag replaces
the release assets instead of failing. Only tag versions you
really want to publish.

Normal pushes to `master` never start this build.

## What the workflow does, step by step

1. Checks out the repository on a Windows runner.
2. Builds `WowHeadParser\WowHeadParser.csproj` in Release with
   MSBuild. No NuGet restore: `Newtonsoft.Json.dll` is
   referenced directly from the project folder.
3. Verifies `WowHeadParser\bin\Release\WowHeadParser.exe`
   exists and is not empty, and lists the build output.
4. Copies the build output into a staging `WowheadParser`
   folder, excluding `*.pdb` debug symbols and logs. If
   `Newtonsoft.Json.dll` or `WowHeadParser.exe.config` is
   missing from the output, it is copied from the project
   folder / `App.config`. `README.md` and `LICENSE` are
   included when present.
5. Verifies the package is complete: `WowHeadParser.exe`,
   `WowHeadParser.exe.config` and `Newtonsoft.Json.dll`. If
   anything is missing, the run fails and says what.
6. Zips the folder, computes its SHA256, and uploads it as the
   **WowheadParser-package** artifact.
7. Only when a tag was given: a second job (the only one with
   write permission) downloads that artifact and creates or
   updates the GitHub Release with the zip attached.

## Honest limits

- **It is not proven until a run finishes green and the
  downloaded package is tested on Windows** (open the program,
  parse a creature/item/object and check the generated SQL).
- The build only compiles the code already published in this
  repository; uncommitted local changes are not included.
- The program still needs Windows with .NET Framework 4.7.2 to
  run, and internet access to read Wowhead.
