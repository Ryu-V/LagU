using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using LagU.Models;
using NUnit.Framework;

namespace LagU.Tests
{
    [TestFixture]
    public class ResetPasswordModelTests
    {
        private static IList<ValidationResult> ValidateModel(object model)
        {
            var results = new List<ValidationResult>();
            var context = new ValidationContext(model, serviceProvider: null, items: null);
            Validator.TryValidateObject(model, context, results, validateAllProperties: true);
            return results;
        }

        private static ResetPasswordModel CreateValidModel() => new()
        {
            Token = "reset-token-123",
            Password = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        };

        [Test]
        public void Defaults_NewResetPasswordModel_HasEmptyStrings()
        {
            // Arrange & Act
            var model = new ResetPasswordModel();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(model.Token, Is.EqualTo(string.Empty));
                Assert.That(model.Password, Is.EqualTo(string.Empty));
                Assert.That(model.ConfirmPassword, Is.EqualTo(string.Empty));
            });
        }

        [Test]
        public void Validate_ValidResetPassword_PassesValidation()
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
            var model = new ResetPasswordModel();

            // Act
            var results = ValidateModel(model);
            var messages = results.Select(r => r.ErrorMessage).ToList();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(results.Any(r => r.MemberNames.Contains(nameof(ResetPasswordModel.Token))), Is.True);
                Assert.That(messages, Does.Contain("Password is required."));
                Assert.That(messages, Does.Contain("Please confirm your password."));
            });
        }

        [TestCase("1234567")]
        [TestCase("short")]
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
            model.Password = "NewPassword123!";
            model.ConfirmPassword = "DifferentPassword123!";

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Passwords do not match."), Is.True);
        }
    }
}