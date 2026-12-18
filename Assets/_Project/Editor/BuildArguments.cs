using System;

namespace SliceRush.EditorTools
{
    /// <summary>The options a build takes on the command line, after Unity's own.</summary>
    internal readonly struct BuildArguments
    {
        /// <summary>The flag for a development build.</summary>
        public const string DevelopmentFlag = "-sliceDevelopment";

        /// <summary>The flag that is followed by the folder to build into.</summary>
        public const string OutputFlag = "-sliceOutput";

        /// <summary>Where builds go when nothing says otherwise. Not in version control.</summary>
        public const string DefaultOutput = "Builds/Android";

        private BuildArguments(bool development, string output)
        {
            Development = development;
            Output = output;
        }

        /// <summary>True for a development build.</summary>
        public bool Development { get; }

        /// <summary>The folder to build into, relative to the project or absolute.</summary>
        public string Output { get; }

        /// <summary>Reads the options from a command line. What it doesn't know it leaves alone.</summary>
        /// <param name="args">The command line, as Unity gets it.</param>
        public static BuildArguments Parse(string[] args)
        {
            bool development = false;
            string output = DefaultOutput;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], DevelopmentFlag, StringComparison.Ordinal))
                {
                    development = true;
                }
                else if (string.Equals(args[i], OutputFlag, StringComparison.Ordinal) && i + 1 < args.Length && !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    output = args[i + 1];
                    i++;
                }
            }

            return new BuildArguments(development, output);
        }
    }
}
