namespace AudiobookOrganiser;

public sealed record OrganisingResult(int Copied, int Skipped)
{
    public int ExitCode => Skipped == 0 ? 0 : 1;
}
