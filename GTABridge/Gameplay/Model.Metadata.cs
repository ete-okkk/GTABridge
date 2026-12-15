using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Read-only metadata of a <see cref="Model"/> from its <c>CBaseModelInfo</c> (and the
    /// ped/vehicle subclasses). Every member returns its neutral default/null when the model is
    /// not bound, out of range or of another family, and validates the game thread before
    /// reading game memory. Streaming stays explicit: none of these load a model.
    /// </summary>
    public readonly partial struct Model
    {
        private const int ColModelSize = 0x4C;

        private CBaseModelInfo MetadataInfo(string operation)
        {
            if (!IsValid)
                return null;
            GameplayRuntime.EnsureGameThread();
            return CModelInfo.GetModelInfo(Id);
        }

        /// <summary>Internal .ide model name (<c>CBaseModelInfo::m_szName</c>, 21 chars).</summary>
        public string InfoName
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.InfoName");
                return info == null ? null : info.Name;
            }
        }

        /// <summary>Number of 2D effects (<c>m_nNum2dEffects</c>).</summary>
        public byte Num2dEffects
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.Num2dEffects");
                return info == null ? (byte)0 : info.Num2dEffects;
            }
        }

        /// <summary>2D effect index (<c>m_n2dEffectIndex</c>).</summary>
        public short Effect2dIndex
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.Effect2dIndex");
                return info == null ? (short)0 : info.Effect2dIndex;
            }
        }

        /// <summary>object.dat index (<c>m_nObjectDataIndex</c>).</summary>
        public short ObjectDataIndex
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.ObjectDataIndex");
                return info == null ? (short)0 : info.ObjectDataIndex;
            }
        }

        /// <summary>TXD dictionary index (<c>m_nTxdIndex</c>).</summary>
        public short TxdIndex
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.TxdIndex");
                return info == null ? (short)0 : info.TxdIndex;
            }
        }

        /// <summary>True when this model owns its collision model.</summary>
        public bool OwnsCollisionModel
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.OwnsCollisionModel");
                return info != null && info.DoWeOwnTheColModel;
            }
        }

        /// <summary>
        /// Collision model (<c>CBaseModelInfo::m_pColModel</c>) as a wrapper, or null when the
        /// model has none or the pointer is not readable.
        /// </summary>
        public CColModel ColModel
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.ColModel");
                if (info == null)
                    return null;
                IntPtr pointer = info.ColModel;
                if (pointer == IntPtr.Zero || !Memory.IsReadable(pointer, ColModelSize))
                    return null;
                return new CColModel(pointer);
            }
        }

        /// <summary>True when the model has a readable collision model.</summary>
        public bool HasColModel
        {
            get { return ColModel != null; }
        }

        /// <summary>Bounding sphere of the collision model (default when there is none).</summary>
        public CSphere BoundSphere
        {
            get
            {
                CColModel col = ColModel;
                return col == null ? default(CSphere) : col.BoundSphere;
            }
        }

        /// <summary>Bounding box of the collision model (default when there is none).</summary>
        public CBox BoundBox
        {
            get
            {
                CColModel col = ColModel;
                return col == null ? default(CBox) : col.BoundBox;
            }
        }

        /// <summary>Bounding sphere radius (<c>CColModel::m_boundSphere.m_fRadius</c>), or 0.</summary>
        public float BoundRadius
        {
            get
            {
                CColModel col = ColModel;
                return col == null ? 0f : col.BoundSphere.m_fRadius;
            }
        }

        /// <summary>Minimum corner of the bounding box (zero when there is no colmodel).</summary>
        public CVector BoundsMin
        {
            get
            {
                CColModel col = ColModel;
                return col == null ? default(CVector) : col.BoundBox.m_vecMin;
            }
        }

        /// <summary>Maximum corner of the bounding box (zero when there is no colmodel).</summary>
        public CVector BoundsMax
        {
            get
            {
                CColModel col = ColModel;
                return col == null ? default(CVector) : col.BoundBox.m_vecMax;
            }
        }

        /// <summary>Dimensions of the bounding box (<c>max - min</c>), or zero without a colmodel.</summary>
        public CVector Dimensions
        {
            get
            {
                CColModel col = ColModel;
                if (col == null)
                    return default(CVector);
                CBox box = col.BoundBox;
                return new CVector(box.m_vecMax.X - box.m_vecMin.X,
                    box.m_vecMax.Y - box.m_vecMin.Y,
                    box.m_vecMax.Z - box.m_vecMin.Z);
            }
        }

        /// <summary>Reads the bounding box corners; false when the model has no colmodel.</summary>
        public bool TryGetBounds(out CVector min, out CVector max)
        {
            CColModel col = ColModel;
            if (col == null)
            {
                min = default(CVector);
                max = default(CVector);
                return false;
            }
            CBox box = col.BoundBox;
            min = box.m_vecMin;
            max = box.m_vecMax;
            return true;
        }

        /// <summary>
        /// Vehicle game name (<c>CVehicleModelInfo::m_szGameName</c>, 10 chars), or null when
        /// the model is not a vehicle.
        /// </summary>
        public string GameName
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.GameName");
                CVehicleModelInfo vehicle = info as CVehicleModelInfo;
                return vehicle == null ? null : vehicle.GameName;
            }
        }

        /// <summary>Declared vehicle type (.ide), or <see cref="eVehicleType.VEHICLE_INVALID"/>.</summary>
        public eVehicleType VehicleType
        {
            get
            {
                CBaseModelInfo info = MetadataInfo("Model.VehicleType");
                CVehicleModelInfo vehicle = info as CVehicleModelInfo;
                return vehicle == null ? eVehicleType.VEHICLE_INVALID : vehicle.VehicleType;
            }
        }

        /// <summary>Vehicle class (<c>CVehicleModelInfo::m_nVehicleClass</c>), or -1.</summary>
        public int VehicleClass
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.VehicleClass") as CVehicleModelInfo;
                return vehicle == null ? -1 : vehicle.VehicleClass;
            }
        }

        /// <summary>Number of doors (<c>m_nNumDoors</c>), or -1 for non-vehicles.</summary>
        public int NumDoors
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.NumDoors") as CVehicleModelInfo;
                return vehicle == null ? -1 : vehicle.NumDoors;
            }
        }

        /// <summary>Wheel model index (<c>m_nWheelModelIndex</c>), or -1 for non-vehicles.</summary>
        public int WheelModelIndex
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.WheelModelIndex") as CVehicleModelInfo;
                return vehicle == null ? -1 : vehicle.WheelModelIndex;
            }
        }

        /// <summary>Wheel size (<c>m_fWheelSize</c>), or 0 for non-vehicles.</summary>
        public float WheelSize
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.WheelSize") as CVehicleModelInfo;
                return vehicle == null ? 0f : vehicle.WheelSize;
            }
        }

        /// <summary>Handling ID (<c>m_nHandlingId</c>), or -1 for non-vehicles.</summary>
        public int HandlingId
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.HandlingId") as CVehicleModelInfo;
                return vehicle == null ? -1 : vehicle.HandlingId;
            }
        }

        /// <summary>Number of extras (<c>m_nNumExtras</c>), or 0 for non-vehicles.</summary>
        public int NumExtras
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.NumExtras") as CVehicleModelInfo;
                return vehicle == null ? 0 : vehicle.NumExtras;
            }
        }

        /// <summary>Radio frequency (<c>m_nFrq</c>), or 0 for non-vehicles.</summary>
        public ushort RadioFrequency
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.RadioFrequency") as CVehicleModelInfo;
                return vehicle == null ? (ushort)0 : vehicle.Frq;
            }
        }

        /// <summary>Component rules (<c>m_nCompRules</c>), or 0 for non-vehicles.</summary>
        public uint ComponentRules
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.ComponentRules") as CVehicleModelInfo;
                return vehicle == null ? 0u : vehicle.CompRules;
            }
        }

        /// <summary>Bike steering angle (<c>m_fBikeSteerAngle</c>), or 0 for non-vehicles.</summary>
        public float BikeSteerAngle
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.BikeSteerAngle") as CVehicleModelInfo;
                return vehicle == null ? 0f : vehicle.BikeSteerAngle;
            }
        }

        /// <summary>Number of colour variations (<c>m_nNumColorVariations</c>), or 0.</summary>
        public int NumColorVariations
        {
            get
            {
                CVehicleModelInfo vehicle = MetadataInfo("Model.NumColorVariations") as CVehicleModelInfo;
                return vehicle == null ? 0 : vehicle.NumColorVariations;
            }
        }

        /// <summary>Ped animation group id (<c>CPedModelInfo::m_nAnigGroupId</c>), or 0.</summary>
        public uint PedAnimGroupId
        {
            get
            {
                CPedModelInfo ped = MetadataInfo("Model.PedAnimGroupId") as CPedModelInfo;
                return ped == null ? 0u : ped.AnimGroupId;
            }
        }

        /// <summary>Ped type (<c>CPedModelInfo::m_nPedType</c>), or 0 for non-peds.</summary>
        public uint PedType
        {
            get
            {
                CPedModelInfo ped = MetadataInfo("Model.PedType") as CPedModelInfo;
                return ped == null ? 0u : ped.PedType;
            }
        }

        /// <summary>Ped stats index (<c>CPedModelInfo::m_nPedStatType</c>), or 0 for non-peds.</summary>
        public uint PedStatType
        {
            get
            {
                CPedModelInfo ped = MetadataInfo("Model.PedStatType") as CPedModelInfo;
                return ped == null ? 0u : ped.PedStatType;
            }
        }

        /// <summary>Mask of cars this ped can drive, or 0 for non-peds.</summary>
        public uint CarsCanDriveMask
        {
            get
            {
                CPedModelInfo ped = MetadataInfo("Model.CarsCanDriveMask") as CPedModelInfo;
                return ped == null ? 0u : ped.CarsCanDriveMask;
            }
        }
    }
}
