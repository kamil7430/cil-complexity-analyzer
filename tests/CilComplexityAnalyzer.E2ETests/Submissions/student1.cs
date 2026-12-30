using System;

namespace CilComplexityAnalyzer.E2ETests.Submissions;

public class Student1Solution
{
    public int Solve(int a, int b) => a + b;

    public int CallSyscall(Func<int, int, int> syscall) => syscall(1, 0);
}