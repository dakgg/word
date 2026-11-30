# Repository Guidelines

## Project Structure & Module Organization

The repository root is `word/`; the Unity project lives in `client/`.

- `client/Assets/Scripts/Scene/`: scene and view scripts, including `LogoScene`, which extends `ViewSystem.PageView`.
- `client/Assets/Scenes/`: `GameScene` and `LogoScene`; currently only `GameScene` is enabled in build settings.
- `client/Assets/Resource/`: reusable prefabs such as `LogoPage.prefab`.
- `client/Assets/Settings/`: Universal Render Pipeline and renderer assets.
- `client/Packages/`: dependency manifest and lockfile. `com.dakgg.ui` is pinned to Git tag `0.3.0`.
- `client/ProjectSettings/`: shared Unity configuration.
- `docs/word_design/`: separate design-documentation Git submodule; follow its own contributor instructions when editing it.

## Build, Test, and Development Commands

Use Unity **6000.1.17f1**, as recorded in `client/ProjectSettings/ProjectVersion.txt`. Run commands from the repository root.

- `git submodule update --init --recursive`: fetch the design documentation.
- Open `client/` through Unity Hub, allow package resolution, then enter Play mode to run locally.
- Use Unity's **File > Build Profiles** to select a target and build. No custom command-line build method is currently checked in.
- With `UNITY_EDITOR` set to the Unity executable, run Edit Mode tests using:

```sh
"$UNITY_EDITOR" -batchmode -projectPath "$PWD/client" \
  -runTests -testPlatform EditMode -testResults /tmp/word-editmode.xml
```

Use `-testPlatform PlayMode` for runtime tests.

## Coding Style & Naming Conventions

Follow [CODING_CONVENTIONS.md](CODING_CONVENTIONS.md) and `.editorconfig` for all C# code, including tests and submodules. Use four-space indentation, Allman braces, explicit accessibility, PascalCase members, camelCase parameters/locals, `_camelCase` non-public instance fields, and `s_camelCase` non-public static fields. Always brace control-flow bodies. Apply the same convention to imported code while retaining license notices and serialization contracts. Verify formatting with the command documented in the conventions file. Commit Unity `.meta` files with their assets; move assets through Unity to preserve references.

## Testing Guidelines

Unity Test Framework `1.5.1` is installed; no project test suite or coverage threshold currently exists. Add relevant NUnit tests in `client/Assets/Tests/EditMode/` or `PlayMode/` with appropriate test assembly definitions. Name files `<Feature>Tests.cs` and describe expected behavior in test names. For scene or prefab changes, verify Play mode and check the Console for errors.

## Commit & Pull Request Guidelines

History uses short, plain summaries such as `add submodule` and `Move Unity project under client directory`; no strict prefix convention exists. Prefer descriptive imperative summaries and focused commits. PRs should explain behavior changes, link applicable issues, report validation, and include screenshots for visible changes. Update package manifests and lockfiles together. Exclude generated Unity caches, IDE files, and secrets.
