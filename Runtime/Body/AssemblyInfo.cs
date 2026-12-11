using System.Runtime.CompilerServices;

// The games' own test harnesses tune and probe the body through its internal members (the smoke sections' ForTests hooks).
[assembly: InternalsVisibleTo("Ancient.Game")]
[assembly: InternalsVisibleTo("Ancient.Dev")]
[assembly: InternalsVisibleTo("Subura.Game")]
