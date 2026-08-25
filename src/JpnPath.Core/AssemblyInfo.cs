using System.Runtime.CompilerServices;

// The test project reaches a small number of internal helpers so that they can be
// covered without widening the public surface of the library.
[assembly: InternalsVisibleTo("JpnPath.Core.Tests")]
