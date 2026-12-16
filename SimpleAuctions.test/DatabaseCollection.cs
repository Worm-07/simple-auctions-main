namespace SimpleAuctions.Tests;

// Alla testklasser i den här samlingen använder samma testdatabas.
// xUnit kör testklasser i samma samling efter varandra, så att de inte raderar varandras data.
[CollectionDefinition("Database")]
public class DatabaseCollection { }
