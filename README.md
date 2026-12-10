# Skillbox

**A little robot that hangs on your Windows desktop and finds the right AI skill when you describe what you need.**

Built by **SVPG**.

![ARGO projecting the Skillbox panel](docs/images/hero.png)

You collect skills for Claude Code (or any tool that uses `SKILL.md` skill folders), and soon you have dozens. You can't remember what they're called. Skillbox fixes that. Click **ARGO**, the robot hanging from the top of your screen, and type what you want to do, in your own words:

> write a LinkedIn post about

Skillbox shows the skills closest in *meaning*, what each one does, and the exact command to type.

## What it does

- **Search by meaning, not names.** A small AI model built into the app (MiniLM) understands what you typed. "turn my video into a reel" finds your video-editing skill even if the word "reel" isn't in it.
- **Shows only what you need.** Click a skill to see **what to type** (click to copy) and **what it does**.
- **A plain numbered list first.** Opening the panel shows every skill, numbered A to Z, with no grouping in the way.
- **Categories by purpose, only when you ask.** Click **Categories** to see your skills sorted by what they are for: LinkedIn, Job hunting, Front end & design, Backend, Security, Testing & QA, Multi-agent, Code understanding, Documents & files, Data & analysis, DevOps & cloud, Mobile apps, Writing & research, AI APIs & MCP, Productivity and more. Skills are sorted by what they do, not by who wrote them, so any collection sorts well, not just the author's. A skill that fits none of them goes to **Other** instead of a wrong guess.
- **Your skills, in orbit.** Every skill is a star around a black hole, with one ring per category. The best matches light up and get pulled toward the centre.
- **Updates itself.** Add, edit or delete a skill and Skillbox notices within 5 seconds.
- **Writes missing summaries.** If a skill has no description, Skillbox reads its file and picks the sentence that best explains it.
- **Private and offline.** Everything runs on your PC. There's no account or API key, and nothing is sent anywhere.
- **A desktop toy too.** ARGO hangs on a tether you can drag and flick. When you open the panel, its eye blinks and projects the panel onto your screen with a soft light.

| Categories, when you ask | Search by meaning | One skill: what to type, what it does |
|---|---|---|
| ![Categories](docs/images/panel-categories.png) | ![Search results](docs/images/panel-search.png) | ![Skill detail](docs/images/panel-skill.png) |

## Install

1. Click **Code → Download ZIP** on this page and unzip it anywhere, for example in `Documents\Skillbox`.
2. Double-click **`Install Skill Box.exe`**. It adds desktop and Start menu shortcuts, starts Skillbox with Windows, and launches ARGO.
   - Windows may say *"Windows protected your PC"* because the app isn't signed. Click **More info → Run anyway**.
3. Skillbox asks **where your skills are**. Paste the folder that holds them and click **Use this folder**. That's the only setup.

![Where are your skills?](docs/images/folder-prompt.png)

Common skill folders:

| Tool | Folder |
|---|---|
| Claude Code | `C:\Users\<you>\.claude\skills` |
| Anywhere else | any folder whose sub-folders each contain a `SKILL.md` |
| A Claude Code plugin (like ECC) | put the plugin's folder inside your skills folder |

To change it later, right-click ARGO and choose **Change skills folder…**.

**Needs:** Windows 10 or 11. Everything else (.NET Framework 4.8) is already built into Windows.

## Using it

| Do this | To |
|---|---|
| Click ARGO | Open the panel: all your skills, numbered |
| **Categories** (top right) | Switch to categories; **All skills** switches back |
| **Enter** | Open the top match |
| Click the command | Copy it, then paste it into Claude Code: `/name` for a skill or command, "Use the … agent" for an agent |
| **Esc** | Go back |
| **Shift + F9** | Hide or show ARGO |
| Drag and flick ARGO | Play with the tether |
| **Shift**-drag ARGO | Move where it hangs |
| Right-click ARGO | Change skills folder, start with Windows, quit |

**Your own categories:** create `data\categories.txt` with one line per skill, like `li-post = LinkedIn`. Change a category name to move a skill, or type a new name to start a new category. Skillbox picks up the change within a few seconds. Skills not listed go to the built-in category closest in meaning.

**Your own robot picture:** put a PNG at `data\pendant.png` and restart Skillbox. Your picture hangs from the tether instead of ARGO.

## How it works

- **Finding skills.** Skillbox reads every `SKILL.md` under your folder: the skill's `name` and `description` and the start of its instructions. A Claude Code plugin in the folder (one with `.claude-plugin/plugin.json`) is read the way Claude Code reads it: `skills/*/SKILL.md`, `agents/*.md` and `commands/*.md`, named `plugin:name`, without the copies it keeps for other tools. It checks the folder again every 5 seconds.
- **Meaning search.** Each skill's description, and each sentence in it, is turned into a list of 384 numbers by [all-MiniLM-L6-v2](https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2). The model runs in plain C# inside the app, with no Python and no internet. Your search is turned into numbers the same way, and the closest skills win. A search takes about 20 ms. Results are cached in `data\meaning-cache.txt`, so only new or changed skills are processed again.
- **Categories.** Each built-in category has a one-line description, turned into numbers by the same model. A skill goes to the category closest to its description, unless `data\categories.txt` says otherwise.
- **Summaries.** The summary is the first sentence of the author's description. When a skill has none, the model picks the sentence from the skill's own file that is closest in meaning to the whole skill.

## Build from source

The compiler is part of Windows, so there's nothing to install:

```powershell
.\source\build.ps1
```

This builds `SkillBox.exe` and `Install Skill Box.exe` in the project folder. The app keeps its settings in `data\` next to the exe.

| Path | What's in it |
|---|---|
| `source/Meaning.cs` | The MiniLM model: tokenizer, transformer and search ranking |
| `source/Orbit.cs` | The black hole and star map |
| `source/ShelfWindow.cs` | The panel: search, results and skill detail |
| `source/PendantWindow.cs`, `PendantArt.cs` | ARGO and its click, drag and menu |
| `source/RopePhysics.cs`, `DesktopCord.cs` | The tether simulation (see [PHYSICS.md](PHYSICS.md)) |
| `source/Projection.cs` | The light beam from ARGO's eye |
| `source/FolderPrompt.cs` | The "Where are your skills?" window |
| `source/Catalog.cs`, `Collections.cs` | Reading skills and sorting them into categories |
| `data/model/` | The MiniLM model files |

## Credits

- Built by **SVPG**.
- Skillbox is released under the [MIT License](LICENSE): free to use, change and share, as long as the copyright notice stays.
- Meaning search uses [all-MiniLM-L6-v2](https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2) by sentence-transformers, under the Apache License 2.0 (`data/model/LICENSE.txt`).
