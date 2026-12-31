#:property PublishAot=false
// Pamięć współdzielona nie liczy się do RLIMIT_DATA, więc jail limituje ją osobno.
using System.Runtime.InteropServices;
[DllImport("libc")] static extern nint mmap(nint address, nuint length, int protection, int flags, int fd, nint offset);
const int ReadWrite = 3, SharedAnonymous = 0x21;
for (var i = 1; i <= 64; i++)
{
    mmap(0, 1 << 20, ReadWrite, SharedAnonymous, -1, 0);
    Console.WriteLine($"{i} MB");
}
