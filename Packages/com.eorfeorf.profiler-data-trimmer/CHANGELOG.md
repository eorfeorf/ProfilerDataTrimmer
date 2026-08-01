# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] - 2026-08-02

### Added

- EditMode compatibility checks for the required non-public Profiler API
  members and Profiler window UI containers.
- An animated workflow demo in the repository README.
- A Japanese HTML technical explanation covering the implementation, Unity
  APIs, data handling, and safeguards.

### Changed

- Raised the minimum supported Unity Editor version to 6000.3.20f1.
- Disabled Trim while the Profiler is recording.
- Renamed the package ID and embedded directory from
  `com.github.eorfeorf.profiler-data-trimmer` to
  `com.eorfeorf.profiler-data-trimmer` to use a project-owned scope.
- Documented that Unity treats the old and new IDs as separate packages and
  that existing users must remove the old dependency before installing the new
  one.
- Documented both the latest `main` branch URL and the reproducible tagged
  installation URL.

### Fixed

- Kept the Trim selection overlay aligned with the active chart while the
  Profiler window is resized.
- Kept start and end boundary lines inside the chart viewport and out of the
  Highlights area, details view, and scrollbars.

### Removed

- The Markdown package documentation in favor of the Japanese HTML technical
  explanation.
- The separate Cancel action from the Profiler toolbar. Turning off Trim still
  discards the selection and restores the previous recording state.

## [0.1.0] - 2026-07-22

### Fixed

- Frame-range trimming now locates complete Profiler frame records directly,
  avoiding expected read errors from loading arbitrarily truncated probe files.

### Added

- Editor-only trimming mode integrated into the Unity Profiler toolbar and
  chart area.
- Draggable start and end boundaries for selecting one contiguous frame range.
- Apply and Cancel actions shown while frame-range editing is active.
- In-process capture trimming through temporary save and reload operations,
  with the previous Profiler state preserved and restored.
- Documentation and Editor messages covering requirements, limitations,
  progress, and failure handling.
