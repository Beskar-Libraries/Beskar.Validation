namespace Commerce.Shared;

public sealed class CommerceEventLog
{
   private readonly List<string> _entries = [];

   public IReadOnlyList<string> Entries => _entries;

   public void Record(string entry)
      => _entries.Add(entry);
}
