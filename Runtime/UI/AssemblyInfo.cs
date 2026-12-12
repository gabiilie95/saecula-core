using System.Runtime.CompilerServices;

// The games' test harnesses read the host's internal parts (the tooltip's label).
[assembly: InternalsVisibleTo("Ancient.Game")]
[assembly: InternalsVisibleTo("Ancient.Dev")]
[assembly: InternalsVisibleTo("Subura.Game")]
