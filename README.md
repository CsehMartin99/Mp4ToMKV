# Mp4ToMKV

A Windows app that repackages MP4 videos as MKV without re-encoding. Video and audio are copied as they are, so it is fast and no quality is lost. MP4 subtitles become SRT, because MKV can't hold MP4's own subtitle format.

## Download

**[Download Mp4ToMKV](https://github.com/CsehMartin99/Mp4ToMKV/archive/refs/heads/main.zip)** (about 32 MB, for 64-bit Windows 10 and 11)

1. Extract the zip. `MP4toMKV.exe` and `ffmpeg.exe` need to stay in the same folder.
2. Run `MP4toMKV.exe`. There is nothing to install or build.

Windows may warn about an unknown publisher because the app isn't signed. Choose **More info**, then **Run anyway**.

## Using the app

Drop in MP4 files or whole folders, choose where the MKV files go, and convert. The originals are never changed or deleted.

## FFmpeg

`ffmpeg.exe` is an unmodified [FFmpeg](https://ffmpeg.org) 7.1 build from [gyan.dev](https://www.gyan.dev/ffmpeg/builds/), licensed under the [GPL version 3](https://www.gnu.org/licenses/gpl-3.0.html). Its source code is available from [ffmpeg.org](https://ffmpeg.org/download.html).
