using System.Text;
using Microsoft.AspNetCore.Identity;

namespace OrderFlow.Api.Security;

/// <summary>
/// Command line tool for staff accounts: <c>dotnet run -- create-staff &lt;username&gt;</c>.
/// There is no public registration. Running it for an existing user resets the password.
/// </summary>
public static class StaffAccountCommand
{
    public const string Name = "create-staff";

    public static async Task<int> RunAsync(IServiceProvider services, string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine($"Användning: dotnet run -- {Name} <användarnamn>");
            return 1;
        }

        var username = args[1];
        var password = ReadPassword();

        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var user = await users.FindByNameAsync(username);
        var isNew = user is null;
        IdentityResult result;
        if (user is null)
        {
            result = await users.CreateAsync(new IdentityUser(username), password);
        }
        else
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            result = await users.ResetPasswordAsync(user, token, password);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.Error.WriteLine(error.Description);
            }

            return 1;
        }

        Console.WriteLine(isNew ? $"Användaren '{username}' har skapats." : $"Lösenordet för '{username}' har ändrats.");
        return 0;
    }

    /// <summary>Reads the password without echoing it, or from stdin when input is redirected.</summary>
    private static string ReadPassword()
    {
        if (Console.IsInputRedirected)
        {
            return Console.In.ReadLine() ?? "";
        }

        Console.Write("Lösenord (minst 12 tecken): ");
        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                password.Length = Math.Max(0, password.Length - 1);
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }
    }
}
