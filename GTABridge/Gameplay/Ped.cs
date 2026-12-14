using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Weapon currently held in one of the ped slots.</summary>
    public readonly struct WeaponInfo
    {
        /// <summary>Weapon type (or <c>WEAPONTYPE_UNARMED</c>).</summary>
        public readonly eWeaponType Type;

        /// <summary>Ammo in the slot.</summary>
        public readonly int Ammo;

        /// <summary>Model id of the weapon object.</summary>
        public readonly int ModelId;

        public WeaponInfo(eWeaponType type, int ammo, int modelId)
        {
            Type = type;
            Ammo = ammo;
            ModelId = modelId;
        }

        public override string ToString()
        {
            return Type + " (" + Ammo + ")";
        }
    }

    /// <summary>
    /// How the engine created a ped (<c>CPed::CharCreatedBy</c>). It is the split between the
    /// ambient population and the peds a script or a mission owns.
    /// </summary>
    public enum PedOrigin
    {
        /// <summary>Created by the ambient population system (<c>RANDOM_CHAR</c>).</summary>
        Random = 1,

        /// <summary>Created by a script or a mission (<c>MISSION_CHAR</c>).</summary>
        Mission = 2,

        /// <summary>
        /// Any other value, including the engine's third state (<c>UNK_CHAR</c>) and garbage.
        /// </summary>
        Unknown = 3
    }

    /// <summary>Visits a live ped. Return <c>false</c> to stop the scan early.</summary>
    public delegate bool PedVisitor(Ped ped);

    /// <summary>
    /// A ped of the game. It is a value handle: the native <see cref="CPed"/> is exposed as
    /// <see cref="Raw"/> for the rare case that needs the engine, but a mod normally only uses
    /// this struct.
    ///
    /// <code>
    /// Streaming.RequestModel(Model.Male01);
    /// yield return Wait.Until(() => Streaming.HasModelLoaded(Model.Male01));
    /// var ped = Ped.Create(Model.Male01, new CVector(10f, 20f, 30f));
    /// ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);
    /// </code>
    ///
    /// <para>
    /// <see cref="Create(Model, CVector, float)"/> <b>does not load the model</b>. It checks
    /// that it is loaded and throws a <see cref="GameplayException"/> that names the streaming
    /// calls to add. That is deliberate: the domain stays visible and the modder learns the
    /// same order Sanny Builder uses.
    /// </para>
    /// </summary>
    public readonly partial struct Ped : IEquatable<Ped>
    {
        private const byte PlayerFriendFlag = 0x10; // bfFlagsK @ 0x156 bit 4 (bScriptPedIsPlayerAlly)
        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>The raw <c>CPed</c> wrapper, or <c>null</c> when the handle is stale.</summary>
        public readonly CPed Raw;

        /// <summary>SCM handle used by every opcode. <c>-1</c> when it could not be resolved.</summary>
        public readonly int Handle;

        private Ped(CPed raw, int handle)
        {
            Raw = raw;
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>True when the value came from a constructor or a factory (not <c>default</c>).</summary>
        internal bool IsBound
        {
            get { return _bound; }
        }

        /// <summary>
        /// True while the ped still exists in the world. It checks the world generation, the
        /// pointer <b>and</b> the pool, so a handle saved across a save/load does not crash
        /// later <b>and</b> a reloaded slot that reused the same address is still rejected.
        /// </summary>
        public bool Exists
        {
            get
            {
                if (!_bound || !GameplayRuntime.IsCurrentWorld(_generation))
                    return false;

                CPool pool = CPools.PedPool;
                if (pool != null && Handle >= 0)
                {
                    IntPtr pointer = pool.GetAtRef(Handle);
                    if (pointer == IntPtr.Zero && Handle < pool.m_nSize)
                        pointer = pool.GetAt(Handle);

                    if (pointer == IntPtr.Zero)
                        return false;

                    return Raw == null || pointer.ToInt32() == Raw.BaseAddress;
                }

                return Raw != null && Raw.IsValid;
            }
        }

        /// <summary>World position. Reading or writing a stale handle throws.</summary>
        public CVector Position
        {
            get
            {
                Ensure("Ped.Position");
                return Raw.Placement.pos;
            }
            set { SetPosition(value); }
        }

        /// <summary>Ped health (float, as the engine stores it).</summary>
        public float Health
        {
            get
            {
                Ensure("Ped.Health");
                return Raw.Health;
            }
            set
            {
                Ensure("Ped.Health");
                Raw.Health = value;
            }
        }

        /// <summary>Ped armour.</summary>
        public float Armour
        {
            get
            {
                Ensure("Ped.Armour");
                return Raw.Armour;
            }
            set
            {
                Ensure("Ped.Armour");
                Raw.Armour = value;
            }
        }

        /// <summary>True when the ped is dead or no longer exists.</summary>
        public bool IsDead
        {
            get { return !Exists || Raw.Health <= 0f; }
        }

        /// <summary>Vehicle the ped is inside, or an invalid <see cref="Car"/> on foot.</summary>
        public Car CurrentCar
        {
            get
            {
                if (!Exists)
                    return default(Car);

                CVehicle vehicle = Raw.Vehicle;
                return vehicle == null || !vehicle.IsValid ? default(Car) : Car.From(vehicle);
            }
        }

        /// <summary>
        /// Creates a ped, inferring the <see cref="PedType"/> from the model (the common case).
        /// The model must already be loaded.
        /// </summary>
        public static Ped Create(Model model, CVector position, float headingDegrees = 0f)
        {
            GameplayRuntime.EnsureGameThread();

            if (!model.IsValid || !model.IsPed)
                throw new GameplayException(
                    "Ped.Create: " + model + " is not a ped model.\n" +
                    "        Use a model from the `peds` block of the .ide (for example \"male01\").");

            PedType type = PedType.CIVMALE;
            CPedModelInfo info = model.Info as CPedModelInfo;
            if (info != null && info.PedType < (uint)PedType.NUM_PEDTYPES)
                type = (PedType)info.PedType;

            return Create(type, model, position, headingDegrees);
        }

        /// <summary>
        /// Creates a ped with an explicit <see cref="PedType"/> (police, gang, special...).
        /// Equivalent to <c>CREATE_CHAR</c>; the model must already be loaded.
        /// </summary>
        public static Ped Create(PedType type, Model model, CVector position, float headingDegrees = 0f)
        {
            GameplayRuntime.EnsureGameThread();

            if (!model.IsValid || !model.IsPed)
                throw new GameplayException(
                    "Ped.Create: " + model + " is not a ped model.\n" +
                    "        Use a model from the `peds` block of the .ide (for example \"male01\").");

            if (!CStreaming.HasModelLoaded(model.Id))
                throw GameplayException.ModelNotLoaded("Ped.Create", model);

            Diagnostics.Breadcrumb("GTABridge.Gameplay Ped.Create: model #" + model.Id + " (" + type + ")");

            int[] locals = ScriptCall.Run(
                ScriptCommands.CREATE_CHAR,
                (int)type, model.Id,
                position.X, position.Y, position.Z,
                new LocalVar(0));

            int handle = ScriptCall.IntAt(locals, 0);
            if (handle < 0)
                throw new GameplayException(
                    "Ped.Create: the game could not create ped " + model + ".\n" +
                    "        Check that the ped pool is not full and that the model is valid.");

            Ped ped = FromHandle(handle);
            if (ped.Raw == null)
                throw new GameplayException(
                    "Ped.Create: the game returned handle " + handle + " but there is no CPed in the pool.\n" +
                    "        This usually means the model was not loaded correctly.");

            if (headingDegrees != 0f)
                ScriptCall.Call(ScriptCommands.SET_CHAR_HEADING, handle, headingDegrees);

            MissionScope.Track(ped);
            return ped;
        }

        /// <summary>Wraps an SCM ped handle; returns an invalid handle when it is stale.</summary>
        public static Ped FromHandle(int handle)
        {
            return new Ped(GameplayRuntime.ResolvePed(handle), handle);
        }

        /// <summary>Wraps a <see cref="CPed"/> obtained from the SDK.</summary>
        public static Ped From(CPed raw)
        {
            if (raw == null || !raw.IsValid)
                return default(Ped);

            return new Ped(raw, GameplayRuntime.HandleFor(raw));
        }

        /// <summary>Wraps a handle and reports whether it still points to a live ped.</summary>
        public static bool TryFromHandle(int handle, out Ped ped)
        {
            ped = FromHandle(handle);
            return ped.Exists;
        }

        /// <summary>
        /// Number of live peds in the pool, including the player. It scans the 140 slots, so
        /// cache it or use <see cref="ForEach"/> instead of calling it every frame.
        /// </summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                CPool pool = CPools.PedPool;
                return pool == null ? 0 : (int)pool.GetNoOfUsedSpaces();
            }
        }

        /// <summary>
        /// A snapshot of every live ped in the pool, including the player. Filter with
        /// <see cref="IsAmbient"/>, <see cref="IsMission"/> or <see cref="IsPlayer"/>.
        ///
        /// <para>
        /// It allocates one array per call: use it for a one-off query (a command, an event),
        /// not every frame. For a per-frame scan use <see cref="ForEach"/> or
        /// <see cref="InSphere"/>.
        /// </para>
        /// </summary>
        public static Ped[] All()
        {
            GameplayRuntime.EnsureGameThread();
            CPool pool = CPools.PedPool;
            if (pool == null)
                return Array.Empty<Ped>();

            var result = new List<Ped>(pool.m_nSize);
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CPed raw = new CPed(pointer);
                if (!raw.IsValid)
                    continue;

                result.Add(From(raw));
            }

            return result.ToArray();
        }

        /// <summary>
        /// Scans the pool and calls <paramref name="visitor"/> for each live ped until it returns
        /// <c>false</c>. It does not allocate per ped; the visitor is the only delegate. Returns
        /// how many peds were visited.
        /// </summary>
        public static int ForEach(PedVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));

            GameplayRuntime.EnsureGameThread();
            CPool pool = CPools.PedPool;
            if (pool == null)
                return 0;

            int visited = 0;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CPed raw = new CPed(pointer);
                if (!raw.IsValid)
                    continue;

                visited++;
                if (!visitor(From(raw)))
                    break;
            }

            return visited;
        }

        /// <summary>
        /// Live peds within <paramref name="radius"/> of <paramref name="center"/>.
        /// <paramref name="skipDead"/> ignores peds with no health and
        /// <paramref name="skipPlayer"/> (default) leaves the player out, so a mod never turns
        /// the player into a zombie by accident. It allocates one array per call.
        /// </summary>
        public static Ped[] InSphere(CVector center, float radius, bool skipDead = true, bool skipPlayer = true)
        {
            GameplayRuntime.EnsureGameThread();
            if (radius <= 0f)
                return Array.Empty<Ped>();

            CPool pool = CPools.PedPool;
            if (pool == null)
                return Array.Empty<Ped>();

            var result = new List<Ped>();
            float radiusSquared = radius * radius;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CPed raw = new CPed(pointer);
                if (!raw.IsValid)
                    continue;
                if (skipPlayer && IsPlayerType(raw.PedType))
                    continue;
                if (skipDead && raw.Health <= 0f)
                    continue;
                if (World.DistanceSquared(raw.Placement.pos, center) > radiusSquared)
                    continue;

                result.Add(From(raw));
            }

            return result.ToArray();
        }

        /// <summary>Moves the ped to <paramref name="position"/>.</summary>
        public void SetPosition(CVector position)
        {
            Ensure("Ped.SetPosition");

            if (Handle >= 0)
            {
                ScriptCall.Call(ScriptCommands.SET_CHAR_COORDINATES,
                    Handle, position.X, position.Y, position.Z);
            }
            else
            {
                Raw.Teleport(position);
            }
        }

        /// <summary>Sets the heading in degrees (Sanny convention), not radians.</summary>
        public void SetHeading(float headingDegrees)
        {
            Ensure("Ped.SetHeading");

            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_HEADING, Handle, headingDegrees);
            else
                Raw.Placement.SetHeading(headingDegrees * (float)Math.PI / 180f);
        }

        /// <summary>Gives a weapon with <paramref name="ammo"/> bullets.</summary>
        /// <remarks>
        /// The weapon is a separate model (<see cref="WeaponModel"/>): if it is not loaded the ped
        /// owns the weapon logically but nothing appears in its hands. Like
        /// <see cref="Create(Model, CVector, float)"/>, this wrapper does not stream behind your
        /// back: it throws with the calls to add.
        /// </remarks>
        public void GiveWeapon(eWeaponType weapon, int ammo = 1)
        {
            Ensure("Ped.GiveWeapon");
            if (Handle < 0)
                throw GameplayException.Stale("ped", "Ped.GiveWeapon");

            EnsureWeaponModelLoaded(weapon, "Ped.GiveWeapon");
            ScriptCall.Call(ScriptCommands.GIVE_WEAPON_TO_CHAR, Handle, (int)weapon, ammo);
        }

        /// <summary>
        /// Checks that the weapon model is loaded. It requests nothing: the mod decides when to
        /// stream (explicit streaming rule) and this only avoids the invisible weapon.
        /// </summary>
        private static void EnsureWeaponModelLoaded(eWeaponType weapon, string action)
        {
            // Fists, armour and the damage "types" (ANYMELEE, EXPLOSION, ...) have no
            // model to load, and a model id of 0 is not a valid model either.
            if ((int)weapon <= (int)eWeaponType.WEAPONTYPE_UNARMED ||
                (int)weapon >= (int)eWeaponType.WEAPONTYPE_ARMOUR)
                return;

            CWeaponInfo info = CWeaponInfo.GetWeaponInfo(weapon);
            int modelId = info == null ? -1 : info.ModelId;
            if (modelId <= 0)
                return;

            Model model = Model.FromId(modelId);
            if (!model.IsValid || Streaming.HasModelLoaded(model))
                return;

            throw GameplayException.ModelNotLoaded(action, model);
        }

        /// <summary>Gives a weapon using the typed Sanny <see cref="WeaponType"/> enum.</summary>
        public void GiveWeapon(WeaponType weapon, int ammo = 1)
        {
            GiveWeapon((eWeaponType)(int)weapon, ammo);
        }

        /// <summary>Adds ammo for a weapon using the typed Sanny enum.</summary>
        public void AddAmmo(WeaponType weapon, int ammo)
        {
            AddAmmo((eWeaponType)(int)weapon, ammo);
        }

        /// <summary>Sets the held weapon using the typed Sanny enum.</summary>
        public void SetCurrentWeapon(WeaponType weapon)
        {
            SetCurrentWeapon((eWeaponType)(int)weapon);
        }

        /// <summary>Removes one weapon using the typed Sanny enum.</summary>
        public void RemoveWeapon(WeaponType weapon)
        {
            RemoveWeapon((eWeaponType)(int)weapon);
        }

        /// <summary>Sets the animation group (<c>SET_ANIM_GROUP_FOR_CHAR</c>).</summary>
        public void SetAnimGroup(AnimGroup group)
        {
            Ensure("Ped.SetAnimGroup");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_ANIM_GROUP_FOR_CHAR, Handle, (int)group);
        }

        /// <summary>
        /// Blends an animation using the ped's current animation group (CLEO's
        /// <c>PLAY_ANIMATION</c>). <paramref name="animationId"/> is the global animation id
        /// (the one Sanny lists) and must fall inside that group's block; the group is read from
        /// <c>CPed::m_nAnimGroupId</c>. Returns null when the id is not in the group, so a wrong
        /// id cannot reach the native function.
        /// </summary>
        public CAnimBlendAssociation PlayAnimation(int animationId, float blend = 4f)
        {
            Ensure("Ped.PlayAnimation");
            return Raw.PlayAnimation(Raw.AnimGroupId, animationId, blend);
        }

        /// <summary>Blends an animation from an explicit Sanny animation group.</summary>
        public CAnimBlendAssociation PlayAnimation(AnimGroup group, int animationId, float blend = 4f)
        {
            Ensure("Ped.PlayAnimation");
            return Raw.PlayAnimation((int)group, animationId, blend);
        }

        /// <summary>Sets the personality/stat profile (<c>SET_CHAR_PERSONALITY</c>).</summary>
        public void SetPersonality(PedStat stat)
        {
            Ensure("Ped.SetPersonality");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_PERSONALITY, Handle, (int)stat);
        }

        /// <summary>Deletes the ped through the same opcode a Sanny script uses.</summary>
        public void Delete()
        {
            if (!Exists)
                return;

            if (Handle >= 0)
            {
                ScriptCall.Call(ScriptCommands.DELETE_CHAR, Handle);
                return;
            }

            CWorld.Remove(Raw);
        }

        /// <summary>Lets the game remove the ped when it is far away (mission cleanup).</summary>
        public void MarkAsNoLongerNeeded()
        {
            if (!Exists || Handle < 0)
                return;

            ScriptCall.Call(ScriptCommands.MARK_CHAR_AS_NO_LONGER_NEEDED, Handle);
        }

        /// <summary>Movement vector in world units per frame (engine units).</summary>
        public CVector Velocity
        {
            get
            {
                Ensure("Ped.Velocity");
                return Raw.MoveSpeed;
            }
            set
            {
                Ensure("Ped.Velocity");
                Raw.MoveSpeed = value;
            }
        }

        /// <summary>Current speed (magnitude of <see cref="Velocity"/>).</summary>
        public float Speed
        {
            get
            {
                Ensure("Ped.Speed");
                return Raw.MoveSpeed.Magnitude();
            }
        }

        /// <summary>Heading in degrees (Sanny convention).</summary>
        public float Heading
        {
            get
            {
                if (!Exists || Handle < 0)
                    return 0f;

                int[] locals = ScriptCall.Run(ScriptCommands.GET_CHAR_HEADING, Handle, new LocalVar(0));
                return ScriptCall.FloatAt(locals, 0);
            }
            set { SetHeading(value); }
        }

        /// <summary>
        /// Model the ped is using, or an invalid model when the handle is stale. Assigning it
        /// calls <see cref="SetModel(Model)"/>.
        /// </summary>
        public Model Model
        {
            get
            {
                if (!Exists)
                    return default(Model);

                int id = Raw.ModelIndex;
                return id >= 0 && CModelInfo.GetModelInfo(id) != null ? Model.FromId(id) : default(Model);
            }
            set { SetModel(value); }
        }

        /// <summary>Engine ped type. Throws when the handle is stale.</summary>
        public PedType Type
        {
            get
            {
                Ensure("Ped.Type");
                return (PedType)Raw.PedType;
            }
        }

        /// <summary>
        /// How the engine created the ped. Throws when the handle is stale. The player is
        /// reported as <see cref="PedOrigin.Mission"/> after the game's script creates it, so
        /// check <see cref="IsPlayer"/> first when you mean the ambient population.
        /// </summary>
        public PedOrigin Origin
        {
            get
            {
                Ensure("Ped.Origin");
                return OriginFrom(Raw.CreatedBy);
            }
        }

        /// <summary>True when this is one of the four player slots.</summary>
        public bool IsPlayer
        {
            get { return Exists && IsPlayerType(Raw.PedType); }
        }

        /// <summary>
        /// True when the ped belongs to the ambient population: created by the engine, not by a
        /// script, and not the player. This is the filter a zombie or horde mod wants.
        /// </summary>
        public bool IsAmbient
        {
            get
            {
                return Exists
                    && Raw.CreatedBy == (byte)PedOrigin.Random
                    && !IsPlayerType(Raw.PedType);
            }
        }

        /// <summary>True for a script or mission ped (the player is not counted).</summary>
        public bool IsMission
        {
            get
            {
                return Exists
                    && !IsPlayerType(Raw.PedType)
                    && Raw.CreatedBy == (byte)PedOrigin.Mission;
            }
        }

        /// <summary>True for <c>GANG1</c>..<c>GANG9</c>.</summary>
        public bool IsGang
        {
            get { return Exists && IsGangType(Raw.PedType); }
        }

        /// <summary>True for a police ped (<c>PEDTYPE_COP</c>).</summary>
        public bool IsCop
        {
            get { return Exists && Raw.PedType == (int)PedType.Cop; }
        }

        /// <summary>True for an emergency or fireman ped.</summary>
        public bool IsEmergency
        {
            get
            {
                return Exists
                    && (Raw.PedType == (int)PedType.Emergency || Raw.PedType == (int)PedType.Fireman);
            }
        }

        /// <summary>True for a <c>SPECIAL</c> ped (story characters, special models).</summary>
        public bool IsSpecial
        {
            get { return Exists && Raw.PedType == (int)PedType.Special; }
        }

        /// <summary>
        /// True when the ped was marked with <c>SET_CHAR_AS_PLAYER_FRIEND</c>. It reads
        /// <c>bScriptPedIsPlayerAlly</c> (<c>bfFlagsK</c> at 0x156, bit 4; the opcode at 0x04F5
        /// sets and clears exactly that bit). It is not a safe "do not touch" test: a script or
        /// another mod can have the flag set on every ped, including the player.
        /// </summary>
        public bool IsPlayerFriend
        {
            get { return Exists && IsPlayerFriendFlag(Raw.bfFlagsK); }
        }

        /// <summary>
        /// Changes the model of a live ped on foot. The model must be a ped and already loaded;
        /// the ped keeps its type and handle. Use <see cref="Streaming.KeepLoaded(Model)"/> so
        /// streaming does not discard it between spawns.
        ///
        /// <para>
        /// It follows the lifecycle of the engine's own skin swap (<c>CPed::Undress</c>
        /// 0x4EF030 + <c>CPed::Dress</c> 0x4EEFD0): the weapon atomic is released, the ped is
        /// taken out of <c>CWorld</c>, the clump is destroyed and rebuilt with the new model,
        /// the ped is added back and its task state is reset. Calling only
        /// <c>DeleteRwObject</c> + <c>SetModelIndex</c> on a ped that is already in the world
        /// leaves the weapon atomic and the AI references pointing into the destroyed clump,
        /// which hangs the game the next frame. It throws for the player (use
        /// <see cref="CPlayerInfo.SetPlayerSkin(string)"/>) and for a ped inside a vehicle.
        /// </para>
        /// </summary>
        public void SetModel(Model model)
        {
            Ensure("Ped.SetModel");
            if (!model.IsValid || !model.IsPed)
                throw new GameplayException(
                    "Ped.SetModel: '" + model + "' is not a ped model.\n" +
                    "        Use a model from peds.ide (Model.IsPed) or a custom ped from the .ide.");
            if (!Streaming.HasModelLoaded(model))
                throw GameplayException.ModelNotLoaded("Ped.SetModel", model);
            if (IsPlayer)
                throw new GameplayException(
                    "Ped.SetModel: the player's clump cannot be swapped this way.\n" +
                    "        Use CPlayerInfo.SetPlayerSkin(\"PLAYER2\") or the UNDRESS_CHAR/DRESS_CHAR pair.");
            if (IsInCar)
                throw new GameplayException(
                    "Ped.SetModel: the ped is inside a vehicle.\n" +
                    "        Take it out of the car first: the seat animation belongs to the old clump.");

            Diagnostics.Breadcrumb(
                "GTABridge.Gameplay Ped.SetModel: handle " + Handle + " -> #" + model.Id);

            // CPed::Undress + CPed::Dress do more than the two clump calls, and every step is
            // needed once the ped is already in the world:
            //   1. release the weapon atomic (m_pCurWeaponAtomic at 0x1F0),
            //   2. unlink the ped from CWorld (sector list, audio, renderer),
            //   3. destroy the clump,
            //   4. rebuild it with the new model (CPed::SetModelIndex also recreates the
            //      animation data and refreshes the ped stats),
            //   5. link it back to CWorld,
            //   6. drop the task state, as CPed::Dress does.
            Raw.RemoveWeaponModel(-1);
            Diagnostics.Breadcrumb("GTABridge.Gameplay Ped.SetModel: CWorld.Remove");
            CWorld.Remove(Raw);
            Diagnostics.Breadcrumb("GTABridge.Gameplay Ped.SetModel: DeleteRwObject");
            Raw.DeleteRwObject();
            Diagnostics.Breadcrumb("GTABridge.Gameplay Ped.SetModel: SetModelIndex");
            Raw.SetModelIndex((uint)model.Id);
            Diagnostics.Breadcrumb("GTABridge.Gameplay Ped.SetModel: CWorld.Add");
            CWorld.Add(Raw);

            Diagnostics.Breadcrumb("GTABridge.Gameplay Ped.SetModel: reset task state");

            Raw.PedState = PedState.IDLE;
            Raw.LastAction = PedState.NONE;
            Raw.Objective = Objectives.None;
            Raw.PreviousObjective = Objectives.None;
            Raw.WaitState = WaiteState.FALSE;
        }

        /// <summary>True while the ped is alive and in a valid slot.</summary>
        public bool IsAlive
        {
            get { return Exists && Raw.Health > 0f; }
        }

        /// <summary>True when the ped is inside any vehicle.</summary>
        public bool IsInCar
        {
            get { return Check(ScriptCommands.IS_CHAR_IN_ANY_CAR); }
        }

        /// <summary>True when the ped is on foot.</summary>
        public bool IsOnFoot
        {
            get { return Check(ScriptCommands.IS_CHAR_ON_FOOT); }
        }

        /// <summary>True when the ped is sitting in any vehicle.</summary>
        public bool IsSittingInAnyCar
        {
            get { return Check(ScriptCommands.IS_CHAR_SITTING_IN_ANY_CAR); }
        }

        /// <summary>True when the ped is in water.</summary>
        public bool IsInWater
        {
            get { return Check(ScriptCommands.IS_CHAR_IN_WATER); }
        }

        /// <summary>True when the ped is shooting.</summary>
        public bool IsShooting
        {
            get { return Check(ScriptCommands.IS_CHAR_SHOOTING); }
        }

        /// <summary>True when the ped model is male.</summary>
        public bool IsMale
        {
            get { return Check(ScriptCommands.IS_CHAR_MALE); }
        }

        /// <summary>True when the ped is crouching.</summary>
        public bool IsDucking
        {
            get { return Check(ScriptCommands.IS_CHAR_DUCKING); }
        }

        /// <summary>True when the ped is stopped.</summary>
        public bool IsStopped
        {
            get { return Check(ScriptCommands.IS_CHAR_STOPPED); }
        }

        /// <summary>True when the ped is visible on screen.</summary>
        public bool IsOnScreen
        {
            get { return Check(ScriptCommands.IS_CHAR_ON_SCREEN); }
        }

        /// <summary>True when the ped is in a boat.</summary>
        public bool IsInBoat
        {
            get { return Check(ScriptCommands.IS_CHAR_IN_ANY_BOAT); }
        }

        /// <summary>True when the ped is in a helicopter.</summary>
        public bool IsInHeli
        {
            get { return Check(ScriptCommands.IS_CHAR_IN_ANY_HELI); }
        }

        /// <summary>True when the ped is in a plane.</summary>
        public bool IsInPlane
        {
            get { return Check(ScriptCommands.IS_CHAR_IN_ANY_PLANE); }
        }

        /// <summary>True when the ped is in any flying vehicle.</summary>
        public bool IsInFlyingVehicle
        {
            get { return Check(ScriptCommands.IS_CHAR_IN_FLYING_VEHICLE); }
        }

        /// <summary>True when the ped is in a police vehicle.</summary>
        public bool IsInPoliceVehicle
        {
            get { return Check(ScriptCommands.IS_CHAR_IN_ANY_POLICE_VEHICLE); }
        }

        /// <summary>True when the ped is inside <paramref name="car"/>.</summary>
        public bool IsInCarWith(Car car)
        {
            return Exists && car.Exists && Handle >= 0 &&
                ScriptCall.Condition(ScriptCommands.IS_CHAR_IN_CAR, Handle, car.Handle);
        }

        /// <summary>True when the current objective has been completed.</summary>
        public bool HasObjectivePassed
        {
            get { return Check(ScriptCommands.IS_CHAR_OBJECTIVE_PASSED); }
        }

        /// <summary>Sets exact health (the opcode takes an integer).</summary>
        public void SetHealth(float health)
        {
            Ensure("Ped.SetHealth");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_HEALTH, Handle, (int)health);
            else
                Raw.Health = health;
        }

        /// <summary>Adds (or subtracts) health.</summary>
        public void AddHealth(float amount)
        {
            Ensure("Ped.AddHealth");
            SetHealth(Health + amount);
        }

        /// <summary>Sets exact armour (the opcode takes an integer).</summary>
        public void SetArmour(float armour)
        {
            Ensure("Ped.SetArmour");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_ARMOUR, Handle, (int)armour);
            else
                Raw.Armour = armour;
        }

        /// <summary>Adds armour.</summary>
        public void AddArmour(float amount)
        {
            Ensure("Ped.AddArmour");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.ADD_ARMOUR_TO_CHAR, Handle, (int)amount);
            else
                Raw.Armour += amount;
        }

        /// <summary>Sets weapon accuracy from 0 to 100. <see cref="Accuracy"/> reads it back.</summary>
        public void SetAccuracy(int accuracy)
        {
            Ensure("Ped.SetAccuracy");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_ACCURACY, Handle, Clamp(accuracy, 0, 100));
        }

        /// <summary>Adds ammo for a weapon the ped already owns.</summary>
        public void AddAmmo(eWeaponType weapon, int ammo)
        {
            Ensure("Ped.AddAmmo");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.ADD_AMMO_TO_CHAR, Handle, (int)weapon, ammo);
        }

        /// <summary>Sets the currently held weapon.</summary>
        public void SetCurrentWeapon(eWeaponType weapon)
        {
            Ensure("Ped.SetCurrentWeapon");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CURRENT_CHAR_WEAPON, Handle, (int)weapon);
        }

        /// <summary>Removes one weapon.</summary>
        public void RemoveWeapon(eWeaponType weapon)
        {
            Ensure("Ped.RemoveWeapon");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.REMOVE_WEAPON_FROM_CHAR, Handle, (int)weapon);
        }

        /// <summary>Removes every weapon of the ped.</summary>
        public void RemoveAllWeapons()
        {
            Ensure("Ped.RemoveAllWeapons");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.REMOVE_ALL_CHAR_WEAPONS, Handle);
        }

        /// <summary>Weapon currently held by the ped.</summary>
        public eWeaponType CurrentWeapon
        {
            get
            {
                if (!Exists || Handle < 0)
                    return eWeaponType.WEAPONTYPE_UNARMED;

                int[] locals = ScriptCall.Run(ScriptCommands.GET_CURRENT_CHAR_WEAPON, Handle,
                    new LocalVar(0));
                return (eWeaponType)ScriptCall.IntAt(locals, 0);
            }
        }

        /// <summary>Reads the weapon of a slot. The opcode is 1-based: pass 1..10 (or <see
        /// cref="WeaponSlot"/>). <see cref="GetWeapon(WeaponSlot)"/> is the typed overload.</summary>
        public WeaponInfo GetWeapon(int slot)
        {
            Ensure("Ped.GetWeapon");
            if (Handle < 0)
                return default(WeaponInfo);

            int[] locals = ScriptCall.Run(ScriptCommands.GET_CHAR_WEAPON_IN_SLOT, Handle, slot,
                new LocalVar(0), new LocalVar(1), new LocalVar(2));

            return new WeaponInfo((eWeaponType)ScriptCall.IntAt(locals, 0),
                ScriptCall.IntAt(locals, 1), ScriptCall.IntAt(locals, 2));
        }

        /// <summary>
        /// Makes the ped invulnerable (or vulnerable again). Vice City does not implement
        /// <c>SET_CHAR_INVINCIBLE</c> (0x012C is marked unsupported), so this sets the five proof
        /// flags instead, which is how a mission protects a char: bullets, fire, explosions,
        /// collisions, melee and falls stop hurting it. For the player, whose damage gate is
        /// <c>CPlayerPed.CanBeDamaged</c>, use <see cref="Player.SetProtected"/>.
        /// </summary>
        public void SetInvincible(bool state)
        {
            SetProofs(state, state, state, state, state);
        }

        /// <summary>Sets the five proof flags at once.</summary>
        public void SetProofs(bool bulletProof, bool fireProof, bool explosionProof,
            bool collisionProof, bool meleeProof)
        {
            Ensure("Ped.SetProofs");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_PROOFS, Handle, bulletProof, fireProof,
                    explosionProof, collisionProof, meleeProof);
        }

        /// <summary>Freezes the ped in place.</summary>
        public void Freeze(bool state = true)
        {
            Ensure("Ped.Freeze");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.FREEZE_CHAR_POSITION, Handle, state);
        }

        /// <summary>Shows or hides the ped.</summary>
        public void SetVisible(bool state)
        {
            Ensure("Ped.SetVisible");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_VISIBLE, Handle, state);
        }

        /// <summary>Makes the ped bleed (or stops the bleeding).</summary>
        public void SetBleeding(bool state)
        {
            Ensure("Ped.SetBleeding");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_BLEEDING, Handle, state);
        }

        /// <summary>Makes the ped crouch for <paramref name="timeMs"/> (0 = forever).</summary>
        public void SetCrouch(bool state, int timeMs = 0)
        {
            Ensure("Ped.SetCrouch");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_CROUCH, Handle, state, timeMs);
        }

        /// <summary>Makes the ped run instead of walk.</summary>
        public void SetRunning(bool state)
        {
            Ensure("Ped.SetRunning");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_RUNNING, Handle, state);
        }

        /// <summary>Keeps the ped in the same place (it can still turn).</summary>
        public void SetStayInSamePlace(bool state)
        {
            Ensure("Ped.SetStayInSamePlace");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_STAY_IN_SAME_PLACE, Handle, state);
        }

        /// <summary>Prevents other peds from targeting this one.</summary>
        public void SetNeverTargeted(bool state)
        {
            Ensure("Ped.SetNeverTargeted");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_NEVER_TARGETTED, Handle, state);
        }

        /// <summary>Only the player can damage this ped.</summary>
        public void SetOnlyDamagedByPlayer(bool state)
        {
            Ensure("Ped.SetOnlyDamagedByPlayer");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_ONLY_DAMAGED_BY_PLAYER, Handle, state);
        }

        /// <summary>Allows or forbids shooting the ped inside a vehicle.</summary>
        public void SetCanBeShotInVehicle(bool state)
        {
            Ensure("Ped.SetCanBeShotInVehicle");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_CAN_BE_SHOT_IN_VEHICLE, Handle, state);
        }

        /// <summary>Makes the ped drown in water (or not).</summary>
        public void SetDrownsInWater(bool state)
        {
            Ensure("Ped.SetDrownsInWater");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_DROWNS_IN_WATER, Handle, state);
        }

        /// <summary>Prevents the ped from being dragged out of a car.</summary>
        public void SetCantBeDraggedOut(bool state)
        {
            Ensure("Ped.SetCantBeDraggedOut");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_CANT_BE_DRAGGED_OUT, Handle, state);
        }

        /// <summary>Keeps the ped in the car when it is jacked.</summary>
        public void SetStayInCarWhenJacked(bool state)
        {
            Ensure("Ped.SetStayInCarWhenJacked");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_STAY_IN_CAR_WHEN_JACKED, Handle, state);
        }

        /// <summary>
        /// Money the ped drops when it dies. The engine takes the int and stores it in the
        /// unsigned 16-bit field; <see cref="Money"/> reads it back.
        /// </summary>
        public void SetMoney(int amount)
        {
            Ensure("Ped.SetMoney");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_MONEY, Handle, amount);
        }

        /// <summary>
        /// Threat-search mode (Sanny's <c>SET_CHAR_THREAT_SEARCH</c>). The engine ORs the mask
        /// into <c>CPed::m_fearFlags</c>, so call <see cref="ClearThreatSearch"/> first to
        /// replace it. <see cref="SetThreatSearch(PedThreat)"/> is the typed overload and
        /// <see cref="ThreatSearch"/> reads the current mask. The raw int overload stays for
        /// values the enum does not name.
        /// </summary>
        public void SetThreatSearch(int mode)
        {
            Ensure("Ped.SetThreatSearch");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_THREAT_SEARCH, Handle, mode);
        }

        /// <summary>Cancels the threat search.</summary>
        public void ClearThreatSearch()
        {
            Ensure("Ped.ClearThreatSearch");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CLEAR_CHAR_THREAT_SEARCH, Handle);
        }

        /// <summary>Makes the ped walk to a 2D coordinate.</summary>
        public void GoTo(CVector position)
        {
            Ensure("Ped.GoTo");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_GOTO_COORD_ON_FOOT, Handle,
                    position.X, position.Y);
        }

        /// <summary>Makes the ped run to a 2D coordinate.</summary>
        public void RunTo(CVector position)
        {
            Ensure("Ped.RunTo");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_RUN_TO_COORD, Handle, position.X, position.Y);
        }

        /// <summary>Makes the ped sprint to a 2D coordinate.</summary>
        public void SprintTo(CVector position)
        {
            Ensure("Ped.SprintTo");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_SPRINT_TO_COORD, Handle,
                    position.X, position.Y);
        }

        /// <summary>Makes the ped walk to another ped.</summary>
        public void WalkTo(Ped target)
        {
            Ensure("Ped.WalkTo");
            if (Handle >= 0 && target.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_WALK_TO_CHAR, Handle, target.Handle);
        }

        /// <summary>Makes the ped walk to another ped (Sanny's GOTO_CHAR).</summary>
        public void GoTo(Ped target)
        {
            Ensure("Ped.GoTo");
            if (Handle >= 0 && target.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_GOTO_CHAR_ON_FOOT, Handle, target.Handle);
        }

        /// <summary>Makes the ped kill another ped on foot.</summary>
        public void Kill(Ped target)
        {
            Ensure("Ped.Kill");
            if (Handle >= 0 && target.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_KILL_CHAR_ON_FOOT, Handle, target.Handle);
        }

        /// <summary>Makes the ped kill the player on foot.</summary>
        public void KillPlayer()
        {
            Ensure("Ped.KillPlayer");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_KILL_PLAYER_ON_FOOT, Handle, 0);
        }

        /// <summary>Makes the ped flee on foot until it is safe.</summary>
        public void Flee()
        {
            Ensure("Ped.Flee");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_FLEE_ON_FOOT_TILL_SAFE, Handle);
        }

        /// <summary>Makes the ped guard a spot.</summary>
        public void GuardSpot(CVector position)
        {
            Ensure("Ped.GuardSpot");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_GUARD_SPOT, Handle,
                    position.X, position.Y, position.Z);
        }

        /// <summary>Makes the ped wait on foot.</summary>
        public void WaitOnFoot()
        {
            Ensure("Ped.WaitOnFoot");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_WAIT_ON_FOOT, Handle);
        }

        /// <summary>Makes the ped wait inside its current car.</summary>
        public void WaitInCar()
        {
            Ensure("Ped.WaitInCar");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_WAIT_IN_CAR, Handle);
        }

        /// <summary>Makes the ped stand idle.</summary>
        public void Idle()
        {
            Ensure("Ped.Idle");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CHAR_SET_IDLE, Handle);
        }

        /// <summary>Makes the ped wander in a direction (0-7).</summary>
        public void Wander(int direction = 0)
        {
            Ensure("Ped.Wander");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CHAR_WANDER_DIR, Handle, direction);
        }

        /// <summary>Cancels the current objective.</summary>
        public void ClearObjective()
        {
            Ensure("Ped.ClearObjective");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_NO_OBJ, Handle);
        }

        /// <summary>Clears the wait state.</summary>
        public void ClearWaitState()
        {
            Ensure("Ped.ClearWaitState");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CLEAR_CHAR_WAIT_STATE, Handle);
        }

        /// <summary>Makes the ped enter a car as driver.</summary>
        public void EnterCarAsDriver(Car car)
        {
            Ensure("Ped.EnterCarAsDriver");
            if (Handle >= 0 && car.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_ENTER_CAR_AS_DRIVER, Handle, car.Handle);
        }

        /// <summary>Makes the ped enter a car as passenger.</summary>
        public void EnterCarAsPassenger(Car car)
        {
            Ensure("Ped.EnterCarAsPassenger");
            if (Handle >= 0 && car.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_ENTER_CAR_AS_PASSENGER, Handle, car.Handle);
        }

        /// <summary>Makes the ped leave a specific car.</summary>
        public void LeaveCar(Car car)
        {
            Ensure("Ped.LeaveCar");
            if (Handle >= 0 && car.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_LEAVE_CAR, Handle, car.Handle);
        }

        /// <summary>Makes the ped leave whatever car it is in.</summary>
        public void LeaveAnyCar()
        {
            Ensure("Ped.LeaveAnyCar");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_LEAVE_ANY_CAR, Handle);
        }

        /// <summary>Makes the ped destroy a car.</summary>
        public void DestroyCar(Car car)
        {
            Ensure("Ped.DestroyCar");
            if (Handle >= 0 && car.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_DESTROY_CAR, Handle, car.Handle);
        }

        /// <summary>Makes the ped destroy a map object.</summary>
        public void DestroyObject(MapObject mapObject)
        {
            Ensure("Ped.DestroyObject");
            if (Handle >= 0 && mapObject.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_DESTROY_OBJECT, Handle, mapObject.Handle);
        }

        /// <summary>Makes the ped aim a gun at another ped.</summary>
        public void AimGunAt(Ped target)
        {
            Ensure("Ped.AimGunAt");
            if (Handle >= 0 && target.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_OBJ_AIM_GUN_AT_CHAR, Handle, target.Handle);
        }

        /// <summary>Makes the ped look at another ped forever.</summary>
        public void LookAt(Ped target)
        {
            Ensure("Ped.LookAt");
            if (Handle >= 0 && target.Exists)
                ScriptCall.Call(ScriptCommands.CHAR_LOOK_AT_CHAR_ALWAYS, Handle, target.Handle);
        }

        /// <summary>Makes the ped look at the player forever.</summary>
        public void LookAtPlayer()
        {
            Ensure("Ped.LookAtPlayer");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CHAR_LOOK_AT_PLAYER_ALWAYS, Handle, 0);
        }

        /// <summary>Stops the ped from looking at its target.</summary>
        public void StopLooking()
        {
            Ensure("Ped.StopLooking");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.STOP_CHAR_LOOKING, Handle);
        }

        /// <summary>Turns the ped to face another ped.</summary>
        public void TurnToFace(Ped target)
        {
            Ensure("Ped.TurnToFace");
            if (Handle >= 0 && target.Exists)
                ScriptCall.Call(ScriptCommands.TURN_CHAR_TO_FACE_CHAR, Handle, target.Handle);
        }

        /// <summary>Turns the ped to face a coordinate.</summary>
        public void TurnToFace(CVector position)
        {
            Ensure("Ped.TurnToFace");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.TURN_CHAR_TO_FACE_COORD, Handle,
                    position.X, position.Y, position.Z);
        }

        /// <summary>Warps the ped into a car as driver.</summary>
        public void WarpIntoCar(Car car)
        {
            Ensure("Ped.WarpIntoCar");
            if (Handle >= 0 && car.Exists)
                ScriptCall.Call(ScriptCommands.WARP_CHAR_INTO_CAR, Handle, car.Handle);
        }

        /// <summary>Warps the ped into a car as passenger.</summary>
        public void WarpIntoCarAsPassenger(Car car)
        {
            Ensure("Ped.WarpIntoCarAsPassenger");
            if (Handle >= 0 && car.Exists)
                ScriptCall.Call(ScriptCommands.WARP_CHAR_INTO_CAR_AS_PASSENGER, Handle, car.Handle);
        }

        /// <summary>Warps the ped out of its car to a coordinate.</summary>
        public void WarpFromCarTo(CVector position)
        {
            Ensure("Ped.WarpFromCarTo");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.WARP_CHAR_FROM_CAR_TO_COORD, Handle,
                    position.X, position.Y, position.Z);
        }

        /// <summary>Makes another ped the leader of this one.</summary>
        public void SetLeader(Ped leader)
        {
            Ensure("Ped.SetLeader");
            if (Handle >= 0 && leader.Exists)
                ScriptCall.Call(ScriptCommands.SET_CHAR_AS_LEADER, Handle, leader.Handle);
        }

        /// <summary>Marks the ped as a friend of the player.</summary>
        public void SetAsPlayerFriend(bool state)
        {
            Ensure("Ped.SetAsPlayerFriend");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CHAR_AS_PLAYER_FRIEND, Handle, 0, state);
        }

        private bool Check(ScriptCommands opcode)
        {
            return Exists && Handle >= 0 && ScriptCall.Condition(opcode, Handle);
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        internal static bool IsPlayerType(int pedType)
        {
            return pedType >= (int)PedType.Player1 && pedType <= (int)PedType.Player4;
        }

        internal static bool IsGangType(int pedType)
        {
            return pedType >= (int)PedType.Gang1 && pedType <= (int)PedType.Gang9;
        }

        internal static PedOrigin OriginFrom(int createdBy)
        {
            if (createdBy == (int)PedOrigin.Random)
                return PedOrigin.Random;
            if (createdBy == (int)PedOrigin.Mission)
                return PedOrigin.Mission;
            return PedOrigin.Unknown;
        }

        internal static bool IsPlayerFriendFlag(byte flags)
        {
            return (flags & PlayerFriendFlag) != 0;
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("ped", action);
        }

        public static implicit operator CPed(Ped ped) => ped.Raw;

        public static implicit operator Ped(CPed raw) => From(raw);

        public bool Equals(Ped other)
        {
            if (_bound != other._bound || _generation != other._generation)
                return false;
            if (Handle >= 0 && other.Handle >= 0)
                return Handle == other.Handle;

            int a = Raw == null ? 0 : Raw.BaseAddress;
            int b = other.Raw == null ? 0 : other.Raw.BaseAddress;
            return a == b;
        }

        public override bool Equals(object obj) => obj is Ped other && Equals(other);

        public override int GetHashCode() => Handle >= 0 ? Handle : (Raw == null ? 0 : Raw.BaseAddress);

        public static bool operator ==(Ped a, Ped b) => a.Equals(b);

        public static bool operator !=(Ped a, Ped b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Ped(" + Handle + ")" : "Ped(invalid)";
        }
    }
}
