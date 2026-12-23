using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Entities;

namespace BelzontWE.Tests.Systems
{
    [TestFixture]
    public class WEUpdateGroupSubscriptionsTests
    {
        private Assembly Foreign => typeof(object).Assembly;

        [SetUp]
        public void SetUp() => WEUpdateGroupSubscriptions.ResetForTests();

        [Test]
        public void Subscribe_Notify_ExactMatch_ReceivesPromotedCondition()
        {
            uint receivedB = 0, receivedF = 0;
            Entity receivedSubject = Entity.Null;
            WEUpdateGroupSubscriptions.Subscribe(Foreign, 0x00001001u, 0xffffffffu, (b, f, s) =>
            {
                receivedB = b;
                receivedF = f;
                receivedSubject = s;
            });

            var promoted = new List<WEUpdateGroupMaskCondition>
            {
                WEUpdateGroupMaskCondition.Exact(0x00001001u),
            };
            WEUpdateGroupSubscriptions.NotifyPromoted(promoted);

            Assert.AreEqual(0x00001001u, receivedB);
            Assert.AreEqual(0xffffffffu, receivedF);
            Assert.AreEqual(Entity.Null, receivedSubject);
        }

        [Test]
        public void Subscribe_Notify_MaskOverlap_FamilySubscriber()
        {
            int calls = 0;
            const uint routeFamilyBase = 0x00001000u;
            const uint routeFamilyMask = 0xfffff00u;
            WEUpdateGroupSubscriptions.Subscribe(Foreign, routeFamilyBase, routeFamilyMask, (_, _, _) => calls++);

            WEUpdateGroupSubscriptions.NotifyPromoted(new List<WEUpdateGroupMaskCondition>
            {
                WEUpdateGroupMaskCondition.Exact(0x00001004u),
            });

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Subscribe_Notify_DedupesSameConditionTwiceInList()
        {
            int calls = 0;
            WEUpdateGroupSubscriptions.Subscribe(Foreign, 0x00001004u, 0xffffffffu, (_, _, _) => calls++);

            var cond = WEUpdateGroupMaskCondition.Exact(0x00001004u);
            WEUpdateGroupSubscriptions.NotifyPromoted(new List<WEUpdateGroupMaskCondition> { cond, cond });

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Subscribe_Throws_DoesNotBreakOtherSubscribers()
        {
            int ok = 0;
            WEUpdateGroupSubscriptions.Subscribe(Foreign, 0x00001001u, 0xffffffffu, (_, _, _) => throw new InvalidOperationException("boom"));
            WEUpdateGroupSubscriptions.Subscribe(Foreign, 0x00001001u, 0xffffffffu, (_, _, _) => ok++);

            WEUpdateGroupSubscriptions.NotifyPromoted(new List<WEUpdateGroupMaskCondition>
            {
                WEUpdateGroupMaskCondition.Exact(0x00001001u),
            });

            Assert.AreEqual(1, ok);
        }

        [Test]
        public void Unsubscribe_RemovesAllForOwner()
        {
            int calls = 0;
            WEUpdateGroupSubscriptions.Subscribe(Foreign, 0x00001001u, 0xffffffffu, (_, _, _) => calls++);
            WEUpdateGroupSubscriptions.Unsubscribe(Foreign);

            WEUpdateGroupSubscriptions.NotifyPromoted(new List<WEUpdateGroupMaskCondition>
            {
                WEUpdateGroupMaskCondition.Exact(0x00001001u),
            });

            Assert.AreEqual(0, calls);
        }

        [Test]
        public void MasksOverlap_ExactVsExact_NoMatch()
        {
            Assert.IsFalse(WEUpdateGroupSubscriptions.MasksOverlap(0x00001001u, 0xffffffffu, 0x00001002u, 0xffffffffu));
        }
    }
}