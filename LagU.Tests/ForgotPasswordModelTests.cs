using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using LagU.Models;
using NUnit.Framework;

namespace LagU.Tests
{
    [TestFixture]
    public class ForgotPasswordModelTests
    {
        private static IList<ValidationResult> ValidateModel(object model)
        {
            var results = new List<ValidationResult>();
            var context = new ValidationContext(model, serviceProvider: null, items: null);
            Validator.TryValidateObject(model, context, results, validateAllProperties: true);
            return results;
        }

        [Test]
        public void Defaults_NewForgotPasswordModel_HasEmptyEmail()
        {
            // Arrange & Act
            var model = new ForgotPasswordModel();

            // Assert
            Assert.That(model.Email, Is.EqualTo(string.Empty));
        }

        [TestCase("student@pup.edu.ph")]
        [TestCase("ryoko.victohay@lagu.local")]
        public void Validate_ValidEmail_PassesValidation(string email)
        {
            // Arrange
            var model = new ForgotPasswordModel { Email = email };

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results, Is.Empty);
        }

        [Test]
        public void Validate_EmptyEmail_FailsWithRequiredError()
        {
            // Arrange
            var model = new ForgotPasswordModel { Email = "" };

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Email address is required."), Is.True);
        }

        [TestCase("not-an-email")]
        [TestCase("student@")]
        [TestCase("@pup.edu.ph")]
        public void Validate_InvalidEmailFormat_FailsWithEmailAddressError(string email)
        {
            // Arrange
            var model = new ForgotPasswordModel { Email = email };

            // Act
            var results = ValidateModel(model);

            // Assert
            Assert.That(results.Any(r => r.ErrorMessage == "Enter a valid email address."), Is.True);
        }
    }
}