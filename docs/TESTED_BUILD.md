# Tested build and acceptance record

## Target

- Store: Steam, Windows x64, App `3625270`
- Game: MateEngine X5.1, executable `MateEngineX.exe`
- Steam build: `27681907`
- Unity: `6000.2.6f2` MonoBleedingEdge x64
- `Assembly-CSharp.dll` SHA-256: `c767f103a1c51f07c2efb85492f8ad2603e55de88dbaf81570b1a38285b9d8f3`
- Loader: official MelonLoader `0.7.5` x64 release archive, SHA-256 `d9907a43f57b8301e5564273e06c143b2acff10df1dfa3722f07ef7ad628e9fc`
- Plugin: MateEngine 2 DeepSeek API `1.1.0`, GUID `com.frostforge.mateengine2.deepseek`
- Test date: 2026-12-26, China Standard Time

The adapter binds named methods in the game's managed assembly at runtime. It does not patch the assembly on disk. A different Steam build must be tested again.

## Loader gate

BepInEx 5.4.23.6 was tested on the previous installed build `27650617` and failed before plugin discovery with `MissingMethodException: System.Reflection.Module.GetPEKind`. Official BepInEx 6 Unity Mono bleeding edge `6.0.0-be.794+54792c7` was then tested on build `27681907`; its preloader failed at the same missing API. Failure logs are retained under `pending-delete` and neither BepInEx candidate is included in the release.

MelonLoader 0.7.5 was installed from the official GitHub release. With its default automatic detection it stopped during bootstrap at `CustomAttributeFormatException: Could not find a field with name CharSet`. Setting the loader's documented `mono_bleeding_edge_environment_patches = true` in `UserData\Loader.cfg` preloads MelonLoader's official Mono compatibility assemblies. The next launch reported `Game Type: MonoBleedingEdge`, `Game Arch: x64`, `Unity Version: 6000.2.6f2`, `Game Version: X5.1`, loaded the mod pipeline, and reached the game normally.

A minimal `MelonMod` probe executed `OnInitializeMelon` and wrote `MELON_PROBE_OK` before the real adapter was installed. MelonLoader's support module logs a `Scene.get_buildIndex()` missing-method warning to Unity's Player.log; it did not prevent the game scene, desktop avatar, plugin initialization, or any acceptance check below.

## Plugin acceptance

The real plugin loaded with MelonLoader and reported all 13 patches installed, ending with:

```text
MateEngine 2 DeepSeek API 1.1.0 loaded; 13 runtime patches installed.
```

The local acceptance harness is kept in `tests/DeepSeekDiagnostics` and is not included in the release. It invokes the real patched game methods and UI handler on the Unity main thread after the game finishes starting. Raw recorded outputs are under `docs/acceptance`.

First process run (`deepseek-diagnostic-phase1.txt`):

- Local, Groq, OpenAI, and Claude labels remain intact; provider `4` reports DeepSeek labels.
- Provider `4` resolves to `https://api.deepseek.com`; OpenAI and Groq base URLs remain unchanged.
- DeepSeek model filtering accepts a DeepSeek id; default selection prefers `deepseek-flash`, while a list without it selects the first returned model.
- The actual provider dropdown has exactly five entries in order: `LOCAL AI`, `GROQ API`, `OPENAI API`, `CLAUDE API`, `DEEPSEEK API`.
- Invoking the patched provider-change path with index `4` selects provider `4`, keeps cloud-key/model rows available, and leaves the original disabled model message `ENTER API KEY` while the key is empty.
- A synthetic, non-credential round-trip value is stored only as a `dpapi:` ciphertext. The plaintext was absent from preferences and all Melon logs.
- The first run deliberately left model `deepseek-v4-pro`, effort `high`, provider `4`, and the synthetic protected value for the restart check.

Second process run after fully exiting and relaunching (`deepseek-diagnostic-phase2.txt`):

- Provider `4`, model `deepseek-v4-pro`, effort `high`, and the DPAPI key round-trip all survived restart.
- The patched OpenAI request builder emitted `reasoning_effort` equal to `high`; all four configured levels `none`, `low`, `high`, `max` were exercised one by one.
- With the in-memory provider switched to OpenAI, the body had no `reasoning_effort`; restoring an unknown provider id made the patched getter fall back to Local.
- The harness then restored model `deepseek-flash` and effort `none`, and cleared the synthetic key through the same setter used when the input is emptied. Final preferences contain an empty `ApiKeyProtected`, `Model = "deepseek-flash"`, and `ReasoningEffort = "none"`.

## Live API acceptance

The automated diagnostics above used only a synthetic placeholder and deliberately made no DeepSeek request. After those checks, the project owner configured a real API key through the game's password field and confirmed successful online acceptance: the account's models loaded and streamed chat worked. No real key, account identifier, prompt, or reply was recorded in this repository or its test logs.

The automated request-layer checks cover the official URL, model admission/default logic, reasoning field, unchanged original provider body, and original no-key prompt. The unmodified game parses OpenAI-compatible SSE `delta.content`; `reasoning_content` is not mapped by the adapter.

## Release package and installer lifecycle

The `1.1.0` archive was extracted to a separate temporary directory and its root `install.ps1` was run against the real Steam installation. It verified build `27681907`, registered 168 added files in `.mateengine2-deepseek-install.json`, installed the loader, plugin, and `UserData\Loader.cfg`, and left all 165 upstream MelonLoader files plus `winhttp.dll` byte-for-byte identical to the official release. Launch from that installed state reported one mod loaded and all 13 runtime patches installed. The loader console stayed hidden and the game remained responsive.

Default `uninstall.ps1` removed 167 registered non-config files, MelonLoader's generated logs, and the now-empty loader directories. It preserved `UserData\Loader.cfg` and `UserData\MelonPreferences.cfg` with the model, reasoning level, and empty protected-Key field intact. With no loader files left in the game root, a vanilla launch reached and stayed responsive at Unity `6000.2.6f2` without loading the mod. The saved game preference for provider `4` was left alone for the original getter's unknown-enum fallback to Local AI.

`uninstall.ps1 -PurgeConfig` was also exercised: it removed the `[DeepSeek]` preferences, including the encrypted key field, removed the loader config, and cleaned the empty `UserData` directory while leaving the game runnable. The release was then installed again from the extracted archive; the final local state is the `1.1.0` installation described above.
