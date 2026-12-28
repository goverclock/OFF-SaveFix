# OFF SaveFix

[简体中文](README.md) · **English**

Still walking painfully slowly after the monorail stops in Zone 3? If you saved after arriving in Area 4, this Windows tool can restore the Batter’s walking speed in that save. You can keep your progress.

**[Download OFF-SaveFix-EN.exe](https://github.com/goverclock/OFF-SaveFix/releases/latest/download/OFF-SaveFix-EN.exe)** · [Quick guide](guide.en.txt) · [All releases](https://github.com/goverclock/OFF-SaveFix/releases)

For the original RPG Maker 2003 game only. The 2025 Steam remaster is unsupported. The English interface was tested with saves from the Chinese translation. Saves from English translations have not yet been verified.

## Repair your save

1. **Close OFF.** Right-click the shortcut you normally use to start the game and choose **Open file location**. Look for `RPG_RT.exe` and a group of files named `Map…`. Windows may show the game as `RPG_RT` if it hides file extensions.
2. **Put the downloaded tool next to the game.** Copy `OFF-SaveFix-EN.exe` into that folder, then double-click it. No installation is needed. Leave your saves where they are.
3. **Check the folder and slot number.** If you normally load slot 1, look for `Save01.lsd`. Select the row marked **Slow movement detected — ready to repair** and click **Back up and repair**.
4. **Look for “Repaired” and “Speed 2 → 4”** under Activity. Close the tool, start OFF, choose Continue and load the same slot.

## If you need help

- **No saves listed?** Click **Choose game folder** and select the folder containing both `RPG_RT.exe` and your saves. You can also drop the folder onto the window. If you have several copies of OFF, check the path above the list.
- **Button disabled?** The tool skips saves with normal speed, unsupported data or an unrecognized story state. If a translation is skipped, please [report the version and the message you see](https://github.com/goverclock/OFF-SaveFix/issues). Keep your original save.
- **Several saves to fix?** Dropping a folder only scans it. Dropping individual save files onto the window or EXE, or choosing **Repair save files…**, immediately backs up and repairs matching files.

## Restore a backup

Close OFF. In File Explorer, turn on **File name extensions** under **View**. Find the time-stamped file that starts with your slot name and ends in `.bak`. Make a copy in the same folder and rename **the copy** to an unused slot, such as `Save10.lsd` if slot 10 is empty. Start the game and load that slot. Keep the original backup.

## How it works

In our tests, the Batter arrived at speed 2 when we spoke to Zacharie from his right side. When we spoke to him from the front, the Batter arrived at the normal speed of 4. SaveFix checks the game markers, map and story switches, then reads field 37 in LCF block 104. It changes one byte from 2 to 4 after writing and verifying a backup. It verifies the replacement file as well.

The tool works locally. It checks its own directory and up to four levels of folders under the Windows desktop, with a limit of 2,500 folders. It does not modify maps or prevent the bug from happening again.

## Build and test

Run `build.cmd` on Windows with the .NET Framework 4.x C# compiler installed. It builds both editions in `bin`. Run `python tests/test.py` with Python 3.9 or later to test both executables using synthetic data.

For batch repair, run `OFF-SaveFix-EN.exe --batch Save01.lsd Save02.lsd`. This writes changes immediately. The exit code is the highest result across all files (0 for normal, 1 for repaired, 2 for skipped or failed).

## License

[MITNC-1.0 (MIT + No Claude)](LICENSE). This independent fan utility is unaffiliated with the creators of OFF or its translation teams.
