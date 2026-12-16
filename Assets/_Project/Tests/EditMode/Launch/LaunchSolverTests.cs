using System;
using NUnit.Framework;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class LaunchSolverTests
    {
        private const int Launches = 10000;
        private const int ArcSamples = 400;
        private const float Tolerance = 1e-3f;

        // The Game scene's camera: 40 degrees vertical field of view, 10 units from the play plane.
        private const float CameraFieldOfView = 40f;
        private const float CameraDistance = 10f;

        private static readonly LaunchTuning DefaultTuning = new LaunchTuning(14f, 0.55f, 0.85f, 0.3f, 3.5f);

        [TestCase(16f, 9f)]
        [TestCase(20f, 9f)]
        public void TenThousandRandomLaunchesPeakInsideTheRangeAndStayInsideTheSides(float width, float height)
        {
            LaunchBounds bounds = BoundsFor(width / height);
            var inputs = new System.Random(20260101 + (int)width);
            var solverRandom = new System.Random(7);

            for (int i = 0; i < Launches; i++)
            {
                float radius = Between(inputs, 0.15f, 0.9f);
                float minFraction = Between(inputs, 0.3f, 0.8f);
                float maxFraction = Between(inputs, minFraction, 0.95f);
                var tuning = new LaunchTuning(
                    Between(inputs, 8f, 24f),
                    minFraction,
                    maxFraction,
                    Between(inputs, 0f, 1f),
                    Between(inputs, 0.5f, 10f));

                // Some starts are well outside the screen: the solver must move them in.
                float requestedX = Between(inputs, bounds.MinX - 3f, bounds.MaxX + 3f);

                bool solved = LaunchSolver.TrySolve(solverRandom, bounds, tuning, requestedX, radius, out LaunchResult launch);
                if (!solved)
                {
                    Assert.Fail($"Launch {i} found no solution.");
                }

                CheckLaunch(i, bounds, tuning, radius, launch);
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameLaunches()
        {
            LaunchBounds bounds = BoundsFor(16f / 9f);
            var first = new System.Random(99);
            var second = new System.Random(99);

            for (int i = 0; i < 200; i++)
            {
                float x = -6f + (i * 0.06f);
                LaunchSolver.TrySolve(first, bounds, DefaultTuning, x, 0.5f, out LaunchResult a);
                LaunchSolver.TrySolve(second, bounds, DefaultTuning, x, 0.5f, out LaunchResult b);
                Assert.That(a.VelocityX, Is.EqualTo(b.VelocityX));
                Assert.That(a.VelocityY, Is.EqualTo(b.VelocityY));
            }
        }

        [Test]
        public void DifferentSeedsGiveDifferentLaunches()
        {
            LaunchBounds bounds = BoundsFor(16f / 9f);
            LaunchSolver.TrySolve(new System.Random(1), bounds, DefaultTuning, 0f, 0.5f, out LaunchResult a);
            LaunchSolver.TrySolve(new System.Random(2), bounds, DefaultTuning, 0f, 0.5f, out LaunchResult b);
            Assert.That(a.VelocityY, Is.Not.EqualTo(b.VelocityY));
        }

        [Test]
        public void ASolveDrawsExactlyTwoNumbers()
        {
            LaunchBounds bounds = BoundsFor(16f / 9f);
            var used = new System.Random(5);
            var reference = new System.Random(5);

            LaunchSolver.TrySolve(used, bounds, DefaultTuning, 0f, 0.5f, out _);
            reference.NextDouble();
            reference.NextDouble();

            Assert.That(used.NextDouble(), Is.EqualTo(reference.NextDouble()));
        }

        [Test]
        public void AStartOutsideTheBoundsIsMovedInsideByTheRadius()
        {
            LaunchBounds bounds = BoundsFor(16f / 9f);
            const float Radius = 0.6f;

            LaunchSolver.TrySolve(new System.Random(1), bounds, DefaultTuning, 100f, Radius, out LaunchResult right);
            LaunchSolver.TrySolve(new System.Random(1), bounds, DefaultTuning, -100f, Radius, out LaunchResult left);

            Assert.That(right.StartX, Is.EqualTo(bounds.MaxX - Radius).Within(Tolerance));
            Assert.That(left.StartX, Is.EqualTo(bounds.MinX + Radius).Within(Tolerance));
        }

        [Test]
        public void ALaunchAtTheEdgeCanOnlyGoInwards()
        {
            LaunchBounds bounds = BoundsFor(16f / 9f);
            for (int seed = 0; seed < 100; seed++)
            {
                LaunchSolver.TrySolve(new System.Random(seed), bounds, DefaultTuning, 100f, 0.5f, out LaunchResult atRightEdge);
                Assert.That(atRightEdge.VelocityX, Is.LessThanOrEqualTo(0f));
            }
        }

        [Test]
        public void TheLaunchStartsFullyBelowTheScreenAndMovesUp()
        {
            LaunchBounds bounds = BoundsFor(16f / 9f);
            LaunchSolver.TrySolve(new System.Random(3), bounds, DefaultTuning, 0f, 0.5f, out LaunchResult launch);

            Assert.That(launch.StartY + 0.5f, Is.LessThan(bounds.Bottom));
            Assert.That(launch.VelocityY, Is.GreaterThan(0f));
        }

        [Test]
        public void BoundsNarrowerThanTheObjectHaveNoSolution()
        {
            var narrow = new LaunchBounds(-0.4f, 0.4f, -3f, 3f);

            Assert.That(LaunchSolver.TrySolve(new System.Random(1), narrow, DefaultTuning, 0f, 0.5f, out LaunchResult result), Is.False);
            Assert.That(result.VelocityY, Is.Zero);
        }

        [Test]
        public void BoundsExactlyAsWideAsTheObjectGiveAStraightUpLaunch()
        {
            var exact = new LaunchBounds(-0.5f, 0.5f, -3f, 3f);

            Assert.That(LaunchSolver.TrySolve(new System.Random(1), exact, DefaultTuning, 4f, 0.5f, out LaunchResult result), Is.True);
            Assert.That(result.VelocityX, Is.Zero.Within(Tolerance));
            Assert.That(result.StartX, Is.Zero.Within(Tolerance));
        }

        [Test]
        public void AnObjectTooTallForTheApexRangeHasNoSolution()
        {
            // The peak must be at least 95% of the way up, but a 3-unit radius needs the top of the object on screen.
            var tuning = new LaunchTuning(14f, 0.95f, 0.95f, 0.3f, 3.5f);
            LaunchBounds bounds = BoundsFor(16f / 9f);

            Assert.That(LaunchSolver.TrySolve(new System.Random(1), bounds, tuning, 0f, 3f, out _), Is.False);
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        [TestCase(float.NaN)]
        public void UnusableGravityHasNoSolution(float gravity)
        {
            var tuning = new LaunchTuning(gravity, 0.55f, 0.85f, 0.3f, 3.5f);
            Assert.That(
                LaunchSolver.TrySolve(new System.Random(1), BoundsFor(16f / 9f), tuning, 0f, 0.5f, out _), Is.False);
        }

        [Test]
        public void ARandomGeneratorIsRequired()
        {
            Assert.Throws<ArgumentNullException>(
                () => LaunchSolver.TrySolve(null, BoundsFor(16f / 9f), DefaultTuning, 0f, 0.5f, out _));
        }

        [Test]
        public void TheFlightTimeIsWhenTheArcIsBackAtTheStartHeight()
        {
            LaunchSolver.TrySolve(new System.Random(8), BoundsFor(16f / 9f), DefaultTuning, 0f, 0.5f, out LaunchResult launch);

            float height = Ballistics.HeightAt(launch.StartY, launch.VelocityY, DefaultTuning.Gravity, launch.FlightTime);

            Assert.That(height, Is.EqualTo(launch.StartY).Within(Tolerance));
        }

        private static void CheckLaunch(int index, LaunchBounds bounds, LaunchTuning tuning, float radius, LaunchResult launch)
        {
            // Everything below is worked out again from the velocity alone, not taken from the result.
            float left = bounds.MinX + radius;
            float right = bounds.MaxX - radius;
            float lowestApex = bounds.Bottom + (tuning.MinApexFraction * bounds.Height);
            float highestApex = Math.Min(bounds.Bottom + (tuning.MaxApexFraction * bounds.Height), bounds.Top - radius);

            float apex = launch.StartY + (launch.VelocityY * launch.VelocityY / (2f * tuning.Gravity));
            Require(index, apex >= lowestApex - Tolerance && apex <= highestApex + Tolerance, $"apex {apex} outside {lowestApex}..{highestApex}");
            Require(index, apex + radius <= bounds.Top + Tolerance, "the top of the object leaves the screen");
            Require(index, launch.StartY + radius <= bounds.Bottom + Tolerance, "starts on screen");
            Require(index, launch.VelocityY > 0f, "does not go up");
            Require(index, Math.Abs(launch.VelocityX) <= tuning.MaxHorizontalSpeed + Tolerance, "too fast sideways");
            Require(index, launch.StartX >= left - Tolerance && launch.StartX <= right + Tolerance, "starts outside the sides");

            float flight = 2f * launch.VelocityY / tuning.Gravity;
            float highest = float.MinValue;
            for (int s = 0; s <= ArcSamples; s++)
            {
                float t = flight * s / ArcSamples;
                float x = launch.StartX + (launch.VelocityX * t);
                float y = launch.StartY + (launch.VelocityY * t) - (0.5f * tuning.Gravity * t * t);
                Require(index, x >= left - Tolerance && x <= right + Tolerance, $"x {x} leaves {left}..{right} at t={t}");
                highest = Math.Max(highest, y);
            }

            Require(index, highest >= lowestApex - Tolerance * 10f && highest <= highestApex + Tolerance, $"sampled peak {highest} outside the range");
        }

        private static void Require(int index, bool condition, string message)
        {
            if (!condition)
            {
                Assert.Fail($"Launch {index}: {message}");
            }
        }

        private static LaunchBounds BoundsFor(float aspect)
        {
            Rect visible = CameraBoundsMath.VisibleRect(CameraFieldOfView, aspect, CameraDistance, Vector2.zero);
            return new LaunchBounds(visible.xMin, visible.xMax, visible.yMin, visible.yMax);
        }

        private static float Between(System.Random random, float low, float high)
        {
            return low + ((float)random.NextDouble() * (high - low));
        }
    }
}
