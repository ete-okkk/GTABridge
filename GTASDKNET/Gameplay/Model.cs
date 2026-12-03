using System;
using System.Collections.Generic;
using GTASDK.ViceCity;

namespace GTASDK.Gameplay
{
    /// <summary>
    /// A model of the game (<c>.ide</c>), by name or by id. It is the type every
    /// <c>Create</c> accepts, so <c>Ped.Create("male01", pos)</c> and
    /// <c>Ped.Create(210, pos)</c> are the same call.
    ///
    /// <para>
    /// Creating a <see cref="Model"/> never loads it. The streaming contract stays explicit:
    /// <see cref="Streaming.RequestModel(Model)"/> first, then <see cref="IsLoaded"/> or
    /// <see cref="Streaming.LoadModel(Model)"/>, then the entity.
    /// </para>
    /// </summary>
    public readonly partial struct Model : IEquatable<Model>
    {
        private static readonly Dictionary<string, Model> CatalogCache =
            new Dictionary<string, Model>(StringComparer.OrdinalIgnoreCase);
        private static readonly object CatalogLock = new object();

        private readonly bool _bound;

        /// <summary>Model id in <c>CModelInfo</c>.</summary>
        public readonly int Id;

        /// <summary>Name from the <c>.ide</c>, or <c>null</c> when the model was built by id.</summary>
        public readonly string Name;

        private Model(int id, string name)
        {
            Id = id;
            Name = name;
            _bound = true;
        }

        /// <summary>True when the id really points to a model info of this game.</summary>
        public bool IsValid
        {
            get { return _bound && Id >= 0 && Id < CModelInfo.ModelInfoCount; }
        }

        /// <summary>Kind declared in the model info (ped, vehicle, clump, simple...).</summary>
        public eModelInfoType Type
        {
            get
            {
                CBaseModelInfo info = Info;
                return info == null ? eModelInfoType.MODEL_INFO_INVALID : info.GetModelType();
            }
        }

        /// <summary>True when the model is a ped model.</summary>
        public bool IsPed
        {
            get { return IsValid && CModelInfo.IsPedModel(Id); }
        }

        /// <summary>True when the model is a vehicle model.</summary>
        public bool IsVehicle
        {
            get { return IsValid && CModelInfo.IsVehicleModel(Id); }
        }

        /// <summary>True when the streaming system already has the model in memory.</summary>
        public bool IsLoaded
        {
            get { return IsValid && CStreaming.HasModelLoaded(Id); }
        }

        internal CBaseModelInfo Info
        {
            get { return IsValid ? CModelInfo.GetModelInfo(Id) : null; }
        }

        /// <summary>Resolves an <c>.ide</c> name (case-insensitive) to a model.</summary>
        public static Model Find(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw GameplayException.BadModel(name);

            int id;
            CBaseModelInfo info = CModelInfo.GetModelInfo(name.ToLowerInvariant(), out id);
            if (info == null || id < 0)
                throw GameplayException.BadModel(name);

            return new Model(id, name.ToLowerInvariant());
        }

        /// <summary>Wraps a model id after checking that it exists in this build.</summary>
        public static Model FromId(int id)
        {
            if (CModelInfo.GetModelInfo(id) == null)
                throw GameplayException.BadModel(id.ToString());

            return new Model(id, null);
        }

        /// <summary>
        /// Resolves a catalog name (<c>Model.Male01</c>, <c>WeaponModel.M4</c>) once and caches
        /// the result. The id is never hardcoded, so total conversions that rewrite the
        /// <c>.ide</c> keep working.
        /// </summary>
        internal static Model FromCatalog(string name)
        {
            Model cached;
            lock (CatalogLock)
            {
                if (CatalogCache.TryGetValue(name, out cached))
                    return cached;
            }

            Model model = Find(name);
            lock (CatalogLock)
            {
                CatalogCache[name] = model;
            }

            return model;
        }

        public static implicit operator Model(string name) => Find(name);

        public static implicit operator Model(int id) => FromId(id);

        public static implicit operator int(Model model) => model.Id;

        public bool Equals(Model other) => _bound == other._bound && Id == other.Id;

        public override bool Equals(object obj) => obj is Model other && Equals(other);

        public override int GetHashCode() => Id;

        public static bool operator ==(Model a, Model b) => a.Equals(b);

        public static bool operator !=(Model a, Model b) => !a.Equals(b);

        public override string ToString() => Name ?? ("#" + Id);
    }
}
