using System;
using System.CodeDom;
using System.CodeDom.Compiler;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.CSharp;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Turns a property value into the C# expression that the designer writes, using the same
    /// CodeDom serializers as the framework (<c>Color.FromArgb</c>, <c>new Size(...)</c>,
    /// <c>new string[] { ... }</c>, enum members, …).
    /// </summary>
    /// <remarks>
    /// The generated text is identical to the one a <c>*.Designer.cs</c> uses, so replacing a
    /// value does not reformat the statement. Numbers are formatted with the invariant culture:
    /// a Spanish machine must still write <c>1.5F</c> and not <c>1,5F</c>.
    /// </remarks>
    internal sealed class DesignerValueWriter : IDisposable
    {
        private readonly DesignerSerializationManager _manager;
        private readonly IDisposable _session;
        private readonly CSharpCodeProvider _provider;

        public DesignerValueWriter()
        {
            _manager = new DesignerSerializationManager();
            _session = _manager.CreateSession();
            _provider = new CSharpCodeProvider();
        }

        /// <summary>
        /// Whether a value belongs to the subset the designer can write back. Kept type-based so
        /// capturing a snapshot does not have to serialize every property.
        /// </summary>
        public static bool CanWrite(object value)
        {
            if (value == null)
                return true;

            Type type = value.GetType();
            if (value is string || value is char || value is bool)
                return true;
            if (type.IsPrimitive || type.IsEnum || type == typeof(decimal))
                return true;

            if (type == typeof(Color) || type == typeof(Point) || type == typeof(PointF) ||
                type == typeof(Size) || type == typeof(SizeF) || type == typeof(Rectangle) ||
                type == typeof(RectangleF) || type == typeof(Padding) || type == typeof(Font) ||
                type == typeof(DateTime) || type == typeof(TimeSpan) || type == typeof(Guid))
                return true;

            if (type.IsArray)
            {
                Type element = type.GetElementType();
                return element != null &&
                       (element.IsPrimitive || element.IsEnum || element == typeof(string) ||
                        element == typeof(Color) || element == typeof(decimal));
            }

            // References, images and other resources need a resource file, which D1.4 does not
            // write yet: leaving them out is safer than corrupting the form.
            return false;
        }

        /// <summary>Writes <paramref name="value"/> as a C# expression.</summary>
        public bool TryWrite(object value, out string expression)
        {
            expression = null;

            if (value == null)
            {
                expression = "null";
                return true;
            }

            if (!CanWrite(value))
                return false;

            CodeDomSerializer serializer =
                _manager.GetSerializer(value.GetType(), typeof(CodeDomSerializer)) as CodeDomSerializer;
            if (serializer == null)
                return false;

            object data;
            try
            {
                data = serializer.Serialize(_manager, value);
            }
            catch (Exception)
            {
                return false;
            }

            CodeExpression node = data as CodeExpression;
            if (node == null)
                return false;

            StringWriter writer = new StringWriter(CultureInfo.InvariantCulture);
            _provider.GenerateCodeFromExpression(node, writer, new CodeGeneratorOptions());

            string text = writer.ToString();
            if (string.IsNullOrEmpty(text))
                return false;

            // A reference to a control is not a value: the designer resolves it through the
            // container and writes it as a field, not as a literal.
            if (text.IndexOf("this.", StringComparison.Ordinal) >= 0 ||
                text.IndexOf("base.", StringComparison.Ordinal) >= 0)
                return false;

            expression = text;
            return true;
        }

        public void Dispose()
        {
            if (_session != null)
                _session.Dispose();
            _provider.Dispose();
        }
    }
}
