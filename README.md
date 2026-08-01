# Profiler Data Trimmer

[Japanese](README-ja.md)

Profiler Data Trimmer is an Editor-only Unity Package Manager (UPM) package for
keeping an interactively selected frame range from the current Unity Profiler
capture.

## Demo

![Profiler Data Trimmer demo showing Trim selection and Apply](Documentation~/media/profiler-data-trimmer-demo.gif)

The demo shows the complete workflow: select **Trim**, drag the start and end
boundaries, and select **Apply**.

> [!IMPORTANT]
> Version 1.0.0 is tested with Unity 6000.3.20f1. The package accesses
> undocumented, non-public Unity Editor and Profiler APIs through reflection.
> Unity does not guarantee these APIs, and any Editor update, including a patch
> release, can break the package or change its behavior. This is an independent
> third-party project and is not affiliated with, endorsed by, or supported by
> Unity Technologies. Review the Unity terms that apply to you before use, and
> keep the original `.data` capture when the data matters.

## Features

- Adds an editing toggle directly to the Unity Profiler toolbar.
- Draws draggable start and end boundaries over the Profiler chart.
- Keeps one contiguous frame range and reloads it into the Profiler.
- Runs entirely in the Editor and adds nothing to player builds.

## Requirements

- Unity 6000.3.20f1 or a later 6000.3 patch release
- A Profiler capture recorded or loaded in the Unity Editor

## Installation

To follow the latest scripts on the `main` branch, open Unity Package Manager,
select **Add package from git URL**, and enter:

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
3. Drag the two range boundaries over the chart.
4. Select **Apply** to retain the selected frames.

While editing, **Apply** appears next to **Trim**. Turn off **Trim** before
applying to discard the selection and restore the previous recording state.
See the
[Japanese technical explanation](Packages/com.eorfeorf.profiler-data-trimmer/Documentation~/technical-explanation-ja.html)
for implementation details, data handling, and safeguards.

## Compatibility

| Package | Unity Editor | Status |
| --- | --- | --- |
| 1.0.0 | 6000.3.20f1 | Tested |
| 1.0.0 | Later 6000.3 patch releases | Not verified |
| 0.1.0 | 6000.0.31f1 | Legacy release; tested |
| Any | Other versions | Unsupported |

Because the package uses non-public Profiler APIs, support is intentionally
limited to explicitly tested Unity versions.

## Development

The repository is a Unity development project. The distributable package lives
at `Packages/com.eorfeorf.profiler-data-trimmer` and can be installed
from that subdirectory through the Git URL above.

For bugs and feature requests, use [GitHub Issues](https://github.com/eorfeorf/ProfilerDataTrimmer/issues).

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
or contractual requirements. Nothing in this repository is legal advice or a
representation that Unity has authorized the non-public API integration.

## License

Profiler Data Trimmer is available under the [MIT License](LICENSE).
