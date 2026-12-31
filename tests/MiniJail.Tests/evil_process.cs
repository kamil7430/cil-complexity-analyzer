#:property PublishAot=false
using System.Diagnostics;
Process.Start(Environment.ProcessPath!, "--info")!.WaitForExit();
