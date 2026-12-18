using LagU.Models;
using NUnit.Framework;

namespace LagU.Tests
{
    [TestFixture]
    public class ErrorViewModelTests
    {
        [Test]
        public void Defaults_NewErrorViewModel_HasNullRequestIdAndFalseShowRequestId()
        {
            // Arrange & Act
            var model = new ErrorViewModel();

            // Assert
            Assert.That(model.RequestId, Is.Null);
            Assert.That(model.ShowRequestId, Is.False);
        }

        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("req-12345", true)]
        [TestCase("   ", true)]
        public void ShowRequestId_VariousRequestIds_ReturnsExpectedValue(
            string? requestId,
            bool expectedShowRequestId)
        {
            // Arrange
            var model = new ErrorViewModel { RequestId = requestId };

            // Act
            bool actual = model.ShowRequestId;

            // Assert
            Assert.That(actual, Is.EqualTo(expectedShowRequestId));
        }
    }
}