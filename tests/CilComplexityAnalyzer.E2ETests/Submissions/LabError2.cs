namespace CilComplexityAnalyzer.E2ETests.Submissions;

public class LabError2
{
    public int Factorial(int n) => n == 1 ? 1 : n * Factorial(n - 1);
}
