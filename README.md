# Mp4ToMKV

Repackages MP4 videos as MKV without re-encoding. Video and audio are copied as they are, so it is fast and no quality is lost. MP4 subtitles become SRT, because MKV can't hold MP4's own subtitle format.

## Download

**[Download MP4toMKV.zip](https://github.com/CsehMartin99/Mp4ToMKV/raw/main/MP4toMKV.zip)** (40 MB, for 64-bit Windows 10 and 11)

1. Extract the whole zip. `MP4toMKV.exe` and `ffmpeg.exe` need to stay in the same folder.
2. Run `MP4toMKV.exe`. There is nothing to install or build.

Windows may warn about an unknown publisher because the app isn't signed. Choose **More info**, then **Run anyway**.

## Using the app

Drop in MP4 files or whole folders, choose where the MKV files go, and convert. The originals are never changed or deleted.

## Source code

The C# source is in the `source` folder inside the zip. You only need it if you want to change the app: `build.bat` there builds `MP4toMKV.exe` with the C# compiler that comes with Windows.

## FFmpeg

The zip includes an unmodified [FFmpeg](https://ffmpeg.org) 9.0.2 build from [gyan.dev](https://www.gyan.dev/ffmpeg/builds/), licensed under the [GPL version 3](https://www.gnu.org/licenses/gpl-3.0.html).
