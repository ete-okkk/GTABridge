using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical inline <see cref="CEntity"/> accessors from plugin-sdk <c>CEntity.h</c>
    /// (<c>GetColModel</c>, <c>GetBoundRadius</c>, <c>GetHeading</c>, <c>SetPosition</c>,
    /// <c>TransformFromObjectSpace</c>). All of them first check <see cref="IsValid"/>.
    /// </summary>
    public partial class CEntity
    {
        private const int EntityColModelSize = 0x4C;

        /// <summary>
        /// <c>CEntity::GetColModel</c> (inline): the model's collision model, or null when the
        /// entity, its model or the colmodel pointer is not valid.
        /// </summary>
        public CColModel GetColModel()
        {
            if (!IsValid)
                return null;
            int modelIndex = ModelIndex;
            if (modelIndex < 0)
                return null;
            CBaseModelInfo info = CModelInfo.GetModelInfo(modelIndex);
            if (info == null)
                return null;
            IntPtr pointer = info.ColModel;
            if (pointer == IntPtr.Zero || !Memory.IsReadable(pointer, EntityColModelSize))
                return null;
            return new CColModel(pointer);
        }

        /// <summary>
        /// <c>CEntity::GetBoundRadius</c> (inline): the radius of the colmodel bounding sphere
        /// (0 when there is no colmodel).
        /// </summary>
        public float GetBoundRadius()
        {
            CColModel colModel = GetColModel();
            if (colModel == null)
                return 0f;
            return colModel.BoundSphere.m_fRadius;
        }

        /// <summary>
        /// <c>CEntity::GetHeading</c> (inline): heading of <c>GetForward()</c> in radians,
        /// <c>atan2(-forward.X, forward.Y)</c> (plugin-sdk <c>CVector::Heading</c>).
        /// </summary>
        public float GetHeading()
        {
            if (!IsValid)
                return 0f;
            CVector forward = Placement.GetForward();
            return (float)Math.Atan2(-(double)forward.X, (double)forward.Y);
        }

        /// <summary><c>CEntity::SetPosition(CVector)</c> (inline): writes the placement position.</summary>
        public void SetPosition(CVector position)
        {
            if (!IsValid)
                return;
            Placement.pos = position;
        }

        /// <summary><c>CEntity::SetPosition(float, float, float)</c> (inline).</summary>
        public void SetPosition(float x, float y, float z)
        {
            SetPosition(new CVector(x, y, z));
        }

        /// <summary>
        /// <c>CEntity::TransformFromObjectSpace</c> (inline): transforms an object-space offset
        /// to world space with the entity placement matrix (<c>CMatrix * CVector</c>).
        /// </summary>
        public CVector TransformFromObjectSpace(CVector offset)
        {
            if (!IsValid)
                return default(CVector);
            return Placement.TransformPoint(offset);
        }
    }
}
