# Changelog

## [2026-12-14]

### Added

- Added `LinkSamples.ps1`, which links each local package's `Samples~` into `Assets/Samples` with directory junctions based on its `package.json`.
- Added `Assets/csc.rsp` defining `UNITY_ASTOOLS_EXPERIMENTAL` for all platforms, which enables the Asset Store Tools "Local UPM Package" upload workflow.
- Added `EZEditorGUIUtility.SplitPrefixLabelRect` and `EZEditorGUIUtility.FoldoutPropertyField`, which draw a foldout in the label area of a row while keeping its field aligned with `EditorGUILayout.PropertyField`. Synchronized to the EZEditorTools and EZProjectSettings copies.

### Changed

- Upgraded the project to Unity 2022.3.62f3, updated postprocessing to 3.4.0, recorder to 4.0.3 and timeline to 1.7.7, and removed `com.unity.ide.visualstudio`.
- Moved Asset Store Tools 12.0.6 from `Assets/AssetStoreTools` to `Packages/com.unity.asset-store-tools` as an embedded package.
- Samples are no longer imported copies: `Assets/Samples` now contains junctions to the local packages' `Samples~` and is ignored. Removed the versioned sample copies and `Assets/Samples/README.md`.
- Ignored the local packages under `Packages/ezhex1991.*/`, which are developed in their own repositories, and stopped tracking `UserSettings/EditorUserSettings.asset`.
- Updated `EZPathPointEditor` to the new `Handles.FreeMoveHandle` signature.
- Reserialized the particle bubble material with Unity 2022.3.
- Material property groups in EZUnity shader inspectors show their property counts, and texture, float and color rows now line up with standard property fields.
- `TransformExt.CopyTRSFrom` registers one full hierarchy undo at the root instead of one for every level.

### Fixed

- Fixed the nested property drawer keeping a stale target after Undo, prefab revert or script assignment, which could apply edits to the previously referenced object.
- Fixed the Shader Keywords list in EZUnity shader inspectors throwing on Unity 2021.2+ materials, which no longer serialize `m_ShaderKeywords`. Deleting a keyword now removes exactly that keyword with Undo support, and the list is split into "Valid Keywords (n)" and "Invalid Keywords (n)" groups; invalid keywords (`m_InvalidKeywords`, not declared by the current shader) can be deleted one by one or all at once.

## [2026-12-08]

### Changed

- Updated the project to Unity 2020.3.49f1 and postprocessing to 3.2.2.
- Updated the EZProjectSettings preset and asset importer settings.
- Nested editors drawn by `EZNestedEditorDrawer` now use a help box instead of extra indentation.
- Cleaned up `.gitignore` rules for packages that have moved out of `Assets/EZhex1991`.

## [2026-11-26]

### Changed

- Added the TextMeshPro package to the development project.
- Updated editor user settings.

## [2026-11-24]

### Added

- Added the EZProjectSettings Texture Importer preset sample.
- Added pre-build and post-build copy list samples for EZEditorTools.

### Changed

- Updated Bundle Builder samples to use folder references and the current output settings.
- Updated Player Builder sample copy list references.
- Removed the generated `Assets/Resources/files.txt` and its metadata file.
- Updated Unity package and project settings files.

## [2026-11-20]

### Added

- Added `Assets/Samples/README.md` to document the source Package and version of each imported sample.
- Added a root changelog for EZUnity project structure and migration history.

### Changed

- Updated the Custom Assets documentation to use the actual EZUnity collection asset menu paths.
- Clarified the relationship between EZUnity samples and the `Samples~` directories in independent Packages.
- Removed compatibility branches for Unity versions before 2020.3.
- Added an English project README.
- Declared the intentional `Renderer` member hiding in `EZWobblingLiquid` to remove the compiler warning.
