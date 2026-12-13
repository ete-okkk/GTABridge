using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Explicit streaming, exactly like Sanny Builder: request, load, create. Nothing here
    /// loads a model behind the modder's back.
    ///
    /// <code>
    /// Streaming.RequestModel(Model.Male01);
    /// Streaming.Pump();                                  // LOAD_ALL_MODELS_NOW
    /// var ped = Ped.Create(Model.Male01, pos);
    /// </code>
    ///
    /// <para>Inside a <see cref="Script"/>, the short form is a single line:</para>
    /// <code>
    /// yield return Streaming.LoadModel(Model.Male01);
    /// </code>
    ///
    /// <para>
    /// An SCM request does not load by itself: the game needs someone to process the queue
    /// (<c>LOAD_ALL_MODELS_NOW</c>). <see cref="Pump"/> does that and <see cref="LoadModel"/>
    /// repeats it every frame until the model is in memory.
    /// </para>
    /// </summary>
    public static partial class Streaming
    {
        /// <summary>
        /// Asks the streaming system for the model. <paramref name="priority"/> uses
        /// <c>PRIORITY_REQUEST</c> (the flag <c>REQUEST_MODEL</c> uses in a mission).
        /// </summary>
        public static void RequestModel(Model model, bool priority = true)
        {
            GameplayRuntime.EnsureGameThread();
            if (!model.IsValid)
                throw GameplayException.BadModel(model.ToString());

            CStreaming.RequestModel(model.Id,
                priority ? StreamingFlags.PriorityRequest : StreamingFlags.MissionRequired);
        }

        /// <summary>True when the model is already in memory.</summary>
        public static bool HasModelLoaded(Model model)
        {
            GameplayRuntime.EnsureGameThread();
            return model.IsValid && CStreaming.HasModelLoaded(model.Id);
        }

        /// <summary>
        /// The game name of a vehicle model (<c>CVehicleModelInfo::m_szGameName</c>), or null
        /// when the id is not a vehicle. CLEO's <c>GET_NAME_OF_VEHICLE_MODEL</c>.
        /// </summary>
        public static string GetNameOfVehicleModel(Model model)
        {
            GameplayRuntime.EnsureGameThread();
            if (!model.IsValid || !model.IsVehicle)
                return null;

            CBaseModelInfo info = CModelInfo.GetModelInfo(model.Id);
            if (info == null || info.ModelType != eModelInfoType.MODEL_INFO_VEHICLE)
                return null;

            return new CVehicleModelInfo((IntPtr)info.BaseAddress).GameName;
        }

        /// <summary>
        /// Processes the streaming queue now (Sanny's <c>LOAD_ALL_MODELS_NOW</c>, 0x038B).
        /// Call it after <see cref="RequestModel"/> if you do not use <see cref="LoadModel"/>.
        /// </summary>
        public static void Pump(bool onlyPriorityRequests = false)
        {
            GameplayRuntime.EnsureGameThread();
            CStreaming.LoadAllRequestedModels(onlyPriorityRequests);
        }

        /// <summary>
        /// Requests the model and returns a <see cref="Wait"/> that finishes when it is loaded,
        /// pumping the streaming queue every frame (the game does not load SCM requests by
        /// itself). It throws <see cref="GameplayException"/> if the model does not arrive
        /// within <paramref name="timeoutSeconds"/>, instead of waiting forever.
        /// </summary>
        public static Wait LoadModel(Model model, float timeoutSeconds = 15f)
        {
            // If a mission scope is open, it owns this request: cleanup will release the model
            // after deleting the entities that use it. A model that was already loaded is left
            // alone, so the scope never unloads something it did not request.
            if (model.IsValid && !HasModelLoaded(model))
                MissionScope.TrackModel(model);

            RequestModel(model);

            bool started = false;
            int startMs = 0;

            return Wait.Until(() =>
            {
                if (HasModelLoaded(model))
                    return true;

                Pump();

                if (HasModelLoaded(model))
                    return true;

                int now = GameplayRuntime.NowMilliseconds;
                if (!started)
                {
                    started = true;
                    startMs = now;
                    return false;
                }

                if (timeoutSeconds > 0f && now - startMs >= (int)(timeoutSeconds * 1000f))
                {
                    throw new GameplayException(
                        "Streaming.LoadModel: \"" + model + "\" (#" + model.Id +
                        ") did not load in " + timeoutSeconds.ToString("0") + " s (state: " +
                        CStreaming.GetInfoForModel(model.Id).LoadState + ").\n" +
                        "        Check that the name is in the .ide and that the game is not " +
                        "loading something else.");
                }

                return false;
            });
        }

        /// <summary>Marks the model as no longer needed (<c>MARK_MODEL_AS_NO_LONGER_NEEDED</c>).</summary>
        public static void ReleaseModel(Model model)
        {
            GameplayRuntime.EnsureGameThread();
            if (!model.IsValid)
                return;

            ScriptCall.Call(ScriptCommands.MARK_MODEL_AS_NO_LONGER_NEEDED, model.Id);
        }

        /// <summary>
        /// Requests the model with <c>KEEP_IN_MEMORY</c> and priority, so the streaming system
        /// does not discard it between uses. It only queues the request: load it with
        /// <see cref="LoadModel"/> or <see cref="Pump"/> before creating entities. This is the
        /// call a spawn hook makes once for the model it swaps in.
        /// </summary>
        public static void KeepLoaded(Model model)
        {
            GameplayRuntime.EnsureGameThread();
            if (!model.IsValid)
                throw GameplayException.BadModel(model.ToString());

            CStreaming.RequestModel(model.Id,
                StreamingFlags.KeepInMemory | StreamingFlags.PriorityRequest);
        }

        /// <summary>
        /// Releases a model requested with <see cref="KeepLoaded(Model)"/>: it becomes deletable
        /// again and <c>MARK_MODEL_AS_NO_LONGER_NEEDED</c> is sent. Entities already using it
        /// keep their own reference.
        /// </summary>
        public static void ReleaseKeepLoaded(Model model)
        {
            GameplayRuntime.EnsureGameThread();
            if (!model.IsValid)
                return;

            CStreaming.SetModelIsDeletable(model.Id);
            ReleaseModel(model);
        }
    }
}
