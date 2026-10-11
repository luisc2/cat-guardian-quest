namespace CatKeeper
{
    /// <summary>
    /// Contract interface for any game entity (Player, Enemies, Pickups, Debris)
    /// that enters or exits a zero-gravity/microgravity vacuum zone.
    /// </summary>
    public interface IMicroGravityTarget
    {
        /// <summary>
        /// Invoked when the entity enters a microgravity vacuum zone.
        /// </summary>
        /// <param name="dragMultiplier">Movement drag reduction multiplier (e.g. 0.35f for space inertia).</param>
        /// <param name="dashDistanceMultiplier">Amplification multiplier for dash distance (e.g. 1.8f).</param>
        void OnEnterMicroGravity(float dragMultiplier, float dashDistanceMultiplier);

        /// <summary>
        /// Invoked when the entity exits the microgravity zone and returns to pressurized gravity.
        /// </summary>
        void OnExitMicroGravity();
    }
}
