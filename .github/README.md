# SmartPrefs
<div align=center>

![Unity Tests](https://github.com/YounesEbrahimy/SmartPrefs/actions/workflows/test.yml/badge.svg)
[![License: MIT](https://img.shields.io/badge/License-MIT-orange.svg)](https://opensource.org/licenses/MIT)
[![Releases](https://img.shields.io/github/release/younesebrahimy/smartprefs.svg)](https://github.com/YounesEbrahimy/SmartPrefs/releases)
[![Unity](https://img.shields.io/badge/Unity-6000.3+-yellow.svg)](https://unity3d.com/pt/get-unity/download/archive)

</div>

A lightweight, strict static wrapper around Unity's `PlayerPrefs`, backed by [Newtonsoft.Json](https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@latest) and AES-256 + HMAC-SHA256 encryption.

---

## Features

- **Three isolated blocks** with automatic key prefixes (`Values_`, `Flags_`, `Secure_`) so the same key name can be used safely across blocks without collision
- **Automatic `PlayerPrefs.Save()`** on every write and delete
- **Primitive routing** (`int`, `float`, `bool`, `string`) to native `PlayerPrefs` in `Values`, with `Newtonsoft.Json` serialization for complex types and collections
- **One-way flags** (`SmartPrefs.Flags`) with `autoSet` support for first-launch / one-time checks
- **Authenticated encryption** (`SmartPrefs.Secure`) using AES-256-CBC (random IV per write) and HMAC-SHA256 bound to each key
- **Strict error handling** — throws `ArgumentNullException` / `ArgumentException` on invalid keys, `SmartPrefsTypeException` on type mismatches, `SmartPrefsJsonException` on invalid JSON, and `SmartPrefsSecurityException` on tampered or relocated payloads

---

## Requirements

- Unity **6000.3** or newer
- [Newtonsoft.Json for Unity](https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@latest) — `com.unity.nuget.newtonsoft-json`

---

## Installation

### Via Unity Package Manager (Git URL)

1. Open **Window → Package Manager**
2. Click the **+** button → **Add package from git URL ...**
3. Enter:
   ```
   https://github.com/YounesEbrahimy/SmartPrefs.git?path=/Assets/SmartPrefs/#1.0.0
   ```

---

## Quick Start

```csharp
using SmartPrefsLib;

// 1. Values — standard values & complex objects (prefix: "Values_")
SmartPrefs.Values.Set("volume", 0.8f);
float volume = SmartPrefs.Values.Get("volume", 1.0f);

SmartPrefs.Values.Set("profile", new PlayerProfile { Name = "Younes", Level = 12 });
PlayerProfile profile = SmartPrefs.Values.Get<PlayerProfile>("profile");

if (SmartPrefs.Values.HasKey("volume"))
{
    SmartPrefs.Values.Delete("volume"); // safe no-op if missing
}

// 2. Flags — one-way boolean flags (prefix: "Flags_")
if (!SmartPrefs.Flags.Get("seen_tutorial", autoSet: true))
{
    ShowTutorial(); // runs once; flag is now saved as true
}

SmartPrefs.Flags.Set("accepted_terms");
bool accepted = SmartPrefs.Flags.Get("accepted_terms");

// 3. Secure — AES-256-CBC + HMAC-SHA256 encrypted storage (prefix: "Secure_")
SmartPrefs.Secure.Set("coins", 500);
int coins = SmartPrefs.Secure.Get("coins", 0);
```

---

## API Overview

| Block | Prefix | Methods |
| :--- | :--- | :--- |
| **`SmartPrefs.Values`** | `Values_` | `Get<T>(key, defaultValue = default)`, `Set<T>(key, value)`, `HasKey(key)`, `Delete(key)` |
| **`SmartPrefs.Flags`** | `Flags_` | `Get(key, autoSet = false)`, `Set(key)` |
| **`SmartPrefs.Secure`** | `Secure_` | `Get<T>(key, defaultValue = default)`, `Set<T>(key, value)`, `HasKey(key)`, `Delete(key)` |
