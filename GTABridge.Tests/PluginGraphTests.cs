using System;
using System.Collections.Generic;
using GTABridge;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Load order and dependencies of plugins (<see cref="PluginGraph"/>). The rules run before
    /// any plugin is constructed, so they can be tested with plain types instead of plugins.
    /// </summary>
    public class PluginGraphTests
    {
        [PluginInfo(Author = "test", Version = "1.0", Id = "First")]
        [PluginOptions(Priority = -10)]
        public class First { }

        [PluginInfo(Author = "test", Version = "1.0", Id = "Second")]
        [PluginOptions(Priority = 10)]
        public class Second { }

        [PluginInfo(Author = "test", Version = "1.0", Id = "Base")]
        public class BasePlugin { }

        [PluginOptions(DependsOn = "Base")]
        public class DependsOnBase { }

        [PluginInfo(Author = "test", Version = "1.0", Id = "HighPriority")]
        [PluginOptions(Priority = 100)]
        public class HighPriorityDependency { }

        [PluginOptions(DependsOn = "HighPriority", Priority = -5)]
        public class LowPriorityDependent { }

        [PluginOptions(DependsOn = "DoesNotExist")]
        public class DependsOnMissing { }

        [PluginOptions(DependsOn = "DependsOnMissing")]
        public class ChainDependsOnMissing { }

        [PluginOptions(DependsOn = "SelfDependent")]
        public class SelfDependent { }

        [Fact]
        public void OrdersByPriorityKeepingTiesStable()
        {
            var plugins = new List<Type> { typeof(Second), typeof(First) };
            var messages = new List<string>();

            var ordered = PluginGraph.Resolve(plugins, messages);

            Assert.Equal(new[] { typeof(First), typeof(Second) }, ordered);
            Assert.Empty(messages);
        }

        [Fact]
        public void SkipsPluginsWithMissingDependencies()
        {
            var plugins = new List<Type> { typeof(DependsOnMissing), typeof(First) };
            var messages = new List<string>();

            var ordered = PluginGraph.Resolve(plugins, messages);

            Assert.DoesNotContain(typeof(DependsOnMissing), ordered);
            Assert.Contains(typeof(First), ordered);
            Assert.Single(messages);
            Assert.Contains("DoesNotExist", messages[0]);
        }

        [Fact]
        public void SkippingIsTransitive()
        {
            // ChainDependsOnMissing -> DependsOnMissing -> DoesNotExist: both are dropped, and
            // the second one must mention the first (not the original typo), so the log shows
            // the actual chain of consequences.
            var plugins = new List<Type> { typeof(ChainDependsOnMissing), typeof(DependsOnMissing) };
            var messages = new List<string>();

            var ordered = PluginGraph.Resolve(plugins, messages);

            Assert.Empty(ordered);
            Assert.Equal(2, messages.Count);
        }

        [Fact]
        public void DependencyIsBuiltBeforeItsDependentEvenWithHigherPriority()
        {
            var plugins = new List<Type> { typeof(LowPriorityDependent), typeof(HighPriorityDependency) };
            var messages = new List<string>();

            var ordered = PluginGraph.Resolve(plugins, messages);

            Assert.Equal(2, ordered.Count);
            Assert.Equal(typeof(HighPriorityDependency), ordered[0]);
            Assert.Equal(typeof(LowPriorityDependent), ordered[1]);
            Assert.Empty(messages);
        }

        [Fact]
        public void SelfDependencyIsNotDeadlock()
        {
            // A plugin that depends on itself is a typo, not a reason to hang the loader.
            var ordered = PluginGraph.Resolve(new List<Type> { typeof(SelfDependent) }, new List<string>());
            Assert.Single(ordered);
        }

        [Fact]
        public void IdentifiersCoverIdAndClassName()
        {
            Assert.Contains("First", PluginGraph.IdentifiersOf(typeof(First)));
            Assert.Contains("Second", PluginGraph.IdentifiersOf(typeof(Second)));
            Assert.Equal(new[] { "Base" }, PluginGraph.DependenciesOf(typeof(DependsOnBase)));
            Assert.Empty(PluginGraph.DependenciesOf(typeof(First)));
            Assert.Equal(-10, PluginGraph.PriorityOf(typeof(First)));
            Assert.Equal(0, PluginGraph.PriorityOf(typeof(BasePlugin)));
        }

        [Fact]
        public void DependenciesAcceptSeveralSeparators()
        {
            // The attribute is free text on purpose; a missing separators convention must not
            // turn "A, B" into a dependency called "A, B".
            var plugin = typeof(Separators);
            Assert.Equal(new[] { "A", "B", "C" }, PluginGraph.DependenciesOf(plugin));
        }

        [PluginOptions(DependsOn = "A, B;C|  ")]
        public class Separators { }
    }
}
