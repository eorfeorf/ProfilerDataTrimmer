# Profiler Data Trimmer

## Overview

Profiler Data Trimmer adds an editing mode to the Unity Profiler toolbar. It
lets you select a contiguous frame range over the chart area and then reloads
the current Profiler capture with only that range retained.

The operation works on Profiler capture data in the Editor. It does not add
code or assets to player builds.

## Workflow

1. Open **Window > Analysis > Profiler**.
2. Record profiling data or load a `.data` capture.
3. Select **Trim** to enter editing mode. Recording pauses while editing.
4. Drag either boundary handle to select the frames to retain.
5. Select **Apply** to apply the range, or **Cancel** to discard the selection
   and restore the previous recording state.

Turning off **Trim** before applying has the same effect as **Cancel**.

## Data handling

The package saves the current Profiler data to a temporary directory, prepares
the trimmed capture in the current Editor process while preserving the previous
Profiler state, and then loads the result back into the Profiler window.
Temporary files are removed after the operation.

The original source capture on disk is not overwritten. Nevertheless, keep an
independent copy of important profiling data while this package is in preview.

## Compatibility and limitations

- Tested Unity version: 6000.0.31f1. Later 6000.0 patch releases are allowed by
  the package manifest but have not been verified.
- Editor-only; there is no runtime API.
- Only a single contiguous frame range can be retained.
- The integration uses reflection against non-public Unity Editor and Profiler
  APIs. A Unity patch or minor release can change those APIs without notice.
- Captures should be validated after trimming before the result is used for
  performance conclusions.

## Troubleshooting

If the edit controls do not appear, verify the installed package version and
Unity version, then reopen the Profiler window. If an operation fails, preserve
the original capture and include the full Unity Console exception in a bug
report.

Issues are tracked at
<https://github.com/eorfeorf/ProfilerDataTrimmer/issues>.
