namespace GTABridge
{
    /// <summary>
    /// Optional lifecycle for a plugin. Implement it in the plugin class and the loader wires
    /// the three callbacks, so the plugin does not have to subscribe to the events by hand.
    ///
    /// <code>
    /// [PluginInfo(Author = "you", Version = "1.0.0", Id = "HelloWorld")]
    /// public class HelloPlugin : VCPlugin, IPlugin
    /// {
    ///     public void OnTick()   { /* once per frame, game thread */ }
    ///     public void OnDraw()   { /* once per frame, after the HUD of the game */ }
    ///     public void Shutdown() { /* game is closing */ }
    /// }
    /// </code>
    ///
    /// <para>
    /// The callbacks run on the game thread. A plugin that implements this interface is always
    /// constructed inline (its <c>OwnThread</c> option is ignored): the first tick can arrive
    /// before a constructor started on another thread has finished, and a half-built plugin
    /// receiving <see cref="OnTick"/> is a crash waiting to happen.
    /// </para>
    ///
    /// <para>
    /// An exception thrown by one of these callbacks is reported and isolated: it does not stop
    /// the other plugins and it does not stop the game loop.
    /// </para>
    /// </summary>
    public interface IPlugin
    {
        /// <summary>Called once per frame, after the game processed the frame (the <c>GameTicking</c> edge).</summary>
        void OnTick();

        /// <summary>Called once per frame, from <c>CHud::Draw</c>, so drawing stays above the HUD of the game.</summary>
        void OnDraw();

        /// <summary>Called once when the game shuts down (<c>CGame::Shutdown</c>), before the game releases its objects.</summary>
        void Shutdown();
    }
}
