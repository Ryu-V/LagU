using System;
using LagU.Models;
using NUnit.Framework;

namespace LagU.Tests
{
    [TestFixture]
    public class StallModelTests
    {
        private static Stall CreateTestStall()
        {
            var seller = new AppUser("  Ryoko Victohay  ", "  RYOKO@PUP.EDU.PH  ", UserRoles.Seller);
            return new Stall(seller, "Lagoon Corner", "Food");
        }

        [Test]
        public void AppUser_Constructor_TrimsAndNormalizesRoleAndInitials()
        {
            // Arrange & Act
            var buyer = new AppUser("  Juan Dela Cruz  ", "  BUYER@PUP.EDU.PH  ", UserRoles.Buyer);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(buyer.FullName, Is.EqualTo("Juan Dela Cruz"));
                Assert.That(buyer.Email, Is.EqualTo("buyer@pup.edu.ph"));
                Assert.That(buyer.Role, Is.EqualTo(UserRoles.Buyer));
                Assert.That(buyer.IsSeller, Is.False);
                Assert.That(buyer.FirstName, Is.EqualTo("Juan"));
                Assert.That(buyer.Initials, Is.EqualTo("JD"));
            });
        }

        [Test]
        public void Stall_Likes_NeverGoBelowZero()
        {
            // Arrange
            var stall = CreateTestStall();

            // Act
            stall.RemoveLike();
            stall.AddLike();
            stall.AddLike();
            stall.RemoveLike();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(stall.LikesToday, Is.EqualTo(1));
                Assert.That(stall.LikesDelta, Is.EqualTo(1));
            });
        }

        [Test]
        public void Stall_CommentsLifecycle_UpdatesCountersAndSyncsReplies()
        {
            // Arrange
            var stall = CreateTestStall();
            var now = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);
            var comment = stall.AddComment("Campus Buyer", "  Is sisig available?  ", now);

            // Act
            bool replied = stall.ReplyToComment(comment.Id, "Yes, fresh batch.");
            bool missingReply = stall.ReplyToComment(99999, "Nobody");
            var removed = stall.RemoveComment(comment.Id, now);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(comment.Body, Is.EqualTo("Is sisig available?"));
                Assert.That(replied, Is.True);
                Assert.That(missingReply, Is.False);
                Assert.That(removed, Is.SameAs(comment));
                Assert.That(stall.Comments, Is.Empty);
                Assert.That(stall.CommentsToday, Is.EqualTo(0));
                Assert.That(stall.UnansweredComments, Is.EqualTo(0));
            });
        }

        [Test]
        public void Stall_ItemsAndStatus_UpdateCountsAndLabels()
        {
            // Arrange
            var stall = CreateTestStall();
            var item = stall.AddItem("  Kwek-Kwek  ", 25);

            // Act
            stall.SetItemStatus(item.Id, ItemStatus.LowStock);
            string lowLabel = item.StatusLabel;
            string lowCss = item.StatusCss;

            stall.SetItemStatus(item.Id, ItemStatus.SoldOut);
            var removed = stall.RemoveItem(item.Id);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(item.Name, Is.EqualTo("Kwek-Kwek"));
                Assert.That(lowLabel, Is.EqualTo("Low stock"));
                Assert.That(lowCss, Is.EqualTo("low"));
                Assert.That(item.StatusLabel, Is.EqualTo("Sold out"));
                Assert.That(item.StatusCss, Is.EqualTo("sold"));
                Assert.That(removed, Is.SameAs(item));
                Assert.That(stall.ItemsTotal, Is.EqualTo(0));
                Assert.That(stall.ItemsAvailable, Is.EqualTo(0));
            });
        }

        [Test]
        public void Stall_PublishDailyPostAndHours_FormatsLocationAndPublicStatus()
        {
            // Arrange
            var stall = CreateTestStall();
            var opens = new TimeOnly(8, 30);
            var closes = new TimeOnly(17, 0);
            var now = new DateTime(2026, 12, 18, 8, 35, 0);

            // Act
            stall.PublishDailyPost("PUP Lagoon, Near benches", opens, closes, "Fresh snacks", now);
            string openStatus = stall.PublicStatus;
            stall.ToggleOpen();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(stall.Location, Is.EqualTo("PUP Lagoon, Near benches"));
                Assert.That(stall.HoursText, Is.EqualTo("8:30 AM–5:00 PM"));
                Assert.That(openStatus, Is.EqualTo("Open now"));
                Assert.That(stall.IsOpen, Is.False);
                Assert.That(stall.PublicStatus, Is.EqualTo("Opens at 8:30 AM"));
            });
        }

        [Test]
        public void StallMessage_FactoryMethods_SetFlagsAndMarkRead()
        {
            // Arrange
            var sentAt = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

            // Act
            var buyerMsg = StallMessage.FromBuyer(1, 10, "Buyer", "Available?", sentAt);
            var sellerMsg = StallMessage.FromSeller(1, 10, "Buyer", "Yes", sentAt.AddMinutes(1));
            buyerMsg.MarkRead();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(buyerMsg.IsFromSeller, Is.False);
                Assert.That(buyerMsg.IsRead, Is.True);
                Assert.That(sellerMsg.IsFromSeller, Is.True);
                Assert.That(sellerMsg.IsRead, Is.True);
            });
        }

        [Test]
        public void BuyerMessagesViewModel_UnreadConversationsCount_CountsThreadsWithUnread()
        {
            // Arrange
            var vm = new BuyerMessagesViewModel();
            vm.Threads.Add(new BuyerConversationThread { StallName = "Stall A", UnreadCount = 2 });
            vm.Threads.Add(new BuyerConversationThread { StallName = "Stall B", UnreadCount = 0 });
            vm.Threads.Add(new BuyerConversationThread { StallName = "Stall C", UnreadCount = 1 });

            // Act
            int unread = vm.UnreadConversationsCount;
            string displayName = vm.Threads[0].DisplayName;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(unread, Is.EqualTo(2));
                Assert.That(displayName, Is.EqualTo("Stall A"));
            });
        }
    }
}