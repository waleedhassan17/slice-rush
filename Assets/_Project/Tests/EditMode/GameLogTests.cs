using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using SliceRush.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.EditMode
{
    public sealed class GameLogTests
    {
        [TestCase(nameof(GameLog.Info))]
        [TestCase(nameof(GameLog.Warning))]
        [TestCase(nameof(GameLog.Error))]
        public void CallsAreKeptOnlyInTheEditorAndDevelopmentBuilds(string method)
        {
            Assert.That(ConditionsOf(method), Is.EquivalentTo(new[] { "UNITY_INCLUDE_INSTRUMENTATION", "DEBUG" }));
        }

        [Test]
        public void ExceptionsAreKeptInReleaseBuilds()
        {
            Assert.That(ConditionsOf(nameof(GameLog.Exception)), Is.Empty);
        }

        [Test]
        public void EveryCategoryHasItsOwnPrefix()
        {
            foreach (LogCategory category in Enum.GetValues(typeof(LogCategory)))
            {
                LogAssert.Expect(LogType.Log, $"[{category}] hello");
                GameLog.Info(category, "hello");
            }
        }

        private static string[] ConditionsOf(string method)
        {
            return typeof(GameLog).GetMethod(method)
                .GetCustomAttributes(typeof(ConditionalAttribute), false)
                .Cast<ConditionalAttribute>()
                .Select(attribute => attribute.ConditionString)
                .ToArray();
        }
    }
}
