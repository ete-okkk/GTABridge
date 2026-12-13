using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace GTABridge.ViceCity
{
    public partial class CEntity
    {
        public int BaseAddress;

        public CEntity(IntPtr address)
        {
            BaseAddress = address.ToInt32();
        }

        /// <summary>
        /// Sets the entity model index through the virtual <c>SetModelIndex(uint)</c>, so the
        /// most-derived override runs (<c>CPed</c> refreshes the ped stats and animation data,
        /// <c>CVehicle</c> rebuilds its components). Calling <c>0x4898B0</c> directly is
        /// <c>CEntity::SetModelIndex</c> and skips that work; use the <c>uint</c> overload
        /// directly when you have a model id.
        /// </summary>
        /// <param name="modelIndex">Model ID to be set, Note: You must load the model using <see cref="CStreaming"/> functions</param>
        public virtual void SetModelIndex(short modelIndex)
        {
            SetModelIndex((uint)(ushort)modelIndex);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private CRect GetBoundRectImpl(uint offset)
        {
            CRect result = default;
            GetBoundRect(ref result);
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private CVector GetBoundCentreImpl(uint offset)
        {
            CVector result = default;
            GetBoundCentre(ref result);
            return result;
        }
    }

}
