using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Biome.GameStates.Editor
{
    /// <summary>
    /// The state generator core: lays <c>&lt;StateId&gt;State</c> and <c>&lt;StateId&gt;StateInstaller</c> from the
    /// package's <c>Templates~/States</c>. No menu, no config: the window of this package and a host's own tooling call it.
    /// </summary>
    public static class GameStateGenerator
    {
        /// <summary>The state template file.</summary>
        public const string StateTemplate = "State.cs.txt";

        /// <summary>The state installer template file.</summary>
        public const string InstallerTemplate = "StateInstaller.cs.txt";

        /// <summary>The templates folder, relative to the package root.</summary>
        public const string TemplatesFolder = "Templates~/States";

        /// <summary>The rule a state id follows: a PascalCase identifier segment.</summary>
        public const string IdRule = "^[A-Z][A-Za-z0-9]*$";

        private static readonly Regex s_idRegex = new Regex(IdRule);

        /// <summary>The absolute path of the package's state templates, wherever the package resolved; null when it is not found.</summary>
        public static string TemplatesPath
        {
            get
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(GameStateGenerator).Assembly);
                return package == null ? null : Path.Combine(package.resolvedPath, TemplatesFolder);
            }
        }

        /// <summary>True when <paramref name="stateId"/> is a PascalCase identifier segment.</summary>
        public static bool IsValidStateId(string stateId)
        {
            return !string.IsNullOrEmpty(stateId) && s_idRegex.IsMatch(stateId);
        }

        /// <summary>Replaces the <c>{{StateId}}</c> and <c>{{Namespace}}</c> tokens of a template.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="template"/> is null.</exception>
        public static string Render(string template, string stateId, string ns)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            return template
                .Replace("\r\n", "\n")
                .Replace("{{StateId}}", stateId)
                .Replace("{{Namespace}}", ns);
        }

        /// <summary>
        /// Writes the state and installer files into <paramref name="folder"/> (project-relative) and returns their paths.
        /// The caller refreshes the asset database.
        /// </summary>
        /// <param name="stateId">The state id; the types are named after it.</param>
        /// <param name="ns">The namespace of the generated types.</param>
        /// <param name="folder">The target folder, project-relative; it must not exist.</param>
        /// <param name="templatesDirAbsolute">The templates folder; <see cref="TemplatesPath"/> when null.</param>
        /// <exception cref="ArgumentException">The state id is not a valid PascalCase identifier, or the namespace is blank.</exception>
        /// <exception cref="InvalidOperationException">The target folder already exists, or the templates are not found.</exception>
        public static IReadOnlyList<string> Generate(string stateId, string ns, string folder, string templatesDirAbsolute = null)
        {
            if (!IsValidStateId(stateId))
            {
                throw new ArgumentException($"invalid state id '{stateId}' — expected {IdRule}", nameof(stateId));
            }

            if (string.IsNullOrWhiteSpace(ns))
            {
                throw new ArgumentException("the namespace is blank", nameof(ns));
            }

            var templates = templatesDirAbsolute ?? TemplatesPath;
            if (templates == null || !Directory.Exists(templates))
            {
                throw new InvalidOperationException($"the state templates are not found ({templates ?? TemplatesFolder})");
            }

            var target = Absolute(folder);
            if (Directory.Exists(target))
            {
                throw new InvalidOperationException($"folder '{folder}' already exists");
            }

            var stateText = Render(File.ReadAllText(Path.Combine(templates, StateTemplate)), stateId, ns);
            var installerText = Render(File.ReadAllText(Path.Combine(templates, InstallerTemplate)), stateId, ns);

            Directory.CreateDirectory(target);
            var utf8 = new UTF8Encoding(false);
            var statePath = folder + "/" + stateId + "State.cs";
            var installerPath = folder + "/" + stateId + "StateInstaller.cs";
            File.WriteAllText(Absolute(statePath), stateText, utf8);
            File.WriteAllText(Absolute(installerPath), installerText, utf8);
            return new List<string> { statePath, installerPath };
        }

        /// <summary>Project-relative path to absolute.</summary>
        public static string Absolute(string projectRelative)
        {
            return Path.Combine(Directory.GetParent(Application.dataPath).FullName, projectRelative);
        }
    }
}
