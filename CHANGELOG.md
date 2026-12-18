# Parquet Explorer changelog

## 2.3 — GitHub Updater (source candidate)
- Check the latest published stable GitHub release on startup and every 24 hours while running. No tokens, no data files uploaded, bounded network request with timeout; offline usage remains available.
- Bilingual independent update window (Vietnamese default, English selectable), installed/latest version, release notes, manual checks, optional automatic checks, per-release skip and 24-hour reminder. Header notification while working; non-modal prompt when active and idle.
- Open only the official matching Windows net48 x64 ZIP in the default browser; manual extraction and launch, without auto-install or overwriting the running app. Preserve existing settings and logs.
- Update preferences stored separately in updates.json. Numeric version and asset-selection tests added to Windows smoke tests; no live GitHub calls in CI tests.
- Keep the working Visual Studio discovery fix from GitHub v2.2.0. Version-driven ZIP naming, tagged CI validation and draft release publishing with matching assets.
- V2.3 Windows compilation and UI/updater acceptance testing remain pending.

## 2.2 — Integrated CSV / ZIP converter (source candidate)
- Add dedicated Converter tab available without opening a Parquet file. CSV/ZIP multi-select, ZIP entry chooser, sequential batch, configurable output folder/name, delimiter/header, compression, auto/all-text/type overrides, full-file sampling and order preservation.
- Share existing RAM, CPU, temp and spill configuration; serialize heavy operations per application instance. Conversion preferences are persisted separately. Stream ZIP extraction with bounded memory and check available disk space when reported by Windows.
- Live phase progress, animated indeterminate bar, elapsed timer, explicit still-working/unchanged-progress messages and cancellation/cleanup status. Persistent ConversionHistory.log with run IDs, settings, file sizes, stages, 30-second heartbeats, errors and cleanup results.
- Verify staged Parquet schema and row count against COPY result, publish without overwriting, verify final existence/size after cleanup, retain source files and completed outputs.
- Optional open output folder and open final Parquet in Explorer. Five new bilingual guide topics (58 total, 48 existing SQL samples).
- Add converter smoke tests; update release ZIP names and GitHub Actions. Windows build, execution and large-file benchmark still pending.

## 2.1 — .NET Framework compatibility edition (source candidate)
- Target .NET Framework 4.8 x64; also compatible with 4.8.1. VS 2022 17.8+ build workflow, no modern .NET runtime required for users.
- Native launcher checks the installed Framework, validates release files and tests DuckDB native loading; offers official Microsoft download pages when prerequisites are missing.
- Replace modern-only APIs for UTF-8, folder selection, ranges, file replacement, cancellation timeout and JSON. Retain the pinned DuckDB 1.4.4 native engine.
- Keep all four variants of the 53-topic bilingual guide and 48 examples per variant.
- Protect primary source aliases using Windows file identity and replace exports without pre-deleting the destination. Add Unicode, existing-export replacement and guide smoke checks.
- New Windows build/publish scripts and GitHub Actions release workflow; compilation and Windows execution remain pending.

## 2.0 — WPF edition (source candidate)
- C# WPF desktop UI, framework-dependent .NET 10 x64; built-in apphost missing-runtime dialog.
- Native DuckDB integration, background queries, virtualized bounded preview, export verification and cancellation.
- Retains 53 bilingual topics, 48 copyable SQL examples, schema adaptation and insert into editor.
- Drag-and-drop, working-set monitor, Windows smoke tests, publish scripts and GitHub Actions draft release.
- Windows build and runtime tests pending execution.

## 1.2
- Expanded bilingual guide from 18 to 53 topics (35 new SQL examples).
- Added category navigation and accent-insensitive multilingual search.
- Added OutflowPegging examples, date parsing, data quality, advanced aggregations, ranking, Pareto, JOIN and multi-file SQL template.
- Existing query engine unchanged.

## 1.1
- New independent bilingual Guideline window; Vietnamese default, English selectable.
- 18 topics with copyable SQL examples, step-by-step run/export instructions, large-file guidance and troubleshooting.
- SQL samples adapt to the active Parquet schema, preferring item and location fields when available.
- Help can remain open during queries; single-instance, movable window.
- Added guide content and GUI tests to test/build scripts. Existing query engine unchanged.

## 1.0
- Initial release: large-file preview, filters, projection, search, sorting, counts, SQL editor, CSV/Parquet exports, configurable RAM/threads/spill, cancellation and safe exports.
