using System.ComponentModel;
using System.ComponentModel.Design;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Makes every component of a form loaded from its compiled type look owned by the designer.
    /// </summary>
    /// <remarks>
    /// <see cref="DesignSurface.BeginLoad(System.Type)"/> runs the form constructor, so the
    /// controls it creates are not created by the designer and the framework marks them as
    /// <see cref="InheritanceLevel.InheritedReadOnly"/>: the property grid shows them read-only,
    /// <c>ControlDesigner.SelectionRules</c> removes <c>Moveable</c>/<c>AllSizeable</c> and the
    /// standard move, resize, align and z-order commands ignore them.
    /// <para>
    /// That is the opposite of what this host needs: the whole point is editing the form that the
    /// plugin already has. Returning <see cref="InheritanceAttribute.NotInherited"/> for every
    /// component makes the framework treat the constructor's controls as its own, so the property
    /// grid, the selection handles and the commands work on them. The save path is still the
    /// diff against <see cref="DesignerSnapshot"/>, so nothing is regenerated.
    /// </para>
    /// </remarks>
    internal sealed class DesignerInheritanceService : IInheritanceService
    {
        private readonly IInheritanceService _inner;

        /// <summary>Wraps the service the surface created during the load.</summary>
        public DesignerInheritanceService(IInheritanceService inner)
        {
            _inner = inner;
        }

        /// <summary>Delegates the scan; it only runs while the surface is loading.</summary>
        public void AddInheritedComponents(IComponent component, IContainer container)
        {
            if (_inner != null)
                _inner.AddInheritedComponents(component, container);
        }

        /// <summary>Every component is editable, including the ones the constructor created.</summary>
        public InheritanceAttribute GetInheritanceAttribute(IComponent component)
        {
            return InheritanceAttribute.NotInherited;
        }
    }
}
