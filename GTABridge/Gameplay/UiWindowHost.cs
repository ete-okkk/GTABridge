using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Windows.Forms;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Builds a subclass of the mod's form that is created with <c>WS_EX_NOACTIVATE</c> and
    /// shown without activation.
    ///
    /// <para>
    /// Why a generated subclass and not just <c>SetWindowLong</c>: Windows decides whether a
    /// window may take the focus <b>when the window is created</b>. Setting the style afterwards
    /// (what <see cref="UiWindow{TForm}"/> used to do) is enough for clicks, but the first
    /// <c>ShowWindow</c> still activates the window. That is harmless in a normal process and
    /// not harmless here: the mod lives inside <c>gta-vc.exe</c>, it <i>is</i> the foreground
    /// process, so the window takes the focus, Vice City receives <c>WA_INACTIVE</c> and opens
    /// its pause menu once. The fix is the style present at creation plus
    /// <c>ShowWithoutActivation</c>, which is exactly what a hand-written form did with
    /// <c>CreateParams</c>.
    /// </para>
    ///
    /// <para>
    /// Requiring the mod to inherit from a helper form would move that problem to the Windows
    /// Forms designer (it has to load the base type), so the subclass is emitted at runtime
    /// instead and the mod keeps a plain <see cref="Form"/>. If the form is sealed or the type
    /// cannot be emitted, <see cref="Build"/> returns <c>null</c> and the caller uses the form
    /// as it is.
    /// </para>
    /// </summary>
    internal static class UiWindowHost
    {
        private const int WS_EX_NOACTIVATE = 0x08000000;

        /// <summary>
        /// Returns a subclass of <paramref name="formType"/> that is created without activation,
        /// or <c>null</c> when a subclass cannot be built.
        /// </summary>
        internal static Type Build(Type formType)
        {
            if (formType == null || formType.IsSealed || formType.IsAbstract)
                return null;

            MethodInfo showWithoutActivation = FindGetter(typeof(Form), "ShowWithoutActivation");
            MethodInfo createParams = FindGetter(formType, "CreateParams");
            MethodInfo getExStyle = typeof(CreateParams).GetProperty("ExStyle").GetGetMethod();
            MethodInfo setExStyle = typeof(CreateParams).GetProperty("ExStyle").GetSetMethod();

            if (showWithoutActivation == null || createParams == null ||
                getExStyle == null || setExStyle == null)
                return null;

            AssemblyBuilder assembly = AppDomain.CurrentDomain.DefineDynamicAssembly(
                new AssemblyName("GTABridge.UiWindow." + formType.Name + "." +
                    Guid.NewGuid().ToString("N")),
                AssemblyBuilderAccess.Run);

            TypeBuilder type = assembly.DefineDynamicModule("GTABridge.UiWindow")
                .DefineType(formType.Name + "_NoActivate",
                    TypeAttributes.Public | TypeAttributes.Sealed, formType);
            type.DefineDefaultConstructor(MethodAttributes.Public);

            // protected override bool ShowWithoutActivation { get { return true; } }
            MethodBuilder property = type.DefineMethod("get_ShowWithoutActivation",
                MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig |
                MethodAttributes.SpecialName, typeof(bool), Type.EmptyTypes);
            ILGenerator il = property.GetILGenerator();
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);
            type.DefineMethodOverride(property, showWithoutActivation);

            // protected override CreateParams CreateParams
            // {
            //     get { CreateParams cp = base.CreateParams; cp.ExStyle |= WS_EX_NOACTIVATE; return cp; }
            // }
            MethodBuilder create = type.DefineMethod("get_CreateParams",
                MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig |
                MethodAttributes.SpecialName, typeof(CreateParams), Type.EmptyTypes);
            il = create.GetILGenerator();
            LocalBuilder local = il.DeclareLocal(typeof(CreateParams));
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, createParams);          // base.CreateParams (not virtual)
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ldloc_0);                     // cp.ExStyle |= WS_EX_NOACTIVATE
            il.Emit(OpCodes.Callvirt, getExStyle);
            il.Emit(OpCodes.Ldc_I4, WS_EX_NOACTIVATE);
            il.Emit(OpCodes.Or);
            il.Emit(OpCodes.Callvirt, setExStyle);
            il.Emit(OpCodes.Ldloc_0);
            il.Emit(OpCodes.Ret);
            type.DefineMethodOverride(create, createParams);

            return type.CreateType();
        }

        /// <summary>
        /// Finds the getter of a property declared by <paramref name="type"/> or any of its base
        /// types (the first declaration wins, so a form that overrides it is respected).
        /// </summary>
        private static MethodInfo FindGetter(Type type, string name)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                PropertyInfo property = current.GetProperty(name, BindingFlags.Instance |
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (property != null)
                    return property.GetGetMethod(true);
            }

            return null;
        }
    }
}
