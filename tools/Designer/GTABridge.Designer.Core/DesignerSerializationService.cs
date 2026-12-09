using System;
using System.Collections;
using System.ComponentModel.Design.Serialization;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Adapts the surface's <see cref="ComponentSerializationService"/> to the
    /// <see cref="IDesignerSerializationService"/> that the standard cut/copy/paste commands use.
    /// </summary>
    /// <remarks>
    /// The design surface offers <see cref="ComponentSerializationService"/> but not
    /// <see cref="IDesignerSerializationService"/>, and <c>CommandSet.OnMenuCopy</c> asks for the
    /// latter before it puts anything on the clipboard. Visual Studio provides its own adapter;
    /// this is the same contract: <see cref="Serialize"/> returns the
    /// <see cref="SerializationStore"/> the service produced and <see cref="Deserialize"/> turns
    /// one back into the components.
    /// </remarks>
    internal sealed class DesignerSerializationService : IDesignerSerializationService
    {
        private readonly ComponentSerializationService _service;

        /// <summary>Creates the adapter over <paramref name="service"/>.</summary>
        public DesignerSerializationService(ComponentSerializationService service)
        {
            if (service == null)
                throw new ArgumentNullException(nameof(service));

            _service = service;
        }

        /// <summary>Serializes <paramref name="objects"/> into a store the clipboard can carry.</summary>
        public object Serialize(ICollection objects)
        {
            SerializationStore store = _service.CreateStore();
            using (store)
            {
                if (objects != null)
                {
                    foreach (object value in objects)
                    {
                        if (value != null)
                            _service.Serialize(store, value);
                    }
                }
            }

            return store;
        }

        /// <summary>Deserializes the store the clipboard carried back into components.</summary>
        public ICollection Deserialize(object serializationData)
        {
            SerializationStore store = serializationData as SerializationStore;
            if (store == null)
                return new object[0];

            return _service.Deserialize(store);
        }
    }
}
