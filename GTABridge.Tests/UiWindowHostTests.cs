using System;
using System.Reflection;
using System.Windows.Forms;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The generated subclass behind <see cref="UiWindow{TForm}"/>. Windows only honours
    /// <c>WS_EX_NOACTIVATE</c> when the window is created with it, and the style must come from
    /// <c>CreateParams</c>: applying it with <c>SetWindowLong</c> afterwards is enough for clicks
    /// but the first show still activates the window and pauses Vice City.
    /// </summary>
    public class UiWindowHostTests
    {
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private static readonly Type FormType = typeof(Form);

        [Fact]
        public void TheGeneratedSubclassDerivesFromTheForm()
        {
            Type host = UiWindowHost.Build(FormType);

            Assert.NotNull(host);
            Assert.True(FormType.IsAssignableFrom(host));
            Assert.False(host.IsAbstract);
        }

        [Fact]
        public void TheWindowIsCreatedWithoutActivation()
        {
            Type host = UiWindowHost.Build(FormType);
            using (Form form = (Form)Activator.CreateInstance(host))
            {
                CreateParams parameters = (CreateParams)FormType
                    .GetProperty("CreateParams", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(form, null);

                Assert.Equal(WS_EX_NOACTIVATE, parameters.ExStyle & WS_EX_NOACTIVATE);
            }
        }

        [Fact]
        public void ShowDoesNotActivateTheWindow()
        {
            Type host = UiWindowHost.Build(FormType);
            using (Form form = (Form)Activator.CreateInstance(host))
            {
                bool showWithoutActivation = (bool)FormType
                    .GetProperty("ShowWithoutActivation",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(form, null);

                Assert.True(showWithoutActivation);
            }
        }

        [Fact]
        public void ASealedFormFallsBackToTheFormItself()
        {
            Assert.Null(UiWindowHost.Build(typeof(SealedForm)));
        }

        private sealed class SealedForm : Form
        {
        }
    }
}
