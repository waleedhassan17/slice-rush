using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Works out the Android version code. The code is the number of git tags, so every tagged day makes a higher one,
    /// and Google Play only needs a code that goes up with each upload.
    /// </summary>
    internal static class BuildVersion
    {
        /// <summary>The code when there is no git to ask, or no tag yet. Google Play wants at least 1.</summary>
        public const int Minimum = 1;

        /// <summary>Counts the tags in the output of <c>git tag --list</c>: one name a line, blank lines ignored.</summary>
        /// <param name="tagList">The output.</param>
        /// <returns>The number of tags, but at least <see cref="Minimum"/>.</returns>
        public static int CodeFromTagList(string tagList)
        {
            if (string.IsNullOrWhiteSpace(tagList))
            {
                return Minimum;
            }

            int count = 0;
            foreach (string line in tagList.Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    count++;
                }
            }

            return Math.Max(Minimum, count);
        }

        /// <summary>Asks git for the tags of the repository that holds the project.</summary>
        /// <param name="projectPath">The project folder.</param>
        /// <param name="warning">Why git could not be asked, or null.</param>
        /// <returns>The version code.</returns>
        public static int FromGit(string projectPath, out string warning)
        {
            warning = null;
            try
            {
                var start = new ProcessStartInfo("git", "tag --list")
                {
                    WorkingDirectory = projectPath,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                using (Process git = Process.Start(start))
                {
                    string output = git.StandardOutput.ReadToEnd();
                    git.WaitForExit();
                    if (git.ExitCode != 0)
                    {
                        warning = $"git exited with code {git.ExitCode}, so the version code is {Minimum}.";
                        return Minimum;
                    }

                    return CodeFromTagList(output);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is System.ComponentModel.Win32Exception)
            {
                warning = $"git could not be run ({exception.Message}), so the version code is {Minimum}.";
                return Minimum;
            }
        }
    }
}
