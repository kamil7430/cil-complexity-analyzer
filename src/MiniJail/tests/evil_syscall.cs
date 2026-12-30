#:property PublishAot=false
using System.Runtime.InteropServices;
[DllImport("libc")] static extern int kill(int pid, int signal);
Console.WriteLine(kill(1, 0));
