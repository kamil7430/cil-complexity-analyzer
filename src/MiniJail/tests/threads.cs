#:property PublishAot=false
long sum = 0;
Parallel.For(0, 1000, i => Interlocked.Add(ref sum, i));
var thread = new Thread(() => Interlocked.Add(ref sum, 500));
thread.Start();
thread.Join();
await Task.Delay(10);
Console.WriteLine(await Task.Run(() => sum));
