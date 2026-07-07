using Npgsql;

var connString = "Host=postgres;Port=5432;Username=calcuser;Password=calcpass;Database=calculatordb";
// var connString = "Host=postgres;Port=5432;Username=calcuser;Password=calcpass;Database=calculatordb";
await using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

Console.WriteLine("connected to db");

while (true)
{
    Console.Write("\nEnter calculation (e.g. 5 + 3), or 'exit': ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input) || input.Trim().ToLower() == "exit")
        break;

    var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length != 3 ||
        !decimal.TryParse(parts[0], out var a) ||
        !decimal.TryParse(parts[2], out var b))
    {
        Console.WriteLine("Invalid format. Use: number operator number (e.g. 10 * 4)");
        continue;
    }

    var op = parts[1];
    decimal result;

    try
    {
        result = op switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => b != 0 ? a / b : throw new DivideByZeroException(),
            _ => throw new NotSupportedException($"Unknown operator: {op}")
        };
    }
    catch (DivideByZeroException)
    {
        Console.WriteLine("Cannot divide by zero.");
        continue;
    }
    catch (NotSupportedException ex)
    {
        Console.WriteLine(ex.Message);
        continue;
    }

    Console.WriteLine($"Result: {result}");

    // save to db
    await using var insertCmd = new NpgsqlCommand(
        "INSERT INTO calculations (operand_a, operand_b, operator, result) VALUES (@a, @b, @op, @r)",
        conn);
    insertCmd.Parameters.AddWithValue("a", a);
    insertCmd.Parameters.AddWithValue("b", b);
    insertCmd.Parameters.AddWithValue("op", op);
    insertCmd.Parameters.AddWithValue("r", result);
    await insertCmd.ExecuteNonQueryAsync();
}

Console.WriteLine("Goodbye!");
