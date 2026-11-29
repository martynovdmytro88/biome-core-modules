using System.Runtime.CompilerServices;

// The machine and the sub-state service (Runtime) drive the protected hooks of GameStateBase through its internal entry points.
[assembly: InternalsVisibleTo("Biome.GameStates")]
