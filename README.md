# audiobook-manager

## Audiobook Organiser

This C# command-line application copies audio files into a separate
`Author/Series/Book` folder tree, omitting the Series level for books without
series metadata. It never moves or edits the source files.

### Run

Install the .NET 10 SDK and open a terminal in the repository root (the folder
containing this README). Run the command below, replacing the paths with your
source and destination directories. Use straight ASCII quotes around paths and
keep `--` before them so `dotnet run` passes both paths to the application:

```sh
dotnet run --project AudiobookOrganiser -- "<source-directory>" "<destination-directory>"
```

For the original audiobook folder, the command is:

```sh
dotnet run --project AudiobookOrganiser -- \
  "/Users/robertbickers/Library/CloudStorage/GoogleDrive-bickers@gmail.com/My Drive/library/unorganised/audiobooks" \
  "/Users/robertbickers/Library/CloudStorage/GoogleDrive-bickers@gmail.com/My Drive/library/organised/audiobooks"
```

The first argument is the source directory; the second is the destination. The
destination must not be inside the source. Existing destination files are never
overwritten; colliding files are skipped and reported. Run
`dotnet run --project AudiobookOrganiser -- --help` for usage.

### Tests

Run the NUnit and FluentAssertions suite with:

```sh
dotnet test AudiobookOrganiser.Tests/AudiobookOrganiser.Tests.csproj --configuration Release
```

The organiser reads tags with TagLibSharp. It uses Album Artist (falling back to
Artist/Performer) for the author, Album (falling back to Title) for the book,
and an ID3 `Series` tag (falling back to Grouping) for the series. Missing
series metadata omits the series folder; files without author or book metadata
are skipped with a diagnostic. Supported extensions are AAC, AIFF, APE, FLAC,
M4A, M4B, MP3, MPC, OGA, OGG, OPUS, WAV, and WMA.

Author initials are standardised with a period and space between each initial,
so `J. R. R. Tolkien` and `J R.R. Tolkien` use the same author folder. Existing
folders in the destination are not automatically renamed or merged.

Colons are rewritten as ` - `, and dash punctuation with spacing on only one
side is normalised (for example, `thing- blah` becomes `thing - blah`). Other
characters that are invalid in common NAS/Windows path components are replaced
with `-`. File contents and extensions are otherwise preserved.