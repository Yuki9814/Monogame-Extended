using BenchmarkDotNet.Running;
using MonoGame.Extended.Benchmarks.Tilemaps;

// Run benchmarks with:
//   dotnet run -c Release --project benchmarks/MonoGame.Extended.Benchmarks.Tilemaps
//
// Results determine whether RenderMode.Merged or RenderMode.Separate is faster
// for maps with many layers. See PHASE_5_REQUIREMENTS.md for decision criteria.

BenchmarkRunner.Run<TilemapLoadBenchmarks>();
