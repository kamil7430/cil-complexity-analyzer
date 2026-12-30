#:property PublishAot=false
var numbers = Console.ReadLine()!.Split(' ').Select(int.Parse);
Console.WriteLine(numbers.Sum());
