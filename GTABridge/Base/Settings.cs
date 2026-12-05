using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace GTABridge
{
    /// <summary>
    /// Per-plugin configuration, read from a JSON file next to the plugin.
    ///
    /// <para>
    /// A plugin declares a plain class with public fields or properties and default values;
    /// <see cref="Get{T}(string)"/> fills it from disk, keeping the default of every value the
    /// file does not mention. A missing file is not an error (the defaults are the
    /// configuration), and a malformed file is reported in the log and also falls back to the
    /// defaults: a typo in a configuration must never prevent the game from starting.
    /// </para>
    ///
    /// <para>
    /// File lookup, in order (relative to the folder that holds the assembly which declares the
    /// settings class, i.e. the plugin folder that holds <c>MiMod.net.dll</c>):
    /// </para>
    /// <list type="number">
    ///   <item><c>&lt;id&gt;.json</c></item>
    ///   <item><c>&lt;id&gt;/plugin.json</c></item>
    /// </list>
    ///
    /// <code>
    /// public sealed class MySettings
    /// {
    ///     public int SpawnDistance = 5;           // default, used when the file has no such key
    ///     public string Message = "Hello";
    ///     public bool DrawHud = true;
    /// }
    ///
    /// var settings = Settings.Get&lt;MySettings&gt;();   // MiMod.json next to MiMod.net.dll
    /// </code>
    /// </summary>
    public static class Settings
    {
        /// <summary>
        /// Loads the settings of the calling plugin. The identifier is the assembly the
        /// settings class is declared in, without the <c>.net</c> suffix the SDK forces on
        /// plugin assemblies (<c>MiMod.net.dll</c> reads <c>MiMod.json</c>).
        ///
        /// <para>
        /// The type is used instead of the call stack on purpose: <c>GetCallingAssembly</c>
        /// depends on inlining, and a settings class reused by two plugins is, by definition,
        /// the configuration of the assembly that declares it.
        /// </para>
        /// </summary>
        /// <typeparam name="T">Settings class: public parameterless constructor, public fields/properties, default values.</typeparam>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static T Get<T>() where T : new()
        {
            return Get<T>(IdFromAssembly(typeof(T).Assembly));
        }

        /// <summary>
        /// Loads the settings of the plugin called <paramref name="id"/>.
        /// </summary>
        /// <typeparam name="T">Settings class with defaults.</typeparam>
        /// <param name="id">File name base (<c>MiMod</c> → <c>MiMod.json</c>).</param>
        public static T Get<T>(string id) where T : new()
        {
            T settings = new T();
            if (string.IsNullOrEmpty(id))
                id = typeof(T).Name;

            JsonValue root;
            string file;
            if (!TryReadObject(id, typeof(T).Assembly, "using defaults", out root, out file))
                return settings;

            var problems = new List<string>();
            int applied = SettingsBinder.Fill(settings, root, string.Empty, problems);

            foreach (string problem in problems)
                Diagnostics.Warn("[settings] " + id + ": " + problem);

            Diagnostics.Info("[settings] " + id + ": " + applied + " value(s) from " + Path.GetFileName(file));
            return settings;
        }

        /// <summary>
        /// Re-reads the settings file over an instance that already exists, so a plugin can
        /// apply changes without restarting the game. Only the keys present in the file are
        /// touched: a value removed from the JSON keeps whatever the target had (unlike
        /// <see cref="Get{T}()"/>, which starts from a fresh instance with the defaults).
        /// </summary>
        /// <typeparam name="T">Settings class of the target; decides the file name.</typeparam>
        /// <param name="target">Instance to update. Left untouched when the file is missing or invalid.</param>
        /// <returns><c>true</c> when the file was read and applied (even with zero keys); <c>false</c> otherwise.</returns>
        /// <remarks>
        /// Call it from the game thread (for example <c>OnTick</c>) after a key press or a
        /// file watch, never from a background watcher: the fields belong to the plugin and
        /// the rest of the SDK assumes the game thread.
        /// </remarks>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool Reload<T>(T target) where T : class
        {
            if (target == null)
                throw new ArgumentNullException("target");
            return Reload(target, IdFromAssembly(typeof(T).Assembly));
        }

        /// <summary>
        /// Same as <see cref="Reload{T}(T)"/> but reading the file of the plugin called
        /// <paramref name="id"/>.
        /// </summary>
        /// <typeparam name="T">Settings class of the target.</typeparam>
        /// <param name="target">Instance to update.</param>
        /// <param name="id">File name base (<c>MiMod</c> → <c>MiMod.json</c>).</param>
        public static bool Reload<T>(T target, string id) where T : class
        {
            if (target == null)
                throw new ArgumentNullException("target");
            if (string.IsNullOrEmpty(id))
                id = typeof(T).Name;

            JsonValue root;
            string file;
            if (!TryReadObject(id, typeof(T).Assembly, "keeping the current values", out root, out file))
                return false;

            var problems = new List<string>();
            int applied = SettingsBinder.Fill(target, root, string.Empty, problems);

            foreach (string problem in problems)
                Diagnostics.Warn("[settings] " + id + ": " + problem);

            Diagnostics.Info("[settings] " + id + ": reloaded " + applied + " value(s) from " +
                             Path.GetFileName(file));
            return true;
        }

        /// <summary>
        /// Reads <c>&lt;id&gt;.json</c> (or <c>&lt;id&gt;/plugin.json</c>) next to
        /// <paramref name="owner"/> and checks that it is a JSON object. Returns false after
        /// logging why, so both <see cref="Get{T}(string)"/> and
        /// <see cref="Reload{T}(T, string)"/> can fall back to what they already have.
        /// </summary>
        private static bool TryReadObject(string id, Assembly owner, string fallback,
                                          out JsonValue root, out string file)
        {
            root = null;
            file = FindFile(id, owner);
            if (file == null)
            {
                Diagnostics.Debug("[settings] " + id + ": no file, " + fallback);
                return false;
            }

            string text;
            try
            {
                text = File.ReadAllText(file);
            }
            catch (Exception ex)
            {
                Diagnostics.Warn("[settings] " + id + ": cannot read " + file + " (" + ex.Message +
                                 "); " + fallback);
                return false;
            }

            string error;
            if (!JsonValue.TryParse(text, out root, out error) || root == null)
            {
                Diagnostics.Warn("[settings] " + id + ": " + Path.GetFileName(file) +
                                 " is not valid JSON (" + error + "); " + fallback);
                root = null;
                return false;
            }

            if (root.Kind != JsonKind.Object)
            {
                Diagnostics.Warn("[settings] " + id + ": " + Path.GetFileName(file) +
                                 " must contain a JSON object; " + fallback);
                root = null;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Folder that holds the settings file: the one of the assembly that declares the
        /// settings class (the plugin's <c>X.net.dll</c>). Falls back to the SDK folder and,
        /// last, to the parent of the log folder, for assemblies compiled in memory
        /// (<see cref="SourceCompiler"/>), whose <see cref="Assembly.Location"/> is empty.
        /// </summary>
        private static string DirectoryFrom(Assembly owner)
        {
            string directory = LocationOf(owner);
            if (!string.IsNullOrEmpty(directory))
                return directory;

            directory = LocationOf(Assembly.GetExecutingAssembly());
            if (!string.IsNullOrEmpty(directory))
                return directory;

            string logs = Diagnostics.Directory;
            if (!string.IsNullOrEmpty(logs))
                return Path.GetDirectoryName(logs.TrimEnd(Path.DirectorySeparatorChar));

            return null;
        }

        private static string LocationOf(Assembly assembly)
        {
            if (assembly == null)
                return null;
            try
            {
                string location = assembly.Location;
                return string.IsNullOrEmpty(location) ? null : Path.GetDirectoryName(location);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string FindFile(string id, Assembly owner)
        {
            string directory = DirectoryFrom(owner);
            if (string.IsNullOrEmpty(directory))
                return null;

            try
            {
                string flat = Path.Combine(directory, id + ".json");
                if (File.Exists(flat))
                    return flat;

                string nested = Path.Combine(Path.Combine(directory, id), "plugin.json");
                if (File.Exists(nested))
                    return nested;
            }
            catch (Exception)
            {
                // An invalid identifier is a bug in the caller; defaults are still a valid answer.
            }

            return null;
        }

        /// <summary>
        /// Assembly name without the <c>.net</c> suffix (and without <c>.dll</c>), which is the
        /// name the SDK gives to a plugin assembly (<c>MiMod.net</c> → <c>MiMod</c>).
        /// </summary>
        private static string IdFromAssembly(Assembly assembly)
        {
            try
            {
                string name = assembly.GetName().Name;
                if (name.EndsWith(".net", StringComparison.OrdinalIgnoreCase))
                    name = name.Substring(0, name.Length - 4);
                if (name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                    name = name.Substring(0, name.Length - 4);
                return name;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Maps a parsed JSON object onto the fields and properties of a settings class. Kept
    /// separate from <see cref="Settings"/> so it can be tested without touching the disk or
    /// the log.
    /// </summary>
    public static class SettingsBinder
    {
        /// <summary>
        /// Fills <paramref name="target"/> from <paramref name="source"/> and returns how many
        /// members were set. Unmatched keys are added to <paramref name="problems"/>; a bad
        /// value is reported there too and leaves the default in place.
        /// </summary>
        public static int Fill(object target, JsonValue source, string prefix, IList<string> problems)
        {
            if (target == null || source == null || source.Kind != JsonKind.Object)
                return 0;

            int count = 0;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsInitOnly || field.IsLiteral)
                    continue;
                seen.Add(field.Name);

                JsonValue value = Lookup(source, field.Name);
                if (value == null)
                    continue;

                if (Apply(target, field, field.FieldType, value, Join(prefix, field.Name), problems))
                    count++;
            }

            foreach (PropertyInfo property in target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!property.CanWrite || property.GetSetMethod() == null || property.GetIndexParameters().Length != 0)
                    continue;
                seen.Add(property.Name);

                JsonValue value = Lookup(source, property.Name);
                if (value == null)
                    continue;

                if (Apply(target, property, property.PropertyType, value, Join(prefix, property.Name), problems))
                    count++;
            }

            foreach (string key in source.Members.Keys)
            {
                if (!seen.Contains(key))
                    problems.Add("unknown key '" + Join(prefix, key) + "'");
            }

            return count;
        }

        /// <summary>Member lookup that also accepts <c>pascalCase</c> written as <c>camelCase</c>.</summary>
        private static JsonValue Lookup(JsonValue source, string name)
        {
            JsonValue value = source[name];
            if (value != null)
                return value;

            if (name.Length == 0)
                return null;

            string camel = char.ToLowerInvariant(name[0]) + name.Substring(1);
            return source[camel];
        }

        private static string Join(string prefix, string name)
        {
            return string.IsNullOrEmpty(prefix) ? name : prefix + "." + name;
        }

        private static bool Apply(object target, MemberInfo member, Type memberType, JsonValue value,
            string path, IList<string> problems)
        {
            object converted;
            if (!TryConvert(value, memberType, path, problems, out converted))
                return false;

            try
            {
                var field = member as FieldInfo;
                if (field != null)
                    field.SetValue(target, converted);
                else
                    ((PropertyInfo)member).SetValue(target, converted, null);
                return true;
            }
            catch (Exception ex)
            {
                problems.Add("cannot set '" + path + "' (" + ex.Message + ")");
                return false;
            }
        }

        /// <summary>
        /// Converts a JSON value to <paramref name="type"/>: primitives, enums (by name or
        /// number), strings, nested objects and arrays/lists of those.
        /// </summary>
        private static bool TryConvert(JsonValue value, Type type, string path, IList<string> problems,
            out object result)
        {
            result = null;

            if (value.Kind == JsonKind.Null)
                return true; // explicit null: keep the default (the member is simply not set)

            if (type == typeof(string))
            {
                if (value.Kind == JsonKind.String)
                {
                    result = value.Text;
                    return true;
                }
                problems.Add("'" + path + "' expects a string, found " + value.Describe());
                return false;
            }

            if (type == typeof(bool))
            {
                if (value.Kind == JsonKind.Bool)
                {
                    result = value.Bool;
                    return true;
                }
                problems.Add("'" + path + "' expects true/false, found " + value.Describe());
                return false;
            }

            if (type.IsEnum)
            {
                if (value.Kind == JsonKind.String)
                {
                    try
                    {
                        result = Enum.Parse(type, value.Text, true);
                        return true;
                    }
                    catch (Exception)
                    {
                        problems.Add("'" + path + "' expects one of the " + type.Name +
                                     " names, found '" + value.Text + "'");
                        return false;
                    }
                }
                if (value.Kind == JsonKind.Number)
                {
                    result = Enum.ToObject(type, (int)value.Number);
                    return true;
                }
                problems.Add("'" + path + "' expects an " + type.Name + " name or number, found " + value.Describe());
                return false;
            }

            if (IsNumber(type))
            {
                if (value.Kind != JsonKind.Number)
                {
                    problems.Add("'" + path + "' expects a number, found " + value.Describe());
                    return false;
                }
                try
                {
                    result = Convert.ChangeType(value.Number, type, System.Globalization.CultureInfo.InvariantCulture);
                    return true;
                }
                catch (Exception)
                {
                    problems.Add("'" + path + "' does not fit in " + type.Name + " (" + value.Number + ")");
                    return false;
                }
            }

            if (type.IsArray && value.Kind == JsonKind.Array)
            {
                Type element = type.GetElementType();
                Array array = Array.CreateInstance(element, value.Items.Count);
                for (int i = 0; i < value.Items.Count; i++)
                {
                    object item;
                    if (!TryConvert(value.Items[i], element, path + "[" + i + "]", problems, out item))
                        return false;
                    array.SetValue(item, i);
                }
                result = array;
                return true;
            }

            if (type.IsClass && value.Kind == JsonKind.Object)
            {
                object nested;
                try
                {
                    nested = Activator.CreateInstance(type);
                }
                catch (Exception)
                {
                    problems.Add("'" + path + "' cannot be filled: " + type.Name +
                                 " needs a public parameterless constructor");
                    return false;
                }
                Fill(nested, value, path, problems);
                result = nested;
                return true;
            }

            problems.Add("'" + path + "': type " + type.Name + " is not supported by the settings loader");
            return false;
        }

        private static bool IsNumber(Type type)
        {
            return type == typeof(int) || type == typeof(uint) || type == typeof(short) ||
                   type == typeof(ushort) || type == typeof(byte) || type == typeof(sbyte) ||
                   type == typeof(long) || type == typeof(ulong) || type == typeof(float) ||
                   type == typeof(double) || type == typeof(decimal);
        }
    }
}
