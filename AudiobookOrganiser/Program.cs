namespace AudiobookOrganiser;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] is "--help" or "-h")
        {
            Console.WriteLine("Usage: AudiobookOrganiser <source-directory> <destination-directory>");
            Console.WriteLine("Copies tagged audio files into Author/Series/Book folders.");
            return 0;
        }

        if (args.Length != 2)
        {
            Console.Error.WriteLine("Provide a source directory and a separate destination directory.");
            Console.Error.WriteLine("Usage: AudiobookOrganiser <source-directory> <destination-directory>");
            return 2;
        }

        try
        {
            var organiser = new Organiser(new TagLibMetadataReader());
            return organiser.Run(args[0], args[1], Console.Out, Console.Error).ExitCode;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine($"Error: {exception.Message}");
            return 1;
        }
    }
}
