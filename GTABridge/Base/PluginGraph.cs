using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace GTABridge
{
    /// <summary>
    /// Turns the plugin types found in the plugin folder into the order they are constructed in,
    /// dropping the ones whose declared dependencies are not going to be loaded.
    ///
    /// <para>
    /// The rules live here — not in <see cref="PluginsLoader"/> — so they can be tested without
    /// the game, the same way <see cref="PluginManifest"/> holds the "why was it skipped"
    /// rules. Every decision produces a message: a plugin that does not load must never fail
    /// silently.
    /// </para>
    ///
    /// <list type="bullet">
    ///   <item><c>[PluginOptions(Priority = n)]</c>: lower first, default 0, ties keep the
    ///   original order (the order the assemblies were found in).</item>
    ///   <item><c>[PluginOptions(DependsOn = "A,B")]</c>: the plugin is skipped when any
    ///   dependency is missing, disabled or itself skipped. A dependency of a lower priority is
    ///   still constructed first.</item>
    /// </list>
    /// </summary>
    public static class PluginGraph
    {
        /// <summary>
        /// Orders <paramref name="plugins"/> and removes the ones with unmet dependencies.
        /// </summary>
        /// <param name="plugins">Plugin types, in discovery order.</param>
        /// <param name="messages">Receives one human-readable line per skipped plugin (may be null).</param>
        public static IList<Type> Resolve(IList<Type> plugins, IList<string> messages)
        {
            var candidates = new List<Type>(plugins ?? new List<Type>());

            // Dependencies are resolved first, and iteratively: dropping B because its own
            // dependency is missing must also drop A, which depends on B.
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (Type candidate in candidates.ToList())
                {
                    string missing;
                    if (!TryFindMissingDependency(candidate, candidates, out missing))
                        continue;

                    candidates.Remove(candidate);
                    if (messages != null)
                        messages.Add(PluginsLoader.DescribePlugin(candidate) +
                                     " skipped: missing dependency '" + missing + "'");
                    changed = true;
                }
            }

            // Stable sort by priority (LINQ OrderBy is stable).
            List<Type> ordered = candidates
                .OrderBy(PriorityOf)
                .ToList();

            // A dependency always comes before its dependent, even if its priority is higher.
            for (int pass = 0; pass < ordered.Count * ordered.Count; pass++)
            {
                bool moved = false;
                for (int i = 0; i < ordered.Count; i++)
                {
                    foreach (string dependency in DependenciesOf(ordered[i]))
                    {
                        int j = IndexOf(ordered, dependency, i);
                        if (j <= i)
                            continue;

                        Type movedPlugin = ordered[j];
                        ordered.RemoveAt(j);
                        ordered.Insert(i, movedPlugin);
                        moved = true;
                        break;
                    }
                    if (moved)
                        break;
                }
                if (!moved)
                    break;
            }

            return ordered;
        }

        /// <summary>Identifiers a plugin answers to (its declared <c>Id</c> and its class name).</summary>
        public static IEnumerable<string> IdentifiersOf(Type plugin)
        {
            if (plugin == null)
                yield break;

            yield return plugin.Name;

            PluginInfoAttribute info = plugin.GetCustomAttribute<PluginInfoAttribute>();
            if (info != null && !string.IsNullOrEmpty(info.Id))
                yield return info.Id;
        }

        /// <summary>Declared dependencies of a plugin, split and trimmed (never null).</summary>
        public static string[] DependenciesOf(Type plugin)
        {
            var options = plugin == null ? null : plugin.GetCustomAttribute<PluginOptionsAttribute>();
            if (options == null || string.IsNullOrEmpty(options.DependsOn))
                return new string[0];

            return options.DependsOn
                .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(entry => entry.Trim())
                .Where(entry => entry.Length > 0)
                .ToArray();
        }

        /// <summary>Declared load priority (0 when there is no <see cref="PluginOptionsAttribute"/>).</summary>
        public static int PriorityOf(Type plugin)
        {
            var options = plugin == null ? null : plugin.GetCustomAttribute<PluginOptionsAttribute>();
            return options == null ? 0 : options.Priority;
        }

        private static bool TryFindMissingDependency(Type plugin, IList<Type> candidates, out string missing)
        {
            missing = null;
            foreach (string dependency in DependenciesOf(plugin))
            {
                // Depending on itself is a typo that must not drop (or hang) the plugin.
                if (AnswersTo(plugin, dependency))
                    continue;

                bool found = false;
                foreach (Type candidate in candidates)
                {
                    if (candidate == plugin)
                        continue;

                    if (AnswersTo(candidate, dependency))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    missing = dependency;
                    return true;
                }
            }
            return false;
        }

        private static bool AnswersTo(Type plugin, string identifier)
        {
            foreach (string candidate in IdentifiersOf(plugin))
            {
                if (string.Equals(candidate, identifier, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Index of the plugin answering to <paramref name="identifier"/>, or -1.</summary>
        private static int IndexOf(IList<Type> plugins, string identifier, int ignoreIndex)
        {
            for (int i = 0; i < plugins.Count; i++)
            {
                if (i == ignoreIndex)
                    continue;

                if (AnswersTo(plugins[i], identifier))
                    return i;
            }
            return -1;
        }
    }
}
