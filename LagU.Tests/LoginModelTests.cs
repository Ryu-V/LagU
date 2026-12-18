using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using LagU.Models;
using NUnit.Framework;

namespace LagU.Tests
{
    [TestFixture]
    public class LoginModelTests
    {
        private static IList<ValidationResult> ValidateModel(object model)
        {
            var results = new List<ValidationResult>();
            var context = new ValidationContext(model, serviceProvider: null, items: null);
            Validator.TryValidateObject(model, context, results, validateAllProperties: true);
            return results;
        }

        [Test]
        public void LoginModel_ValidIdentifierAndPassword_PassesValidation()
        {
            // Arrange
            var model = new LoginModel
            {
                Identifier = "ryoko@pup.edu.ph",
                Password = "StrongPassword123!",
                RememberMe = true
            };

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results, Is.Empty);
            Assert.That(model.RememberMe, Is.True);
        }

        [Test]
        public void LoginModel_MissingIdentifier_FailsWithExpectedMessage()
        {
            // Arrange
            var model = new LoginModel
            {
                Identifier = string.Empty,
                Password = "StrongPassword123!"
            };

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Full name or email is required."), Is.True);
        }

        [Test]
        public void LoginModel_MissingPassword_FailsWithExpectedMessage()
        {
            // Arrange
            var model = new LoginModel
            {
                Identifier = "Ryoko Victohay",
                Password = string.Empty
            };

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Password is required."), Is.True);
        }

        [Test]
        public void LoginModel_BothFieldsEmpty_ReturnsTwoValidationErrors()
        {
            // Arrange
            var model = new LoginModel();

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(model.RememberMe, Is.False);
        }

        [Test]
        public void LoginModel_WhitespaceOnlyIdentifier_FailsValidation()
        {
            // Arrange
            var model = new LoginModel
            {
                Identifier = "   ",
                Password = "StrongPassword123!"
            };

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Full name or email is required."), Is.True);
        }
    }
}