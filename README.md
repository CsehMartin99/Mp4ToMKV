# Mp4ToMKV

Repackages MP4 videos as MKV without re-encoding. Video and audio are copied as they are, so it is fast and no quality is lost. MP4 subtitles become SRT, because MKV can't hold MP4's own subtitle format.

There are two versions: a Windows desktop app and a command-line script.

## Desktop app

Add MP4 files or whole folders, choose where the MKV files go, and convert. The originals are never changed or deleted.

The app is written in C# (WinForms, .NET Framework 4.8) and needs no packages.

1. Run `source\build.bat`. It uses the C# compiler that comes with Windows and creates `MP4toMKV.exe` in the main folder.
2. Get ffmpeg: either run `winget install Gyan.FFmpeg`, or put `ffmpeg.exe` next to `MP4toMKV.exe`.
3. Run `MP4toMKV.exe`.

| File | What it does |
| --- | --- |
| `Converter.cs` | Finds the MP4 files and runs ffmpeg |
| `MainForm.cs` | The window and the queue |
| `Controls.cs` | Theme, buttons and the file list |
| `FolderPicker.cs` | The Windows folder dialog |

## Script

`mp4_to_mkv.py` needs Python 3.8 or newer and ffmpeg in PATH. Its help and messages are in Hungarian.

```
python mp4_to_mkv.py                       # every MP4 in the current folder
python mp4_to_mkv.py film.mp4              # one file
python mp4_to_mkv.py D:/Videos -r          # a folder with its subfolders
python mp4_to_mkv.py D:/Videos -o D:/mkv   # save somewhere else
```

Add `-f` to replace MKV files that already exist.
