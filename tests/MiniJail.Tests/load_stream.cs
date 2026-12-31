#:property PublishAot=false
// Ładowanie assembly ze strumienia: runtime używa do tego anonimowej pamięci współdzielonej.
using System.Runtime.Loader;
var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "load_stream.dll"));
var assembly = new AssemblyLoadContext("kopia").LoadFromStream(new MemoryStream(bytes));
Console.WriteLine($"załadowano {assembly.GetName().Name}");
