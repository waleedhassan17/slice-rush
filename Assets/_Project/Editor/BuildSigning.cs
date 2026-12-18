using System;
using System.Collections.Generic;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Reads where the release keystore is and its passwords from environment variables, so none of them is ever in
    /// the repository or in a log. Nothing here ever puts a value in a message: only the names of variables.
    /// </summary>
    internal readonly struct BuildSigning
    {
        /// <summary>The path of the keystore file.</summary>
        public const string KeystorePathVariable = "SLICERUSH_KEYSTORE_PATH";

        /// <summary>The keystore's password.</summary>
        public const string KeystorePasswordVariable = "SLICERUSH_KEYSTORE_PASS";

        /// <summary>The name of the key in the keystore.</summary>
        public const string KeyAliasVariable = "SLICERUSH_KEY_ALIAS";

        /// <summary>The key's password.</summary>
        public const string KeyPasswordVariable = "SLICERUSH_KEY_PASS";

        private static readonly string[] AllVariables =
        {
            KeystorePathVariable, KeystorePasswordVariable, KeyAliasVariable, KeyPasswordVariable
        };

        private BuildSigning(bool useKeystore, string path, string storePassword, string alias, string keyPassword)
        {
            UseKeystore = useKeystore;
            KeystorePath = path;
            KeystorePassword = storePassword;
            KeyAlias = alias;
            KeyPassword = keyPassword;
        }

        /// <summary>False means the build is signed with Unity's debug key.</summary>
        public bool UseKeystore { get; }

        /// <summary>The path of the keystore file. Null without a keystore.</summary>
        public string KeystorePath { get; }

        /// <summary>The keystore's password. Never log it.</summary>
        public string KeystorePassword { get; }

        /// <summary>The key's name.</summary>
        public string KeyAlias { get; }

        /// <summary>The key's password. Never log it.</summary>
        public string KeyPassword { get; }

        /// <summary>
        /// Decides how to sign. A release build needs all four variables. A development build may have none of them and
        /// then uses the debug key; having only some of them is always a mistake.
        /// </summary>
        /// <param name="read">Reads an environment variable. Returns null or empty if it is not set.</param>
        /// <param name="development">True for a development build.</param>
        /// <param name="signing">What to sign with, when this returns true.</param>
        /// <param name="problem">What is wrong, when this returns false. Names variables, never values.</param>
        public static bool TryResolve(Func<string, string> read, bool development, out BuildSigning signing, out string problem)
        {
            var missing = new List<string>();
            foreach (string name in AllVariables)
            {
                if (string.IsNullOrEmpty(read(name)))
                {
                    missing.Add(name);
                }
            }

            signing = default;
            problem = null;
            if (missing.Count == 0)
            {
                signing = new BuildSigning(
                    true, read(KeystorePathVariable), read(KeystorePasswordVariable), read(KeyAliasVariable), read(KeyPasswordVariable));
                return true;
            }

            if (missing.Count == AllVariables.Length && development)
            {
                signing = new BuildSigning(false, null, null, null, null);
                return true;
            }

            problem = missing.Count == AllVariables.Length
                ? "A release build must be signed. Set " + string.Join(", ", AllVariables)
                    + " (see README.md, Creating a keystore), or build with -sliceDevelopment to use the debug key."
                : "The signing variables are incomplete. Not set: " + string.Join(", ", missing) + ".";
            return false;
        }
    }
}
