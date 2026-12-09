using System;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Generates the name of a control created from the toolbox (<c>button1</c>, <c>uiButton1</c>,
    /// …), the same way the WinForms designer does.
    /// </summary>
    /// <remarks>
    /// A <see cref="DesignSurface"/> loaded from a compiled type does not register an
    /// <see cref="INameCreationService"/>, so a control added with <c>IToolboxUser.ToolPicked</c>
    /// would keep an empty name and the save path could not write it. The host adds this service
    /// to the surface container; it only needs the container that the designer passes in.
    /// </remarks>
    internal sealed class DesignerNameCreationService : INameCreationService
    {
        public string CreateName(IContainer container, Type dataType)
        {
            if (container == null)
                throw new ArgumentNullException(nameof(container));
            if (dataType == null)
                throw new ArgumentNullException(nameof(dataType));

            string baseName = ToFieldName(dataType.Name);
            int index = 1;
            while (container.Components[baseName + index.ToString(CultureInfo.InvariantCulture)] != null)
                index++;

            return baseName + index.ToString(CultureInfo.InvariantCulture);
        }

        public bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;
            if (!char.IsLetter(name[0]) && name[0] != '_')
                return false;

            for (int i = 1; i < name.Length; i++)
            {
                if (!char.IsLetterOrDigit(name[i]) && name[i] != '_')
                    return false;
            }

            return true;
        }

        public void ValidateName(string name)
        {
            if (!IsValidName(name))
                throw new ArgumentException("'" + name + "' is not a valid control name.", nameof(name));
        }

        private static string ToFieldName(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return "control";

            // UiButton -> uiButton, Button -> button, SplitContainer -> splitContainer.
            int start = 0;
            while (start < typeName.Length && typeName[start] == '_')
                start++;

            if (start >= typeName.Length)
                return "control";

            string name = typeName.Substring(start);
            int upper = 0;
            while (upper < name.Length && char.IsUpper(name[upper]))
                upper++;

            // Keep the last capital when the whole name is uppercase (UI -> ui, not u).
            int lower = upper > 1 && upper < name.Length ? upper - 1 : upper;
            if (lower == 0)
                lower = 1;

            return name.Substring(0, lower).ToLowerInvariant() + name.Substring(lower);
        }
    }
}
