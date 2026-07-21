# Profiler Data Trimmer

[Japanese](README-ja.md)

An Editor-only Unity package that adds an interactive frame-range editing mode
to the Unity Profiler. Select a range on the Profiler chart and keep only those
frames in the currently loaded capture.

> [!IMPORTANT]
> This is an early preview tested with Unity 6000.0.31f1. It accesses
> undocumented, non-public Unity Editor and Profiler APIs through reflection.
> Unity does not guarantee these APIs, and any Editor update, including a patch
> release, can break the package or change its behavior. This is an independent
> third-party project and is not affiliated with, endorsed by, or supported by
> Unity Technologies. Review the Unity terms that apply to you before use, and
> keep the original `.data` capture when the data matters.

## Requirements

- Unity 6000.0.31f1 or a later 6000.0 patch release
- Unity Editor (the package has no runtime/player component)

## Installation

To install `v0.1.0`, in Unity Package Manager choose **Add package from git
URL** and enter:

```text
https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=/Packages/com.github.eorfeorf.profiler-data-trimmer#v0.1.0
```

The equivalent `Packages/manifest.json` entry is:

```json
"com.github.eorfeorf.profiler-data-trimmer": "https://github.com/eorfeorf/ProfilerDataTrimmer.git?path=/Packages/com.github.eorfeorf.profiler-data-trimmer#v0.1.0"
```

Omit `#v0.1.0` only when intentionally following the development branch.

## Usage

1. Open **Window > Analysis > Profiler** and record or load a capture.
2. Select **Trim** in the Profiler toolbar.
3. Drag the start and end handles over the chart.
4. Select **Apply** to reload the capture with only that range.

While editing, **Apply** and **Cancel** appear next to **Trim**. Select
**Cancel**, or turn off **Trim**, to discard the selection and restore the
previous recording state. Recording is paused while the range is being edited.

## Development

This repository embeds the package at
`Packages/com.github.eorfeorf.profiler-data-trimmer`, so no local manifest entry
is required.

## Documentation

Detailed behavior, limitations, and troubleshooting are documented in
[`Documentation~/profiler-data-trimmer.md`](Documentation~/profiler-data-trimmer.md).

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
