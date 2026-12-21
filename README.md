# Winterhold Portraits

## Check faces from Immersive College of Winterhold

**Skyrim Special Edition · AI-generated preview**

Do Onmund, Faralda, Colette or Nirya look different after you installed an NPC patch? This read-only tool checks whether **your plugin** still uses the College mod’s face for each of those people. It can also compare loose meshes and tints with the files in the mod’s archives.

Use this when you want the College appearance to win. A mismatch can be intentional if you prefer a different face overhaul. This tool makes no changes to your mods or saves.

### What you need

| Mod | Reference version | Why it matters |
|---|---|---|
| [Immersive College of Winterhold](https://www.nexusmods.com/skyrimspecialedition/mods/17004) | [V6.2](https://www.nexusmods.com/skyrimspecialedition/mods/17004?tab=files&file_id=173454) | The College plugin and its original records. |

Use the original `CollegeOfWinterholdImmersive.esp` from the linked version. The file check rejects other versions. You also need a plugin to inspect and the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0). This is a standalone command-line check, so it stays out of Synthesis search.

### Check a plugin

Open a terminal in this repository. In the second command, replace `CollegeFiles` with the folder containing the College plugin and `MyPatch.esp` with the plugin you want to inspect.

```text
dotnet build WinterholdPortraits.sln -c Release
dotnet run --project CollegeFaces -c Release --no-build -- --audit "CollegeFiles" "MyPatch.esp"
```

For each NPC found, the check compares head parts, hair color, head texture, face morph, face parts, texture lighting and tint layers. It also checks race, sex, weight, skin and template assumptions. A skipped NPC has no override in that particular file. If none are present, the tool reports an error.

### Optional check for loose files

Add the folder containing your `meshes` and `textures` directories as the last argument. Place the original two College BSA archives alongside the College plugin. This mode checks all eight loose files, even if your plugin edits fewer than four people. Skip this mode if your assets only come from archives.

```text
dotnet run --project CollegeFaces -c Release --no-build -- --audit "CollegeFiles" "MyPatch.esp" "LooseFiles"
```

Exit code 0 means the requested checks passed. Code 1 means the inputs or a comparison failed. Code 2 means the command needs correcting. Use SSEEdit to confirm which plugin wins and your mod manager to check file conflicts. The audit cannot tell which files Skyrim actually renders.

## Contributors

- [ShadowPandah](https://github.com/ShadowPandah) chose the compatibility goals and maintains this project.
- [OpenAI Codex](https://github.com/codex) contributed the AI-generated audit code, documentation and checks.

The linked mods and upstream tools belong to their respective authors.
