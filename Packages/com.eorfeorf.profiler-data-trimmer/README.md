# Profiler Data Trimmer

[Japanese](README-ja.md)

An Editor-only Unity package that adds an interactive frame-range editing mode
to the Unity Profiler. Select a range on the Profiler chart and keep only those
frames in the currently loaded capture.

> [!IMPORTANT]
> Version 1.0.0 is tested with Unity 6000.3.20f1. The package accesses
> undocumented, non-public Unity Editor and Profiler APIs through reflection.
> Unity does not guarantee these APIs, and any Editor update, including a patch
> release, can break the package or change its behavior. This is an independent
> third-party project and is not affiliated with, endorsed by, or supported by
> Unity Technologies. Review the Unity terms that apply to you before use, and
> keep the original `.data` capture when the data matters.

## Requirements

- Unity 6000.3.20f1 or a later 6000.3 patch release
- Unity Editor (the package has no runtime/player component)

## Installation

To follow the latest scripts on the `main` branch, in Unity Package Manager
choose **Add package from git URL** and enter:

```text
https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=Packages/com.eorfeorf.profiler-data-trimmer#main
```

The `path` value is relative to the repository root and points to the folder
that contains the package's `package.json` manifest.

The equivalent `Packages/manifest.json` entry is:

```json
"com.eorfeorf.profiler-data-trimmer": "https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=Packages/com.eorfeorf.profiler-data-trimmer#main"
```

The published `v1.0.0` release uses the previous package ID. For a reproducible,
pinned install of that legacy release for Unity 6000.3.20f1, use:

```text
https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=Packages/com.github.eorfeorf.profiler-data-trimmer#v1.0.0
```

The `main` URL is branch-based, so it follows the latest committed scripts;
the legacy tagged URL remains available when reproducibility is more important.
If an existing project is still locked to an older commit, submit the same
`main` URL again in Package Manager to refresh the Git dependency.

Unity treats `com.github.eorfeorf.profiler-data-trimmer` and
`com.eorfeorf.profiler-data-trimmer` as different packages. Before migrating
from `v1.0.0`, remove the old dependency and then add the new `main` URL. This
avoids loading both package identities and their duplicate Editor assembly.

## Usage

1. Open **Window > Analysis > Profiler** and record or load a capture.
2. Select **Trim** in the Profiler toolbar.
3. Drag the start and end handles over the chart.
4. Select **Apply** to reload the capture with only that range.

While editing, **Apply** appears next to **Trim**. Turn off **Trim** before
applying to discard the selection and restore the previous recording state.
Recording is paused while the range is being edited.

## Development

This repository embeds the package at
`Packages/com.eorfeorf.profiler-data-trimmer`, so no local manifest entry
is required.

## Documentation

Implementation details, Unity APIs, data handling, and safeguards are documented
in the [Japanese technical explanation](Documentation~/technical-explanation-ja.html).

## Disclaimer

The package is provided **as is**, without warranties or guarantees of
compatibility, reliability, data integrity, accuracy, or fitness for a
particular purpose. Use it at your own risk and independently validate every
trimmed capture before relying on it.

To the maximum extent permitted by applicable law, the authors and contributors
are not liable for loss or corruption of Profiler or project data, inaccurate
profiling conclusions, workflow interruption, compatibility failures, or any
direct, indirect, incidental, special, or consequential damages arising from
use of the package. Users are solely responsible for backups and for determining
whether their use complies with applicable Unity license terms and other legal
or contractual requirements. Nothing in this package is legal advice or a
representation that Unity has authorized the non-public API integration.

## License

MIT. See [LICENSE.md](LICENSE.md).
