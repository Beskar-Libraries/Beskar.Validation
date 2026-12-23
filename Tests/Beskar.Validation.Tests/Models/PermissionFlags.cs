namespace Beskar.Validation.Tests.Models;

[Flags]
public enum PermissionFlags
{
   None = 0,
   Read = 1,
   Write = 2,
   Delete = 4
}
