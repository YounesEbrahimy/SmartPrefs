# Changelog

All notable changes to this project will be documented in this file.

## [1.0.0] - 2026-12-03

### Added
- `SmartPrefs` static entry point (`SmartPrefsLib.SmartPrefs`) with block-scoped `PlayerPrefs` key prefixes (`Values_`, `Flags_`, `Secure_`) and immediate `PlayerPrefs.Save()` on writes and deletes.
- **`SmartPrefs.Values`**: `Get<T>`, `Set<T>`, `HasKey`, and safe `Delete`, routing `int`, `float`, `bool`, and `string` to native `PlayerPrefs` and serializing complex types with `Newtonsoft.Json`.
- **`SmartPrefs.Flags`**: `Get(key, autoSet = false)` and `Set(key)` for one-way boolean flags.
- **`SmartPrefs.Secure`**: `Get<T>`, `Set<T>`, `HasKey`, and safe `Delete` using AES-256-CBC (random IV per write) + HMAC-SHA256 key-bound authentication with `Newtonsoft.Json` serialization.
- Strict exceptions: `SmartPrefsException`, `SmartPrefsTypeException`, `SmartPrefsJsonException`, and `SmartPrefsSecurityException`.
- Comprehensive EditMode unit and integration test suites (`SmartPrefsValuesTests`, `SmartPrefsFlagsTests`, `SmartPrefsSecureTests`, `SmartPrefsIntegrationTests`).
