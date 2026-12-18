using NUnit.Framework;
using SliceRush.EditorTools;

namespace SliceRush.Tests.EditMode
{
    /// <summary>The version code, the signing rules and the command line of the Android build.</summary>
    public sealed class BuildVersionTests
    {
        [Test]
        public void TheVersionCodeIsTheNumberOfTags()
        {
            Assert.That(BuildVersion.CodeFromTagList("day-01\nday-02\nday-03\n"), Is.EqualTo(3));
            Assert.That(BuildVersion.CodeFromTagList("day-01\r\nday-02\r\n"), Is.EqualTo(2));
            Assert.That(BuildVersion.CodeFromTagList("day-01"), Is.EqualTo(1));
        }

        [Test]
        public void BlankLinesAreNotTags()
        {
            Assert.That(BuildVersion.CodeFromTagList("day-01\n\n  \nday-02\n\n"), Is.EqualTo(2));
        }

        [Test]
        public void NoTagsGiveTheMinimumCode()
        {
            Assert.That(BuildVersion.CodeFromTagList(string.Empty), Is.EqualTo(BuildVersion.Minimum));
            Assert.That(BuildVersion.CodeFromTagList(null), Is.EqualTo(BuildVersion.Minimum));
            Assert.That(BuildVersion.CodeFromTagList("\n\n"), Is.EqualTo(BuildVersion.Minimum));
            Assert.That(BuildVersion.Minimum, Is.GreaterThanOrEqualTo(1), "Google Play needs a code of at least 1.");
        }

        [Test]
        public void EveryNewTagRaisesTheCode()
        {
            int before = BuildVersion.CodeFromTagList("day-01\nday-02");
            int after = BuildVersion.CodeFromTagList("day-01\nday-02\nday-03");
            Assert.That(after, Is.EqualTo(before + 1));
        }

        [Test]
        public void ThisRepositoryHasAVersionCode()
        {
            int code = BuildVersion.FromGit(System.IO.Directory.GetParent(UnityEngine.Application.dataPath).FullName, out string warning);
            Assert.That(code, Is.GreaterThanOrEqualTo(1), warning);
        }
    }

    public sealed class BuildSigningTests
    {
        private const string Secret = "hunter2-do-not-log";

        private static System.Func<string, string> Env(params string[] names)
        {
            return name => System.Array.IndexOf(names, name) >= 0 ? (name == BuildSigning.KeystorePathVariable ? "/keys/slicerush.keystore" : Secret) : null;
        }

        private static readonly string[] All =
        {
            BuildSigning.KeystorePathVariable, BuildSigning.KeystorePasswordVariable,
            BuildSigning.KeyAliasVariable, BuildSigning.KeyPasswordVariable
        };

        [Test]
        public void AllFourVariablesGiveTheKeystore()
        {
            bool ok = BuildSigning.TryResolve(Env(All), false, out BuildSigning signing, out string problem);
            Assert.That(ok, Is.True, problem);
            Assert.That(signing.UseKeystore, Is.True);
            Assert.That(signing.KeystorePath, Is.EqualTo("/keys/slicerush.keystore"));
            Assert.That(signing.KeyAlias, Is.EqualTo(Secret));
        }

        [Test]
        public void AReleaseBuildWithNoVariablesFailsAndNamesAllFour()
        {
            bool ok = BuildSigning.TryResolve(Env(), false, out _, out string problem);
            Assert.That(ok, Is.False);
            foreach (string name in All)
            {
                Assert.That(problem, Does.Contain(name));
            }
        }

        [Test]
        public void ADevelopmentBuildWithNoVariablesUsesTheDebugKey()
        {
            bool ok = BuildSigning.TryResolve(Env(), true, out BuildSigning signing, out string problem);
            Assert.That(ok, Is.True, problem);
            Assert.That(signing.UseKeystore, Is.False);
        }

        [Test]
        public void SomeVariablesAreAMistakeEvenForADevelopmentBuild()
        {
            bool ok = BuildSigning.TryResolve(
                Env(BuildSigning.KeystorePathVariable, BuildSigning.KeyAliasVariable), true, out _, out string problem);
            Assert.That(ok, Is.False);
            Assert.That(problem, Does.Contain(BuildSigning.KeystorePasswordVariable));
            Assert.That(problem, Does.Contain(BuildSigning.KeyPasswordVariable));
            Assert.That(problem, Does.Not.Contain(BuildSigning.KeystorePathVariable + ","), "Only what is missing is named.");
        }

        [Test]
        public void AnEmptyVariableCountsAsMissing()
        {
            System.Func<string, string> env = name => name == BuildSigning.KeyPasswordVariable ? string.Empty : Secret;
            bool ok = BuildSigning.TryResolve(env, false, out _, out string problem);
            Assert.That(ok, Is.False);
            Assert.That(problem, Does.Contain(BuildSigning.KeyPasswordVariable));
        }

        [Test]
        public void NoMessageEverContainsAValue()
        {
            BuildSigning.TryResolve(Env(BuildSigning.KeystorePathVariable), false, out _, out string problem);
            Assert.That(problem, Does.Not.Contain(Secret));
            Assert.That(problem, Does.Not.Contain("/keys/slicerush.keystore"));
        }
    }

    public sealed class BuildArgumentsTests
    {
        [Test]
        public void NoOptionsGiveAReleaseBuildInTheDefaultFolder()
        {
            BuildArguments arguments = BuildArguments.Parse(new[] { "Unity", "-batchmode", "-quit" });
            Assert.That(arguments.Development, Is.False);
            Assert.That(arguments.Output, Is.EqualTo("Builds/Android"));
        }

        [Test]
        public void TheDevelopmentFlagAndTheOutputFolderAreRead()
        {
            BuildArguments arguments = BuildArguments.Parse(new[] { "-batchmode", "-sliceDevelopment", "-sliceOutput", "/tmp/out", "-quit" });
            Assert.That(arguments.Development, Is.True);
            Assert.That(arguments.Output, Is.EqualTo("/tmp/out"));
        }

        [Test]
        public void AnOutputFlagWithNothingAfterItIsIgnored()
        {
            Assert.That(BuildArguments.Parse(new[] { "-sliceOutput" }).Output, Is.EqualTo("Builds/Android"));
            Assert.That(BuildArguments.Parse(new[] { "-sliceOutput", " " }).Output, Is.EqualTo("Builds/Android"));
        }
    }
}
