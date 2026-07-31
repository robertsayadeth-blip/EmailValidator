using MyClassLibrary;

Console.WriteLine("=== MyClassLibrary — EmailValidator Demo ===");
Console.WriteLine("Enter an email address to validate, or type 'quit' to exit.\n");

while (true)
{
    Console.Write("Email: ");
    var input = Console.ReadLine();

    if (input is null || input.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    var result = EmailValidator.Validate(input);

    if (result.IsValid)
    {
        Console.WriteLine("  ✓ Valid email address\n");
    }
    else
    {
        Console.WriteLine($"  ✗ Invalid — reason: {result.Error}\n");
    }
}

Console.WriteLine("\nGoodbye!");