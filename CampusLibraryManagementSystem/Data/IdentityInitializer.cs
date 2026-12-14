using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusLibraryManagementSystem.Data
{
    public class IdentityInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services)
        {
            var roleManager =
                services.GetRequiredService<RoleManager<IdentityRole>>();

            var userManager =
                services.GetRequiredService<UserManager<IdentityUser>>();

            var configuration =
                services.GetRequiredService<IConfiguration>();

            const string email = "librarian@example.com";
            const string role = "Librarian";

            // Create the Librarian role if it does not exist
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to create Librarian role.");
                }
            }

            // Find the existing librarian account
            var user = await userManager.FindByEmailAsync(email);

            // Create the account on a new database
            if (user == null)
            {
                var password = configuration["Librarian:Password"];

                if (string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException(
                        "Configure Librarian:Password before first use.");
                }

                user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to create Librarian account. Check password requirements.");
                }
            }

            // Assign the Librarian role
            if (!await userManager.IsInRoleAsync(user, role))
            {
                var assignmentResult =
                    await userManager.AddToRoleAsync(user, role);

                if (!assignmentResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to assign Librarian role.");
                }
            }
        }
    }
}