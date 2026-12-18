using System;
using LagU.Models;
using NUnit.Framework;

namespace LagU.Tests
{
    [TestFixture]
    public class PasswordResetTokenTests
    {
        [Test]
        public void Constructor_ValidArguments_SetsPropertiesAndInitialState()
        {
            // Arrange
            DateTime beforeCreate = DateTime.UtcNow;
            DateTime expiresAt = DateTime.UtcNow.AddHours(1);

            // Act
            var token = new PasswordResetToken(42, "hash_abc123", expiresAt);
            DateTime afterCreate = DateTime.UtcNow;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(token.UserId, Is.EqualTo(42));
                Assert.That(token.TokenHash, Is.EqualTo("hash_abc123"));
                Assert.That(token.ExpiresAtUtc, Is.EqualTo(expiresAt));
                Assert.That(token.UsedAtUtc, Is.Null);
                Assert.That(token.CreatedAtUtc, Is.GreaterThanOrEqualTo(beforeCreate));
                Assert.That(token.CreatedAtUtc, Is.LessThanOrEqualTo(afterCreate));
                Assert.That(token.IsUsable, Is.True);
            });
        }

        [Test]
        public void IsUsable_FutureExpirationAndUnused_ReturnsTrue()
        {
            // Arrange
            var token = new PasswordResetToken(7, "sha256_hash", DateTime.UtcNow.AddMinutes(30));

            // Act
            bool usable = token.IsUsable;

            // Assert
            Assert.That(usable, Is.True);
        }

        [Test]
        public void IsUsable_ExpiredToken_ReturnsFalse()
        {
            // Arrange
            var token = new PasswordResetToken(7, "sha256_hash", DateTime.UtcNow.AddMinutes(-1));

            // Act
            bool usable = token.IsUsable;

            // Assert
            Assert.That(usable, Is.False);
        }

        [Test]
        public void MarkUsed_ValidToken_SetsUsedAtUtcAndMakesTokenUnusable()
        {
            // Arrange
            var token = new PasswordResetToken(7, "sha256_hash", DateTime.UtcNow.AddHours(1));
            DateTime beforeMark = DateTime.UtcNow;

            // Act
            token.MarkUsed();
            DateTime afterMark = DateTime.UtcNow;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(token.UsedAtUtc, Is.Not.Null);
                Assert.That(token.UsedAtUtc!.Value, Is.GreaterThanOrEqualTo(beforeMark));
                Assert.That(token.UsedAtUtc!.Value, Is.LessThanOrEqualTo(afterMark));
                Assert.That(token.IsUsable, Is.False);
            });
        }
    }
}