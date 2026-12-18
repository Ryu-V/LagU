using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using LagU.Models;
using NUnit.Framework;

namespace LagU.Tests
{
    [TestFixture]
    public class RegisterModelTests
    {
        private static IList<ValidationResult> ValidateModel(object model)
        {
            var results = new List<ValidationResult>();
            var context = new ValidationContext(model, serviceProvider: null, items: null);
            Validator.TryValidateObject(model, context, results, validateAllProperties: true);
            return results;
        }

        private static RegisterModel CreateValidModel() => new()
        {
            Role = "Seller",
            FullName = "Ryoko Victohay",
            Email = "ryoko@pup.edu.ph",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            StallName = "Lagoon Corner",
            PrimaryCategory = "Food"
        };

        [Test]
        public void Defaults_NewRegisterModel_SetsExpectedDefaults()
        {
            // Arrange & Act
            var model = new RegisterModel();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(model.Role, Is.EqualTo("Seller"));
                Assert.That(model.FullName, Is.EqualTo(string.Empty));
                Assert.That(model.Email, Is.EqualTo(string.Empty));
                Assert.That(model.Password, Is.EqualTo(string.Empty));
                Assert.That(model.ConfirmPassword, Is.EqualTo(string.Empty));
                Assert.That(model.StallName, Is.Null);
                Assert.That(model.PrimaryCategory, Is.EqualTo("Food"));
            });
        }

        [Test]
        public void Validate_ValidRegistration_PassesValidation()
        {
            // Arrange
            var model = CreateValidModel();

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results, Is.Empty);
        }

        [Test]
        public void Validate_MissingRequiredFields_FailsWithExpectedMessages()
        {
            // Arrange
            var model = new RegisterModel();

            // Act
            var results = ValidateModel(model);
            var messages = results.Select(r => r.ErrorMessage).ToList();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(messages, Does.Contain("Full name is required."));
                Assert.That(messages, Does.Contain("Email address is required."));
                Assert.That(messages, Does.Contain("Password is required."));
                Assert.That(messages, Does.Contain("Please confirm your password."));
            });
        }

        [TestCase("not-an-email")]
        [TestCase("student@")]
        public void Validate_InvalidEmail_FailsWithEmailError(string email)
        {
            // Arrange
            var model = CreateValidModel();
            model.Email = email;

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Enter a valid email address."), Is.True);
        }

        [TestCase("1234567")]
        [TestCase("abc")]
        public void Validate_ShortPassword_FailsMinLengthValidation(string password)
        {
            // Arrange
            var model = CreateValidModel();
            model.Password = password;
            model.ConfirmPassword = password;

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Password must be at least 8 characters."), Is.True);
        }

        [Test]
        public void Validate_MismatchedConfirmPassword_FailsCompareValidation()
        {
            // Arrange
            var model = CreateValidModel();
            model.Password = "Password123!";
            model.ConfirmPassword = "DifferentPassword123!";

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Passwords do not match."), Is.True);
        }
    }
}